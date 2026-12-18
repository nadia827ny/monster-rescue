using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.MysteryPill
{
    /// <summary>
    /// Learning objective: you can't tell by looking.
    /// A party friend offers a pill that looks normal. On the table: a cup of water and a fentanyl test strip.
    /// Two steps, in order (a simplified version of how real strips are used):
    ///   1. Drag the pill into the water.
    ///   2. Drag the test strip into the water.
    /// The strip then shows ONE line, which on a fentanyl test strip means fentanyl was found
    /// (two lines means none found).
    /// Lose: click "Looks fine", dip the strip before the pill is in the water, or time runs out.
    /// Dropping something anywhere else just sends it back; it is not a fail.
    /// (Made harder after playtesting: it used to be a single click on the strip.)
    /// </summary>
    public class MysteryPillGame : Microgame
    {
        private static readonly Color FriendBody = new Color(0.95f, 0.60f, 0.25f);
        private static readonly Color PillColor = new Color(0.55f, 0.75f, 0.95f);
        private static readonly Color StripColor = new Color(0.97f, 0.97f, 0.97f);
        private static readonly Color StripPad = new Color(0.55f, 0.55f, 0.95f);
        private static readonly Color LineColor = new Color(0.85f, 0.15f, 0.30f);
        private static readonly Color WaterColor = new Color(0.55f, 0.78f, 1.0f, 0.55f);
        private static readonly Color CloudyWater = new Color(0.70f, 0.80f, 0.95f, 0.7f);
        private static readonly Color GlassColor = new Color(0.85f, 0.95f, 1.0f, 0.35f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);
        private static readonly Color AnswerMark = new Color(1.0f, 0.85f, 0.20f, 0.95f);

        private static readonly Vector2 FriendPosition = new Vector2(-5.0f, -1.4f);
        private static readonly Vector2 PillPosition = new Vector2(-1.4f, -1.1f);
        private static readonly Vector2 CupPosition = new Vector2(1.2f, -1.6f);
        private static readonly Vector2 StripStart = new Vector2(4.4f, -0.4f);

        /// <summary>Where the strip's pad end is, relative to the strip's centre. This end goes in the water.</summary>
        private static readonly Vector2 StripPadOffset = new Vector2(0f, -0.95f);

        private const float ResultDelay = 0.4f;

        /// <summary>How solid the front copy of the mug is: lower = easier to see the pill and strip inside.</summary>
        private const float MugFrontAlpha = 0.45f;

        private enum Step
        {
            PillInWater,
            DipStrip,
            Done
        }

        private Draggable pill;
        private Draggable strip;
        private SpriteRenderer pillMark;
        private SpriteRenderer stripMark;
        private SpriteRenderer water;
        private SpriteRenderer resultLine;
        private SpriteRenderer stripArt;
        private Step step = Step.PillInWater;
        private float dippedAt = -1f;
        private bool showResult;
        private string wrongReason = "You can't tell by looking";

        public override string Title => "Mystery Pill";
        public override string Command => "TEST IT!";
        public override string InputHint => "Drag the pill into the water, then dip the test strip";
        public override float BaseTime => 8f;
        public override LearningObjective Objective => LearningObjective.CantTellByLooking;

        public override string SuccessLesson =>
            "You can't see or taste fentanyl, but a test strip can find it. One line means fentanyl was found. Pills from friends or online can be fake.";

        public override string FailLesson =>
            "Fake pills can look exactly like real ones and still have fentanyl. You can't tell by looking. Test it first, or don't take it.";

        public override string WrongActionReason => wrongReason;

        protected override void OnSetup()
        {
            BuildRoom();
            BuildFriend();
            BuildCup();
            BuildPill();
            BuildStrip();
        }

        protected override void OnBegin()
        {
            pill.Interactable = true;
            strip.Interactable = true;
        }

        protected override void OnEnd(MicrogameResult result)
        {
            pill.Interactable = false;
            strip.Interactable = false;

            if (result == MicrogameResult.Fail)
            {
                // Show the step they should have done next.
                if (step == Step.PillInWater)
                {
                    pillMark.color = AnswerMark;
                    pill.ReturnHome();
                }
                else
                {
                    stripMark.color = AnswerMark;
                }
                strip.ReturnHome();
            }
        }

        protected override void Update()
        {
            base.Update();

            if (dippedAt >= 0f && !showResult && Time.time - dippedAt >= ResultDelay)
            {
                showResult = true;
                // One line = fentanyl found.
                if (stripArt != null)
                {
                    ArtSprites.Swap(stripArt, "test_strip_positive_1line", new Vector2(0.5f, 0.5f));
                }
                else
                {
                    resultLine.color = LineColor;
                }
            }
        }

        private void OnPillDropped(Draggable dropped)
        {
            if (!IsRunning)
            {
                return;
            }

            if (InCup(dropped.transform.localPosition))
            {
                step = Step.DipStrip;
                Sound.Play(Sfx.PillPlop);
                pill.Interactable = false;
                pill.Place(CupPosition + new Vector2(0f, -0.45f));
                pill.transform.localScale = new Vector3(0.7f, 0.7f, 1f); // starting to dissolve
                if (water != null)
                {
                    water.color = CloudyWater;
                }
            }
            else
            {
                pill.ReturnHome();
            }
        }

        private void OnStripDropped(Draggable dropped)
        {
            if (!IsRunning)
            {
                return;
            }

            Vector2 padEnd = (Vector2)dropped.transform.localPosition + StripPadOffset;
            if (!InCup(padEnd))
            {
                strip.ReturnHome();
                return;
            }

            if (step == Step.PillInWater)
            {
                // Dipped into plain water: there is nothing to test yet.
                wrongReason = "Put the pill in the water first";
                Fail();
                return;
            }

            // Pad end sits in the water.
            step = Step.Done;
            Sound.Play(Sfx.StripDip);
            strip.Place(CupPosition + new Vector2(0f, -0.35f) - StripPadOffset);
            dippedAt = Time.time;
            Succeed();
        }

        /// <summary>Generous box around the cup, a little taller above the rim so drops feel fair.</summary>
        private static bool InCup(Vector2 point)
        {
            Vector2 d = point - CupPosition;
            return Mathf.Abs(d.x) <= 0.95f && d.y >= -1.0f && d.y <= 1.3f;
        }

        private void BuildRoom()
        {
            PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                new Vector2(0f, -4.8f), new Vector2(20f, 1.2f), 0);
            PlaceholderArt.Shape("Table", transform, PlaceholderArt.Square, new Color(0.50f, 0.36f, 0.26f),
                new Vector2(1.0f, -2.6f), new Vector2(9.5f, 0.5f), 5);
            PlaceholderArt.Shape("Table Leg L", transform, PlaceholderArt.Square, new Color(0.42f, 0.30f, 0.22f),
                new Vector2(-3.2f, -3.4f), new Vector2(0.35f, 1.2f), 4);
            PlaceholderArt.Shape("Table Leg R", transform, PlaceholderArt.Square, new Color(0.42f, 0.30f, 0.22f),
                new Vector2(5.2f, -3.4f), new Vector2(0.35f, 1.2f), 4);
        }

        private void BuildFriend()
        {
            Vector2 f = FriendPosition;
            Color armColor = FriendBody;

            // Hand-drawn party friend (idle animation). Falls back to shapes if the art is missing.
            Monster drawing = MonsterArt.PickDifferent(1)[0];
            var view = MonsterView.Create("Friend", transform, drawing, MonsterAnim.Idle,
                f + new Vector2(0f, -1.2f), 2.4f, 10);
            if (view != null)
            {
                armColor = MonsterArt.BodyColor(drawing);
            }
            else
            {
                PlaceholderArt.Shape("Friend Body", transform, PlaceholderArt.Circle, FriendBody,
                    f, new Vector2(2.0f, 2.4f), 10);
                PlaceholderArt.Shape("Friend Eye L", transform, PlaceholderArt.Circle, Ink,
                    f + new Vector2(-0.35f, 0.5f), new Vector2(0.22f, 0.22f), 12);
                PlaceholderArt.Shape("Friend Eye R", transform, PlaceholderArt.Circle, Ink,
                    f + new Vector2(0.35f, 0.5f), new Vector2(0.22f, 0.22f), 12);
                PlaceholderArt.Shape("Friend Smile", transform, PlaceholderArt.Circle, new Color(0.95f, 0.45f, 0.55f),
                    f, new Vector2(0.55f, 0.25f), 12);
            }

            // Drawn arm (arms/<monster>_arm_open.png) reaching out with the pill on the open palm.
            if (view != null)
            {
                var arm = ArmView.Create("Friend Arm", transform, drawing, ArmPose.Open, 0.6f, 11);
                if (arm != null)
                {
                    arm.Aim(new Vector2(f.x + 0.45f, -1.35f), PillPosition + new Vector2(0f, -0.12f));
                    return;
                }
            }

            // Placeholder arm and hand if the drawings are missing.
            PlaceholderArt.Shape("Friend Arm", transform, PlaceholderArt.Square, armColor,
                new Vector2((f.x + PillPosition.x) * 0.5f + 0.4f, PillPosition.y - 0.3f),
                new Vector2(PillPosition.x - f.x - 0.4f, 0.4f), 9);
            PlaceholderArt.Shape("Hand", transform, PlaceholderArt.Circle, armColor,
                PillPosition + new Vector2(0f, -0.25f), new Vector2(1.0f, 0.55f), 11);
        }

        private void BuildCup()
        {
            Vector2 c = CupPosition;

            // Drawn mug of water (props/cup_mug.png) standing on the table, drawn twice so it looks see-through:
            // the full mug behind the pill and strip (order 15), and a see-through copy in front (order 26).
            // Whatever goes in shows through the mug, tinted like it is in the water.
            var mugBottom = new Vector2(c.x, c.y - 0.75f);
            if (ArtSprites.Place("Mug", transform, "cup_mug", new Vector2(0.5f, 0f), mugBottom, 1.5f, 15) != null)
            {
                var front = ArtSprites.Place("Mug Front (see-through)", transform, "cup_mug", new Vector2(0.5f, 0f),
                    mugBottom, 1.5f, 26);
                if (front != null)
                {
                    front.color = new Color(1f, 1f, 1f, MugFrontAlpha);
                }
                return;
            }

            PlaceholderArt.Shape("Cup Back", transform, PlaceholderArt.Square, GlassColor,
                c, new Vector2(1.3f, 1.5f), 15);
            water = PlaceholderArt.Shape("Water", transform, PlaceholderArt.Square, WaterColor,
                c + new Vector2(0f, -0.25f), new Vector2(1.15f, 0.95f), 25);
            PlaceholderArt.Shape("Cup Rim L", transform, PlaceholderArt.Square, new Color(0.7f, 0.8f, 0.9f),
                c + new Vector2(-0.65f, 0f), new Vector2(0.08f, 1.5f), 26);
            PlaceholderArt.Shape("Cup Rim R", transform, PlaceholderArt.Square, new Color(0.7f, 0.8f, 0.9f),
                c + new Vector2(0.65f, 0f), new Vector2(0.08f, 1.5f), 26);
            PlaceholderArt.Shape("Cup Base", transform, PlaceholderArt.Square, new Color(0.7f, 0.8f, 0.9f),
                c + new Vector2(0f, -0.75f), new Vector2(1.38f, 0.08f), 26);
        }

        private void BuildPill()
        {
            var go = new GameObject("Pill");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PillPosition;

            pillMark = PlaceholderArt.Shape("Mark", go.transform, PlaceholderArt.Circle, Color.clear,
                Vector2.zero, new Vector2(1.1f, 0.9f), 12);
            // Drawn blue pill (props/pill_blue.png); shapes if missing.
            if (ArtSprites.Place("Pill Drawing", go.transform, "pill_blue", new Vector2(0.5f, 0.5f),
                    Vector2.zero, 0.42f, 23) == null)
            {
                PlaceholderArt.Shape("Pill Body", go.transform, PlaceholderArt.Circle, PillColor,
                    Vector2.zero, new Vector2(0.6f, 0.42f), 23);
                PlaceholderArt.Shape("Pill Score", go.transform, PlaceholderArt.Square, Color.Lerp(PillColor, Ink, 0.25f),
                    Vector2.zero, new Vector2(0.04f, 0.36f), 24);
            }

            go.AddComponent<CircleCollider2D>().radius = 0.5f; // bigger than the pill so it is easy to grab

            pill = go.AddComponent<Draggable>();
            pill.Home = PillPosition;
            pill.Interactable = false;
            pill.Dropped += OnPillDropped;
        }

        private void BuildStrip()
        {
            var go = new GameObject("Test Strip");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = StripStart;

            stripMark = PlaceholderArt.Shape("Mark", go.transform, PlaceholderArt.Circle, Color.clear,
                Vector2.zero, new Vector2(1.4f, 3.0f), 19);

            // Drawn strip (props/test_strip.png). The drawing has the pad at the top, so it is flipped
            // to put the pad at the bottom, the end that goes in the water.
            stripArt = ArtSprites.Place("Strip Drawing", go.transform, "test_strip", new Vector2(0.5f, 0.5f),
                Vector2.zero, 2.4f, 20);
            if (stripArt != null)
            {
                stripArt.flipY = true;
            }
            else
            {
                BuildPlaceholderStrip(go.transform);
            }

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.0f, 2.6f);

            strip = go.AddComponent<Draggable>();
            strip.Home = StripStart;
            strip.Interactable = false;
            strip.Dropped += OnStripDropped;
        }

        private void BuildPlaceholderStrip(Transform parent)
        {
            var go = parent.gameObject;
            PlaceholderArt.Shape("Strip", go.transform, PlaceholderArt.Square, StripColor,
                Vector2.zero, new Vector2(0.45f, 2.4f), 20);
            PlaceholderArt.Shape("Pad", go.transform, PlaceholderArt.Square, StripPad,
                StripPadOffset, new Vector2(0.45f, 0.5f), 21);
            PlaceholderArt.Shape("Window", go.transform, PlaceholderArt.Square, new Color(0.88f, 0.88f, 0.9f),
                new Vector2(0f, 0.45f), new Vector2(0.3f, 0.9f), 21);

            // The single result line, hidden until the strip is dipped. One line = fentanyl found.
            resultLine = PlaceholderArt.Shape("Result Line", go.transform, PlaceholderArt.Square, Color.clear,
                new Vector2(0f, 0.6f), new Vector2(0.3f, 0.08f), 22);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            // Speech bubble over the friend (Figma 12: speech bubble with a tail).
            UiKit.SpeechBubble(GuiDraw.WorldPoint(cam, FriendPosition + new Vector2(0f, 1.9f)), "Want one? It’s legit.");

            // Label over the cup until the strip is in it.
            if (step != Step.Done)
            {
                UiKit.Tag(GuiDraw.WorldPoint(cam, CupPosition + new Vector2(0f, 1.15f)), "WATER", UiKit.Ink);
            }

            // Label above the strip; turns into the result once it has been read.
            Vector2 stripPos = strip.transform.localPosition;
            string stripLabel = showResult ? "1 LINE = FENTANYL FOUND" : "FENTANYL TEST STRIP";
            UiKit.Tag(GuiDraw.WorldPoint(cam, stripPos + new Vector2(0f, 1.75f)), stripLabel, showResult ? GuiDraw.BadColor : UiKit.Ink);

            // The wrong choice on purpose: trusting how a pill looks. Plain "Choice" style so it doesn't give the answer away.
            const string looksFine = "Looks fine";
            float bw = UiKit.ButtonWidth(looksFine, UiKit.ButtonKind.Choice);
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Choice);
            Vector2 c = GuiDraw.WorldPoint(cam, PillPosition + new Vector2(0f, -1.0f));
            GUI.enabled = IsRunning;
            if (UiKit.Button(new Rect(c.x - bw * 0.5f, c.y - bh * 0.5f, bw, bh), looksFine, UiKit.ButtonKind.Choice) && IsRunning)
            {
                wrongReason = "You can't tell by looking";
                Fail();
            }
            GUI.enabled = true;
        }
    }
}
