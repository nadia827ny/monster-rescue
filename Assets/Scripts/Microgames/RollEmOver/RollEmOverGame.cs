using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.RollEmOver
{
    /// <summary>
    /// Learning objective: protect and call (recovery position).
    /// A friend is passed out on their back on the floor. Put them in the recovery position with the arrow keys,
    /// one step at a time, following the on-screen checklist:
    ///   1. ROLL them onto their side: press the shown arrow (left or right, random each round) 3 times.
    ///   2. BEND the top knee: press UP.
    ///   3. TILT the head back: press the arrow opposite the roll.
    /// Win: all three steps done. Lose: any wrong arrow, or time runs out (friend left on their back).
    /// Other keys are ignored.
    /// </summary>
    public class RollEmOverGame : Microgame
    {
        private static readonly Color Body = new Color(0.62f, 0.66f, 0.72f);
        private static readonly Color Belly = new Color(0.78f, 0.80f, 0.85f);
        private static readonly Color BlueLips = new Color(0.30f, 0.45f, 0.95f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);
        private static readonly Color Rug = new Color(0.75f, 0.45f, 0.40f);

        private const float FloorTop = -3.4f;
        private const int RollPresses = 3;
        private const float AnimSpeed = 6f; // how fast poses catch up with key presses

        private struct StepInfo
        {
            public KeyCode Key;
            public string Text;
            public int Presses;
        }

        private StepInfo[] steps;
        private int step;
        private int pressesThisStep;

        // Pose targets (0..1) and current values.
        private float rollTarget, roll;
        private float kneeTarget, knee;
        private float headTarget, head;

        private Transform bodyRoot;
        private Transform bellyPatch;
        private Transform headPivot;
        private Transform thighPivot;
        private Transform kneePivot;
        private SpriteRenderer topLegThigh;
        private SpriteRenderer topLegShin;
        private float facing; // +1: head on the left, rolls right. -1: mirrored.
        private float wrongFlashUntil = -1f;
        private string wrongReason = "Wrong move";

        public override string Title => "Roll 'Em Over";
        public override string Command => "ROLL 'EM!";
        public override string InputHint => "Use the arrow keys shown in the steps";
        public override float BaseTime => 7f;
        public override LearningObjective Objective => LearningObjective.ProtectAndCall;

        public override string SuccessLesson =>
            "Recovery position: roll them on their side, bend the top knee so they can't roll back, and tilt the head back to keep the airway open. Stay with them.";

        public override string FailLesson =>
            "Left on their back, someone who is passed out can choke if they vomit. Roll them on their side, bend the top knee, tilt the head back.";

        public override string WrongActionReason => wrongReason;

        protected override void OnSetup()
        {
            facing = Random.value < 0.5f ? 1f : -1f;
            KeyCode rollKey = facing > 0f ? KeyCode.RightArrow : KeyCode.LeftArrow;
            KeyCode headKey = facing > 0f ? KeyCode.LeftArrow : KeyCode.RightArrow;

            steps = new[]
            {
                new StepInfo { Key = rollKey, Text = "ROLL onto their side", Presses = RollPresses },
                new StepInfo { Key = KeyCode.UpArrow, Text = "BEND the top knee", Presses = 1 },
                new StepInfo { Key = headKey, Text = "TILT the head back", Presses = 1 }
            };

            BuildRoom();
            BuildFriend();
            ApplyPose();
        }

        protected override void Update()
        {
            base.Update();

            if (IsRunning)
            {
                ReadArrows();
            }

            float k = 1f - Mathf.Exp(-AnimSpeed * Time.deltaTime);
            roll = Mathf.Lerp(roll, rollTarget, k);
            knee = Mathf.Lerp(knee, kneeTarget, k);
            head = Mathf.Lerp(head, headTarget, k);
            ApplyPose();
        }

        private void ReadArrows()
        {
            KeyCode pressed = KeyCode.None;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) pressed = KeyCode.LeftArrow;
            else if (Input.GetKeyDown(KeyCode.RightArrow)) pressed = KeyCode.RightArrow;
            else if (Input.GetKeyDown(KeyCode.UpArrow)) pressed = KeyCode.UpArrow;
            else if (Input.GetKeyDown(KeyCode.DownArrow)) pressed = KeyCode.DownArrow;

            if (pressed == KeyCode.None)
            {
                return; // other keys are ignored
            }

            StepInfo current = steps[step];
            if (pressed != current.Key)
            {
                wrongReason = "Wrong move: " + current.Text.ToLowerInvariant() + " first";
                wrongFlashUntil = Time.time + 0.6f;
                Fail();
                return;
            }

            pressesThisStep++;
            float progress = (float)pressesThisStep / current.Presses;
            Sound.Play(Sfx.ArrowStep, 0.7f, 0.9f + progress * 0.3f);
            switch (step)
            {
                case 0: rollTarget = progress; break;
                case 1: kneeTarget = progress; break;
                case 2: headTarget = progress; break;
            }

            if (pressesThisStep >= current.Presses)
            {
                step++;
                pressesThisStep = 0;
                if (step < steps.Length)
                {
                    Sound.Play(Sfx.StepDone, 0.8f); // the last step gets the SAVED! jingle instead
                }
                if (step >= steps.Length)
                {
                    Succeed();
                }
            }
        }

        private void BuildRoom()
        {
            PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                new Vector2(0f, -4.4f), new Vector2(20f, 2.0f), 0);
            PlaceholderArt.Shape("Rug", transform, PlaceholderArt.Square, Rug,
                new Vector2(-1.2f, FloorTop - 0.15f), new Vector2(9.5f, 0.3f), 1);
        }

        // ---------- Drawn version (lying_poses/<monster>_lying_back / _side / _recovery.png) ----------
        // The lying drawings are seen from above (looking down at someone on the floor), so this scene is drawn
        // top-down too: the floor fills the screen and the friend lies on a rug. (In the side-view room used before,
        // the recovery pose's bent knee looked like a leg sticking up in the air.)
        // The drawings have the head on the left. They share one pixel scale, so the body stays the same size
        // when the pose changes; each pose lines up on its bottom edge and its head edge. Poses fade into each other.

        private const float LyingBodyWidth = 3.6f;   // width of the "on the back" drawing, in world units
        private const float LyingCenterX = -3.2f;    // left of the checklist panel
        private const float RugCenterY = -1.7f;
        private const float PoseFadeSeconds = 0.25f;
        private static readonly Color TopDownFloor = new Color(0.80f, 0.68f, 0.52f);
        private static readonly Color RugEdge = new Color(0.62f, 0.33f, 0.32f);
        private static readonly Color RugInner = new Color(0.80f, 0.50f, 0.44f);

        private SpriteRenderer lyingArt;
        private SpriteRenderer lyingFade;    // the previous pose, fading out
        private Transform lyingRock;         // rotates around the middle of the body
        private Monster lyingMonster;
        private string lyingPose;
        private float lyingWorldPerPixel;
        private float lyingBackHeight;
        private float poseChangedAt = -10f;

        private bool BuildLyingArt()
        {
            if (!MonsterArt.HasArt)
            {
                return false;
            }

            lyingMonster = MonsterArt.PickDifferent(1)[0];
            Texture2D back = MonsterArt.Texture(MonsterArt.Name(lyingMonster) + "_lying_back");
            if (back == null)
            {
                return false;
            }

            lyingWorldPerPixel = LyingBodyWidth / back.width;
            lyingBackHeight = back.height * lyingWorldPerPixel;

            // Top-down room: floor everywhere, a rug with a border, a soft shadow under the friend.
            PlaceholderArt.Shape("Floor (top-down)", transform, PlaceholderArt.Square, TopDownFloor,
                Vector2.zero, new Vector2(20f, 12f), 2);
            PlaceholderArt.Shape("Rug Edge", transform, PlaceholderArt.Square, RugEdge,
                new Vector2(LyingCenterX, RugCenterY), new Vector2(LyingBodyWidth + 3.4f, lyingBackHeight + 2.6f), 3);
            PlaceholderArt.Shape("Rug", transform, PlaceholderArt.Square, RugInner,
                new Vector2(LyingCenterX, RugCenterY), new Vector2(LyingBodyWidth + 2.8f, lyingBackHeight + 2.0f), 4);
            PlaceholderArt.Shape("Shadow", transform, PlaceholderArt.Circle, new Color(0f, 0f, 0f, 0.15f),
                new Vector2(LyingCenterX + 0.1f, RugCenterY - 0.15f), new Vector2(LyingBodyWidth * 1.05f, lyingBackHeight * 0.95f), 5);

            var root = new GameObject("Friend (drawn)");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector2(LyingCenterX, RugCenterY);
            root.transform.localScale = new Vector3(facing, 1f, 1f); // mirror so the head can be on either side

            lyingRock = new GameObject("Rock").transform;
            lyingRock.SetParent(root.transform, false);

            // Bottom-left corner of every pose drawing sits here, so the body is centred on the rug.
            var corner = new Vector2(-LyingBodyWidth * 0.5f, -lyingBackHeight * 0.5f);
            string backKey = MonsterArt.Name(lyingMonster) + "_lying_back";
            lyingFade = ArtSprites.Place("Previous Pose", lyingRock, backKey, Vector2.zero, corner, lyingBackHeight, 10);
            lyingArt = ArtSprites.Place("Pose", lyingRock, backKey, Vector2.zero, corner, lyingBackHeight, 11);
            if (lyingArt == null || lyingFade == null)
            {
                return false;
            }

            lyingFade.color = Color.clear;
            lyingPose = "back";
            return true;
        }

        private void SetLyingPose(string pose)
        {
            if (lyingArt == null || lyingPose == pose)
            {
                return;
            }

            string key = MonsterArt.Name(lyingMonster) + "_lying_" + pose;
            Vector2 pivot = Vector2.zero;
            Texture2D t = MonsterArt.Texture(key);
            if (t == null)
            {
                return;
            }

            // The old pose fades out underneath while the new one fades in.
            lyingFade.sprite = lyingArt.sprite;
            lyingFade.transform.localScale = lyingArt.transform.localScale;
            poseChangedAt = Time.time;

            lyingPose = pose;
            ArtSprites.Swap(lyingArt, key, pivot);
            float height = t.height * lyingWorldPerPixel; // same pixel scale for every pose
            lyingArt.transform.localScale = new Vector3(height, height, 1f);
        }

        // Back -> (3 presses) side. The knee and head steps keep the side drawing: the artist's drawings already
        // have feet, and extra legs or arms added on top clashed with them (tried and dropped after playtesting,
        // along with the separate _lying_recovery drawing). Those steps show as a small settle and a tilt instead.
        private void ApplyLyingPose()
        {
            SetLyingPose(rollTarget < 1f ? "back" : "side");

            float fade = Mathf.Clamp01((Time.time - poseChangedAt) / PoseFadeSeconds);
            lyingArt.color = new Color(1f, 1f, 1f, fade);
            lyingFade.color = new Color(1f, 1f, 1f, 1f - fade);

            // Each roll press rocks the body toward the roll; the head step tips the drawing back a little.
            // Both turn around the middle of the body.
            float rock = rollTarget < 1f ? Mathf.Sin(roll * Mathf.PI) * 10f : 0f;
            float tilt = head * 7f;
            lyingRock.localRotation = Quaternion.Euler(0f, 0f, -rock + tilt);

            // Knee step: a little squash-and-settle as they are tucked into position.
            float settle = Mathf.Sin(knee * Mathf.PI) * 0.06f;
            lyingRock.localScale = new Vector3(1f + settle, 1f - settle, 1f);
        }

        private void BuildFriend()
        {
            if (BuildLyingArt())
            {
                return;
            }

            // Everything hangs off bodyRoot, so mirroring it flips which way they lie.
            var root = new GameObject("Friend");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector2(-1.2f, FloorTop + 0.7f);
            root.transform.localScale = new Vector3(facing, 1f, 1f);
            bodyRoot = root.transform;

            // Bottom leg: always straight along the floor.
            PlaceholderArt.Shape("Leg Bottom", bodyRoot, PlaceholderArt.Square, Color.Lerp(Body, Ink, 0.15f),
                new Vector2(2.4f, -0.3f), new Vector2(2.3f, 0.45f), 8);

            // Top leg: thigh from the hip, shin from the knee. Bends at the knee in step 2.
            var thigh = new GameObject("Thigh Pivot").transform;
            thigh.SetParent(bodyRoot, false);
            thigh.localPosition = new Vector2(1.3f, -0.15f);
            thighPivot = thigh;
            topLegThigh = PlaceholderArt.Shape("Thigh", thighPivot, PlaceholderArt.Square, Body,
                new Vector2(0.6f, 0f), new Vector2(1.2f, 0.45f), 12);

            var kneeT = new GameObject("Knee Pivot").transform;
            kneeT.SetParent(thighPivot, false);
            kneeT.localPosition = new Vector2(1.2f, 0f);
            kneePivot = kneeT;
            topLegShin = PlaceholderArt.Shape("Shin", kneePivot, PlaceholderArt.Square, Body,
                new Vector2(0.55f, 0f), new Vector2(1.1f, 0.42f), 12);

            // Torso and belly. The belly faces up while on the back and faces you once rolled.
            PlaceholderArt.Shape("Torso", bodyRoot, PlaceholderArt.Circle, Body,
                Vector2.zero, new Vector2(3.0f, 1.35f), 10);
            bellyPatch = PlaceholderArt.Shape("Belly", bodyRoot, PlaceholderArt.Circle, Belly,
                new Vector2(0f, 0.45f), new Vector2(2.0f, 0.5f), 11).transform;

            // Arm resting along the side.
            PlaceholderArt.Shape("Arm", bodyRoot, PlaceholderArt.Square, Color.Lerp(Body, Ink, 0.1f),
                new Vector2(0.1f, -0.35f), new Vector2(1.8f, 0.35f), 13);

            // Head: the face points up (on their back). Rolling turns it out, tilting turns it further back.
            var headT = new GameObject("Head Pivot").transform;
            headT.SetParent(bodyRoot, false);
            headT.localPosition = new Vector2(-2.0f, 0.05f);
            headPivot = headT;
            PlaceholderArt.Shape("Head", headPivot, PlaceholderArt.Circle, Body,
                Vector2.zero, new Vector2(1.3f, 1.3f), 14);
            PlaceholderArt.Shape("Eye A", headPivot, PlaceholderArt.Square, Ink,
                new Vector2(-0.25f, 0.42f), new Vector2(0.28f, 0.06f), 15);
            PlaceholderArt.Shape("Eye B", headPivot, PlaceholderArt.Square, Ink,
                new Vector2(0.25f, 0.42f), new Vector2(0.28f, 0.06f), 15);
            PlaceholderArt.Shape("Lips", headPivot, PlaceholderArt.Circle, BlueLips,
                new Vector2(0f, 0.2f), new Vector2(0.32f, 0.16f), 15);
        }

        // Turn the 0..1 pose values into positions and angles.
        private void ApplyPose()
        {
            if (lyingArt != null)
            {
                ApplyLyingPose();
                return;
            }

            // Roll: belly slides from the top edge to the middle (facing the camera); torso gets a bit taller.
            bellyPatch.localPosition = new Vector2(0f, Mathf.Lerp(0.45f, 0.0f, roll));
            bellyPatch.localScale = new Vector3(2.0f, Mathf.Lerp(0.5f, 0.9f, roll), 1f);

            // Knee: thigh swings forward and up a little, shin folds back down to the floor.
            thighPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 40f, knee));
            kneePivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, -95f, knee));
            int legOrder = roll > 0.5f ? 16 : 12; // once on their side, the top leg is in front
            topLegThigh.sortingOrder = legOrder;
            topLegShin.sortingOrder = legOrder;

            // Head: rolling turns the face outward (70 degrees), tilting adds 30 more (chin up, airway open).
            headPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 70f, roll) + Mathf.Lerp(0f, 30f, head));
        }

        private void OnGUI()
        {
            if (steps == null)
            {
                return;
            }

            float w = Screen.width;

            // Checklist panel on the right, below the timer / hint / result area (Figma "Checklist Row").
            float rowW = Mathf.Min(UiKit.U(720f), w * 0.44f);
            float rowH = UiKit.U(96f), gap = UiKit.U(16f), pad = UiKit.U(24f);
            var panel = new Rect(w - rowW - pad * 2f - UiKit.U(48f), UiKit.U(300f), rowW + pad * 2f, pad * 2f + rowH * steps.Length + gap * (steps.Length - 1));
            UiKit.Panel(panel, UiKit.Paper, 28f, 5f, 8f);

            var textStyle = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleLeft, false);
            var numStyle = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.MiddleCenter, false);
            float dot = UiKit.U(56f);

            for (int i = 0; i < steps.Length; i++)
            {
                var row = new Rect(panel.x + pad, panel.y + pad + (rowH + gap) * i, rowW, rowH);
                bool done = i < step;
                bool current = i == step && Result == MicrogameResult.None;

                Color fill = done ? UiKit.PaperShade : current ? (Time.time < wrongFlashUntil ? new Color(1f, 0.72f, 0.68f) : UiKit.Highlight) : UiKit.White;
                UiKit.Panel(row, fill, 20f, 4f, 0f);

                // Step number, or a green tick once done.
                var c = new Vector2(row.x + UiKit.U(20f) + dot * 0.5f, row.center.y);
                UiKit.Circle(c, dot, done ? UiKit.Save : UiKit.White, 4f, 0f);
                var dotRect = new Rect(c.x - dot * 0.5f, c.y - dot * 0.5f, dot, dot);
                if (done)
                {
                    UiKit.Check(new Rect(dotRect.x + dot * 0.15f, dotRect.y + dot * 0.15f, dot * 0.7f, dot * 0.7f), UiKit.White);
                }
                else
                {
                    UiKit.Label(dotRect, (i + 1).ToString(), numStyle, UiKit.Ink);
                }

                // Step text, crossed off when done.
                float tx = dotRect.xMax + UiKit.U(20f);
                Vector2 ts = UiKit.Measure(steps[i].Text, textStyle);
                UiKit.Label(new Rect(tx, row.y, ts.x, row.height), steps[i].Text, textStyle, done ? UiKit.Muted : UiKit.Ink);
                if (done)
                {
                    GuiDraw.Box(new Rect(tx, row.center.y, ts.x, Mathf.Max(2f, UiKit.U(3f))), UiKit.Muted);
                }

                // Key cap with a drawn arrow ("×3" while rolling).
                int remaining = steps[i].Presses - (current ? pressesThisStep : 0);
                string count = steps[i].Presses > 1 && !done ? "×" + remaining : null;
                float kh = UiKit.U(72f);
                float kw = count == null ? kh : UiKit.U(150f);
                UiKit.KeyCap(new Rect(row.xMax - UiKit.U(18f) - kw, row.center.y - kh * 0.5f - UiKit.U(2f), kw, kh), ArrowDirection(steps[i].Key), count, done);
            }
        }

        // UiKit.Arrow directions: 0 right, 1 up, 2 left, 3 down.
        private static int ArrowDirection(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.UpArrow: return 1;
                case KeyCode.LeftArrow: return 2;
                case KeyCode.DownArrow: return 3;
                default: return 0;
            }
        }
    }
}
