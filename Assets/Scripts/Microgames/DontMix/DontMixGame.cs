using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.DontMix
{
    /// <summary>
    /// Learning objective: you can't tell by looking (don't mix).
    /// Some pills and a drink sit right next to each other in the middle of the table.
    /// Two marked spots: "PILLS GO HERE" and "DRINK GOES HERE". Which side is which changes every round.
    /// Win: drag the pills to the pills spot and the drink to the drink spot.
    /// Lose: drop the pills onto the drink (or the drink onto the pills), or time runs out.
    /// A drop anywhere else, including the wrong spot, sends the item back to the middle.
    /// A friend behind the table ("Just take 'em with a drink!") keeps reaching over and pushing the pills
    /// toward the drink. Two pushes and they are mixed (fail), so move fast. Grabbing the pills stops a push.
    /// Held items lift up, and the cup tilts as you drag it. (Made more interactive after playtesting.)
    /// </summary>
    public class DontMixGame : Microgame
    {
        private static readonly Color PillColor = new Color(0.97f, 0.97f, 0.97f);
        private static readonly Color PillEdge = new Color(0.75f, 0.75f, 0.8f);
        private static readonly Color CupColor = new Color(0.85f, 0.15f, 0.20f);
        private static readonly Color CupRim = new Color(0.97f, 0.97f, 0.97f);
        private static readonly Color PillsMatColor = new Color(0.55f, 0.75f, 0.95f, 0.45f);
        private static readonly Color DrinkMatColor = new Color(0.95f, 0.65f, 0.45f, 0.45f);
        private static readonly Color AnswerMat = new Color(1.0f, 0.85f, 0.20f, 0.7f);
        private static readonly Color CorrectMat = new Color(0.30f, 0.90f, 0.40f, 0.55f);

        private const float TableTop = -2.35f;
        private const float MatX = 4.6f;
        private static readonly Vector2 MatSize = new Vector2(3.4f, 1.8f);

        private static readonly Vector2 PillsStart = new Vector2(-0.55f, TableTop + 0.2f);
        private static readonly Vector2 CupStart = new Vector2(0.75f, TableTop + 0.6f);

        // The pushy friend behind the table.
        private static readonly Color FriendBody = new Color(0.70f, 0.50f, 0.90f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);
        private static readonly Vector2 FriendPosition = new Vector2(0f, -1.0f);
        private static readonly Vector2 Shoulder = FriendPosition + new Vector2(-0.95f, -0.2f);
        private static readonly Vector2 HandRest = Shoulder + new Vector2(-0.35f, -0.55f);
        private const float FirstPushDelay = 1.2f;
        private const float ReachSeconds = 0.35f;
        private const float PushSeconds = 0.45f;
        private const float BackSeconds = 0.35f;
        private const float PushDistance = 0.4f;
        private const float HandBehindPills = 0.5f;

        private enum HandState
        {
            Idle,
            Reach,
            Push,
            Back
        }

        private Draggable pills;
        private Draggable cup;
        private SpriteRenderer pillsMat;
        private SpriteRenderer drinkMat;
        private float pillsSide;   // -1 = left, +1 = right
        private bool pillsPlaced;
        private bool cupPlaced;
        private string wrongReason = "They got mixed";

        private Transform hand;
        private Transform arm;
        private ArmView armArt;      // drawn arm, if available (points while waiting, open palm while pushing)
        private Vector2 handPosition;
        private HandState handState = HandState.Idle;
        private float stateStart;
        private float nextPushAt;
        private Vector2 handFrom;
        private Vector2 pushFrom;
        private float pushDirection;

        private Vector3 lastCupPosition;
        private float cupAngle;

        public override string Title => "Don't Mix";
        public override string Command => "DON'T MIX!";
        public override string InputHint => "Drag the pills and the drink to their own spots";
        public override float BaseTime => 7f;
        public override LearningObjective Objective => LearningObjective.CantTellByLooking;

        public override string SuccessLesson =>
            "Alcohol and pills, especially opioids or anxiety meds, both slow your breathing. Together they can stop it. Don't mix them.";

        public override string FailLesson =>
            "Mixing alcohol with pills makes an overdose much more likely, because both slow breathing. Keep them apart.";

        public override string WrongActionReason => wrongReason;

        private Vector2 PillsMatCenter => new Vector2(MatX * pillsSide, TableTop + MatSize.y * 0.5f);
        private Vector2 DrinkMatCenter => new Vector2(-MatX * pillsSide, TableTop + MatSize.y * 0.5f);

        protected override void OnSetup()
        {
            pillsSide = Random.value < 0.5f ? -1f : 1f;

            BuildRoom();
            BuildMats();
            BuildFriend();
            BuildPills();
            BuildCup();
            lastCupPosition = cup.transform.localPosition;
        }

        protected override void OnBegin()
        {
            pills.Interactable = true;
            cup.Interactable = true;
            nextPushAt = Time.time + FirstPushDelay;
        }

        protected override void Update()
        {
            base.Update();
            UpdateFriendHand();
            UpdateCupTilt();
        }

        // The friend reaches over and shoves the pills toward the drink, again and again.
        private void UpdateFriendHand()
        {
            if (hand == null && armArt == null)
            {
                return;
            }

            float t = Time.time - stateStart;
            bool canPush = IsRunning && !pillsPlaced && !cupPlaced;
            Vector2 pillsPos = pills.transform.localPosition;

            switch (handState)
            {
                case HandState.Idle:
                    SetHand(HandRest);
                    if (canPush && Time.time >= nextPushAt && !pills.IsDragging && !pills.IsReturning)
                    {
                        pushDirection = Mathf.Sign(cup.transform.localPosition.x - pillsPos.x);
                        handFrom = HandRest;
                        Enter(HandState.Reach);
                    }
                    break;

                case HandState.Reach:
                {
                    if (!canPush || pills.IsDragging || pills.IsReturning)
                    {
                        GoBack();
                        break;
                    }

                    Vector2 behind = pillsPos - new Vector2(pushDirection * HandBehindPills, 0f);
                    float k = Smooth(t / ReachSeconds);
                    SetHand(Vector2.Lerp(handFrom, behind, k));
                    if (t >= ReachSeconds)
                    {
                        pushFrom = pillsPos;
                        Enter(HandState.Push);
                    }
                    break;
                }

                case HandState.Push:
                {
                    if (!canPush || pills.IsDragging)
                    {
                        GoBack(); // the player grabbed the pills in time
                        break;
                    }

                    float k = Smooth(t / PushSeconds);
                    Vector2 to = pushFrom + new Vector2(pushDirection * PushDistance, 0f);
                    Vector2 p = Vector2.Lerp(pushFrom, to, k);
                    pills.Place(p);
                    SetHand(p - new Vector2(pushDirection * HandBehindPills, 0f));

                    if (t >= PushSeconds)
                    {
                        if (Touching(p, cup.transform.localPosition))
                        {
                            MixedUp("Your friend mixed them");
                        }
                        GoBack();
                    }
                    break;
                }

                case HandState.Back:
                {
                    float k = Smooth(t / BackSeconds);
                    SetHand(Vector2.Lerp(handFrom, HandRest, k));
                    if (t >= BackSeconds)
                    {
                        nextPushAt = Time.time + Random.Range(1.0f, 1.4f);
                        Enter(HandState.Idle);
                    }
                    break;
                }
            }
        }

        private void GoBack()
        {
            handFrom = handPosition;
            Enter(HandState.Back);
        }

        private void Enter(HandState state)
        {
            handState = state;
            stateStart = Time.time;

            // Drawn arm: open palm to reach and push, pointing (at the drink) the rest of the time.
            if (armArt != null)
            {
                armArt.SetPose(state == HandState.Reach || state == HandState.Push ? ArmPose.Open : ArmPose.Point);
                armArt.Aim(Shoulder, handPosition);
            }
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // Hand at a point, with the arm stretched from the shoulder to it.
        private void SetHand(Vector2 position)
        {
            handPosition = position;
            if (armArt != null)
            {
                armArt.Aim(Shoulder, position);
                return;
            }

            hand.localPosition = position;

            Vector2 delta = position - Shoulder;
            arm.localPosition = Shoulder + delta * 0.5f;
            arm.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            arm.localScale = new Vector3(Mathf.Max(0.01f, delta.magnitude), 0.28f, 1f);
        }

        // The cup leans into the direction you drag it, then settles.
        private void UpdateCupTilt()
        {
            Vector3 position = cup.transform.localPosition;
            float target = 0f;
            if (cup.IsDragging && Time.deltaTime > 0f)
            {
                float speedX = (position.x - lastCupPosition.x) / Time.deltaTime;
                target = Mathf.Clamp(-speedX * 2.5f, -20f, 20f);
            }

            cupAngle = Mathf.Lerp(cupAngle, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            cup.transform.localRotation = Quaternion.Euler(0f, 0f, cupAngle);
            lastCupPosition = position;
        }

        protected override void OnEnd(MicrogameResult result)
        {
            pills.Interactable = false;
            cup.Interactable = false;

            if (result == MicrogameResult.Success)
            {
                pillsMat.color = CorrectMat;
                drinkMat.color = CorrectMat;
            }
            else
            {
                // Show where each one should have gone.
                if (!pillsPlaced)
                {
                    pillsMat.color = AnswerMat;
                }
                if (!cupPlaced)
                {
                    drinkMat.color = AnswerMat;
                }
            }
        }

        private void OnPillsDropped(Draggable dropped)
        {
            if (!IsRunning)
            {
                return;
            }

            Vector2 p = dropped.transform.localPosition;
            if (!cupPlaced && Touching(p, cup.transform.localPosition))
            {
                MixedUp("The pills went in the drink");
                return;
            }

            if (InMat(p, PillsMatCenter))
            {
                pillsPlaced = true;
                Sound.Play(Sfx.PlacedRight, 0.8f);
                pills.Interactable = false;
                pills.Place(new Vector2(PillsMatCenter.x, PillsStart.y));
                CheckWin();
            }
            else
            {
                pills.ReturnHome();
            }
        }

        private void OnCupDropped(Draggable dropped)
        {
            if (!IsRunning)
            {
                return;
            }

            Vector2 p = dropped.transform.localPosition;
            if (!pillsPlaced && Touching(pills.transform.localPosition, p))
            {
                MixedUp("The drink went on the pills");
                return;
            }

            if (InMat(p, DrinkMatCenter))
            {
                cupPlaced = true;
                Sound.Play(Sfx.PlacedRight, 0.8f);
                cup.Interactable = false;
                cup.Place(new Vector2(DrinkMatCenter.x, CupStart.y));
                CheckWin();
            }
            else
            {
                cup.ReturnHome();
            }
        }

        private void CheckWin()
        {
            if (pillsPlaced && cupPlaced)
            {
                Succeed();
            }
        }

        private void MixedUp(string reason)
        {
            wrongReason = reason;
            Sound.Play(Sfx.PillPlop);

            // Pills drop into the cup. Scale is set after Fail(), because ending the round resets item sizes.
            Vector2 cupPos = cup.transform.localPosition;
            pills.Place(cupPos + new Vector2(0f, 0.15f));
            Fail();
            pills.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
        }

        private void BuildFriend()
        {
            Vector2 f = FriendPosition;
            Color armColor = FriendBody;

            // Hand-drawn party friend, dancing behind the table. Falls back to shapes if the art is missing.
            Monster drawing = MonsterArt.PickDifferent(1)[0];
            var view = MonsterView.Create("Friend", transform, drawing, MonsterAnim.Party,
                new Vector2(f.x, TableTop), 2.4f, 3);
            if (view != null)
            {
                armColor = MonsterArt.BodyColor(drawing);
            }
            else
            {
                PlaceholderArt.Shape("Friend Body", transform, PlaceholderArt.Circle, FriendBody,
                    f, new Vector2(2.2f, 2.6f), 3);
                PlaceholderArt.Shape("Friend Eye L", transform, PlaceholderArt.Circle, Ink,
                    f + new Vector2(-0.38f, 0.6f), new Vector2(0.24f, 0.24f), 4);
                PlaceholderArt.Shape("Friend Eye R", transform, PlaceholderArt.Circle, Ink,
                    f + new Vector2(0.38f, 0.6f), new Vector2(0.24f, 0.24f), 4);
                PlaceholderArt.Shape("Friend Grin", transform, PlaceholderArt.Circle, new Color(0.95f, 0.45f, 0.55f),
                    f + new Vector2(0f, 0.15f), new Vector2(0.7f, 0.3f), 4);
            }

            // Drawn arm (arms/<monster>_arm_point.png / _open.png). Shapes if the drawings are missing.
            if (view != null)
            {
                armArt = ArmView.Create("Friend Arm", transform, drawing, ArmPose.Point, 0.5f, 18);
                if (armArt != null)
                {
                    SetHand(HandRest);
                    return;
                }
            }

            arm = PlaceholderArt.Shape("Friend Arm", transform, PlaceholderArt.Square, armColor,
                Shoulder, Vector2.one, 18).transform;
            hand = PlaceholderArt.Shape("Friend Hand", transform, PlaceholderArt.Circle, armColor,
                HandRest, new Vector2(0.55f, 0.5f), 19).transform;
            SetHand(HandRest);
        }

        /// <summary>Pills count as in the drink when they are over the cup's body, with a little slack.</summary>
        private static bool Touching(Vector2 pillsPos, Vector2 cupPos)
        {
            Vector2 d = pillsPos - cupPos;
            return Mathf.Abs(d.x) <= 0.8f && Mathf.Abs(d.y) <= 1.0f;
        }

        private static bool InMat(Vector2 point, Vector2 matCenter)
        {
            Vector2 d = point - matCenter;
            return Mathf.Abs(d.x) <= MatSize.x * 0.5f && Mathf.Abs(d.y) <= MatSize.y * 0.5f + 0.4f;
        }

        private void BuildRoom()
        {
            PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                new Vector2(0f, -4.8f), new Vector2(20f, 1.2f), 0);
            PlaceholderArt.Shape("Table", transform, PlaceholderArt.Square, new Color(0.50f, 0.36f, 0.26f),
                new Vector2(0f, TableTop - 0.25f), new Vector2(13.5f, 0.5f), 5);
            PlaceholderArt.Shape("Table Leg L", transform, PlaceholderArt.Square, new Color(0.42f, 0.30f, 0.22f),
                new Vector2(-6.2f, -3.4f), new Vector2(0.35f, 1.2f), 4);
            PlaceholderArt.Shape("Table Leg R", transform, PlaceholderArt.Square, new Color(0.42f, 0.30f, 0.22f),
                new Vector2(6.2f, -3.4f), new Vector2(0.35f, 1.2f), 4);
        }

        private void BuildMats()
        {
            pillsMat = PlaceholderArt.Shape("Pills Spot", transform, PlaceholderArt.Square, PillsMatColor,
                PillsMatCenter, MatSize, 2);
            drinkMat = PlaceholderArt.Shape("Drink Spot", transform, PlaceholderArt.Square, DrinkMatColor,
                DrinkMatCenter, MatSize, 2);
        }

        private void BuildPills()
        {
            var go = new GameObject("Pills");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = PillsStart;

            Vector2[] offsets = { new Vector2(-0.25f, -0.02f), new Vector2(0.22f, 0.0f), new Vector2(0f, 0.2f) };
            string[] drawings = { "pill_white", "pill_pink", "pill_capsule" }; // props/ drawings
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 offset = offsets[i];
                if (ArtSprites.Place("Pill " + (i + 1), go.transform, drawings[i], new Vector2(0.5f, 0.5f),
                        offset, 0.26f, 20 + i) != null)
                {
                    continue;
                }

                PlaceholderArt.Shape("Pill Edge", go.transform, PlaceholderArt.Circle, PillEdge,
                    offset, new Vector2(0.4f, 0.28f), 20);
                PlaceholderArt.Shape("Pill", go.transform, PlaceholderArt.Circle, PillColor,
                    offset + new Vector2(0f, 0.02f), new Vector2(0.34f, 0.22f), 21);
            }

            go.AddComponent<CircleCollider2D>().radius = 0.55f; // bigger than the pills so they are easy to grab

            pills = go.AddComponent<Draggable>();
            pills.Home = PillsStart;
            pills.Interactable = false;
            pills.Dropped += OnPillsDropped;
        }

        private void BuildCup()
        {
            var go = new GameObject("Drink");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = CupStart;

            // Drawn red party cup (props/cup_party.png); shapes if missing.
            if (ArtSprites.Place("Cup Drawing", go.transform, "cup_party", new Vector2(0.5f, 0.5f),
                    Vector2.zero, 1.2f, 10) == null)
            {
                PlaceholderArt.Shape("Cup", go.transform, PlaceholderArt.Square, CupColor,
                    Vector2.zero, new Vector2(0.9f, 1.2f), 10);
                PlaceholderArt.Shape("Cup Rim", go.transform, PlaceholderArt.Square, CupRim,
                    new Vector2(0f, 0.5f), new Vector2(0.95f, 0.18f), 11);
            }

            go.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 1.4f);

            cup = go.AddComponent<Draggable>();
            cup.Home = CupStart;
            cup.Interactable = false;
            cup.Dropped += OnCupDropped;
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            GuiDraw.WorldTag(cam, FriendPosition + new Vector2(0f, 1.85f), "Just take 'em with a drink!",
                GuiDraw.Small, GuiDraw.DarkText, true);

            float labelY = TableTop + MatSize.y + 0.4f;
            GuiDraw.WorldTag(cam, new Vector2(PillsMatCenter.x, labelY), "PILLS GO HERE", GuiDraw.Small, GuiDraw.DarkText, false);
            GuiDraw.WorldTag(cam, new Vector2(DrinkMatCenter.x, labelY), "DRINK GOES HERE", GuiDraw.Small, GuiDraw.DarkText, false);

            // Small labels on the items themselves, until they are put away.
            if (!pillsPlaced)
            {
                GuiDraw.WorldTag(cam, (Vector2)pills.transform.localPosition + new Vector2(0f, 0.75f), "PILLS",
                    GuiDraw.Small, GuiDraw.DarkText, false);
            }
            if (!cupPlaced)
            {
                GuiDraw.WorldTag(cam, (Vector2)cup.transform.localPosition + new Vector2(0f, 1.1f), "DRINK",
                    GuiDraw.Small, GuiDraw.DarkText, false);
            }
        }
    }
}
