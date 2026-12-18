using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.NarcanRush
{
    /// <summary>
    /// Learning objective: give Narcan fast.
    /// A friend is passed out on the couch (grey, blue lips). Drag the Narcan nasal spray to their nose.
    /// Win: the nozzle tip is released on the nose.
    /// Lose: released on the mouth, the arm, or anywhere else (the floor), or time runs out.
    /// </summary>
    public class NarcanRushGame : Microgame
    {
        private static readonly Color OverdoseBody = new Color(0.62f, 0.66f, 0.72f);
        private static readonly Color AwakeBody = new Color(0.45f, 0.80f, 0.45f);
        private static readonly Color BlueLips = new Color(0.30f, 0.45f, 0.95f);
        private static readonly Color HealthyLips = new Color(0.95f, 0.45f, 0.55f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);
        private static readonly Color AnswerMark = new Color(1.0f, 0.85f, 0.20f, 0.95f);
        private static readonly Color CorrectMark = new Color(0.30f, 0.90f, 0.40f, 0.95f);

        private static readonly Vector2 FacePosition = new Vector2(-1.5f, -0.4f);
        private static readonly Vector2 SprayStart = new Vector2(5.6f, -2.4f);

        /// <summary>Top edge of the floor strip; a dropped spray lands here.</summary>
        private const float FloorTop = -4.2f;

        private NarcanSpray spray;
        private SpriteRenderer body;
        private SpriteRenderer arm;
        private SpriteRenderer lips;
        private SpriteRenderer eyeLeft;
        private SpriteRenderer eyeRight;
        private SpriteRenderer noseMark;
        private string wrongReason = "Wrong spot";

        public override string Title => "Narcan Rush";
        public override string Command => "SPRAY IT!";
        public override string InputHint => "Drag the Narcan spray to the nose";
        public override float BaseTime => 6f;
        public override LearningObjective Objective => LearningObjective.GiveNarcanFast;

        public override string SuccessLesson =>
            "Narcan (naloxone) goes in the nose: nozzle in one nostril, press the plunger. Then call 911 and stay with them.";

        public override string FailLesson =>
            "Narcan only works sprayed into the nose, not the mouth or arm. Nozzle in one nostril, press the plunger, then call 911.";

        public override string WrongActionReason => wrongReason;

        // Drawn friend: full-body monster with a nose (narcan_rush/<monster>_narcan_trouble.png / _awake.png),
        // whole and at regular size like the other minigames, slumped on the couch.
        // Nose and mouth centres measured on each drawing, in its own pixels (y from the top).
        private struct NoseInfo
        {
            public float Width, Height, NoseX, NoseY, MouthX, MouthY;
            public NoseInfo(float w, float h, float nx, float ny, float mx, float my)
            {
                Width = w; Height = h; NoseX = nx; NoseY = ny; MouthX = mx; MouthY = my;
            }
        }

        private static readonly NoseInfo[] Noses =
        {
            new NoseInfo(234, 264, 115, 92, 118, 118),  // blue
            new NoseInfo(208, 260, 105, 75, 105, 100),  // ghost
            new NoseInfo(230, 248, 77, 105, 77, 131),   // green
            new NoseInfo(224, 260, 111, 107, 115, 128), // orange
            new NoseInfo(208, 274, 102, 107, 102, 129), // pink
            new NoseInfo(262, 248, 132, 107, 134, 147), // purple
            new NoseInfo(236, 266, 117, 108, 113, 136)  // red
        };

        private const float WorldPerDrawingPixel = 2.4f / 264f;          // same size as the friends in the other games
        private static readonly Vector2 DrawnFeet = new Vector2(-1.5f, -2.7f); // sitting on the couch cushion
        private const float SpraySizeWithArt = 0.6f;
        private SpriteRenderer closeupArt;  // the drawn friend
        private Monster closeupMonster;

        protected override void OnSetup()
        {
            if (!BuildCloseup())
            {
                BuildCouch();
                BuildFriend();
            }
            else
            {
                PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                    new Vector2(0f, FloorTop - 0.6f), new Vector2(20f, 1.2f), 0);
                ArtSprites.Place("Couch", transform, "couch", new Vector2(0.5f, 0f),
                    new Vector2(DrawnFeet.x, FloorTop), 3.15f, 1);
            }

            var sprayObject = new GameObject("Narcan Spray");
            sprayObject.transform.SetParent(transform, false);
            sprayObject.transform.localPosition = SprayStart;
            spray = sprayObject.AddComponent<NarcanSpray>();
            spray.Build(closeupArt != null ? SpraySizeWithArt : 1f); // smaller next to the regular-size drawing
            spray.Draggable = false;
            spray.Dropped += OnSprayDropped;
        }

        protected override void OnBegin()
        {
            spray.Draggable = true;
        }

        protected override void OnEnd(MicrogameResult result)
        {
            spray.Draggable = false;

            // Over a drawing the mark is see-through so the drawn nose still shows.
            float markAlpha = closeupArt != null ? 0.45f : 0.95f;
            if (result == MicrogameResult.Success)
            {
                noseMark.color = new Color(CorrectMark.r, CorrectMark.g, CorrectMark.b, markAlpha);
                spray.Spray(); // drawn spray: plunger pressed, then the mist
                WakeUp();
            }
            else
            {
                noseMark.color = new Color(AnswerMark.r, AnswerMark.g, AnswerMark.b, markAlpha); // where it should have gone

                // Missed the nose, or time ran out while holding it: the spray drops to the floor.
                // A spray that was never picked up stays where it is.
                if (spray.WasPickedUp && !spray.IsFalling)
                {
                    spray.Fall(FloorTop);
                }
            }
        }

        private void OnSprayDropped(Vector2 tip)
        {
            if (!IsRunning)
            {
                return;
            }

            NarcanZone hit = null;
            foreach (var collider in Physics2D.OverlapPointAll(tip))
            {
                var zone = collider.GetComponent<NarcanZone>();
                if (zone == null)
                {
                    continue;
                }

                // If the tip touches two zones at once, the nose wins.
                if (hit == null || zone.Kind == NarcanZoneKind.Nose)
                {
                    hit = zone;
                }
            }

            if (hit != null && hit.Kind == NarcanZoneKind.Nose)
            {
                Succeed();
                return;
            }

            if (hit == null)
            {
                wrongReason = "You dropped it";
            }
            else if (hit.Kind == NarcanZoneKind.Mouth)
            {
                wrongReason = "That's the mouth";
            }
            else
            {
                wrongReason = "That's the arm";
            }

            Fail();
        }

        private void BuildCouch()
        {
            var couchColor = new Color(0.55f, 0.32f, 0.25f);
            var seatColor = new Color(0.45f, 0.25f, 0.20f);

            PlaceholderArt.Shape("Couch Back", transform, PlaceholderArt.Square, couchColor,
                new Vector2(-1.5f, 0.2f), new Vector2(9f, 4.5f), 1);
            PlaceholderArt.Shape("Couch Seat", transform, PlaceholderArt.Square, seatColor,
                new Vector2(-1.5f, -3.4f), new Vector2(10f, 1.6f), 30);

            // Floor along the bottom of the screen, from FloorTop down past the edge.
            PlaceholderArt.Shape("Floor", transform, PlaceholderArt.Square, new Color(0.78f, 0.66f, 0.50f),
                new Vector2(0f, FloorTop - 0.6f), new Vector2(20f, 1.2f), 0);
        }

        private void BuildFriend()
        {
            Vector2 f = FacePosition;

            body = PlaceholderArt.Shape("Body", transform, PlaceholderArt.Circle, OverdoseBody,
                f, new Vector2(4.2f, 4.8f), 10);

            // Arm resting across the couch, to the right of the body.
            arm = PlaceholderArt.Shape("Arm", transform, PlaceholderArt.Square, OverdoseBody,
                f + new Vector2(3.0f, -1.3f), new Vector2(2.0f, 0.7f), 9);
            AddZone(arm.gameObject, NarcanZoneKind.Arm, false);

            eyeLeft = PlaceholderArt.Shape("Eye L", transform, PlaceholderArt.Square, Ink,
                f + new Vector2(-0.8f, 1.0f), new Vector2(0.6f, 0.1f), 12);
            eyeRight = PlaceholderArt.Shape("Eye R", transform, PlaceholderArt.Square, Ink,
                f + new Vector2(0.8f, 1.0f), new Vector2(0.6f, 0.1f), 12);

            // Ring behind the nose: yellow shows the answer after a fail, green after a save.
            noseMark = PlaceholderArt.Shape("Nose Mark", transform, PlaceholderArt.Circle, Color.clear,
                f + new Vector2(0f, 0.25f), new Vector2(1.05f, 0.9f), 11);

            var nose = PlaceholderArt.Shape("Nose", transform, PlaceholderArt.Circle,
                Color.Lerp(OverdoseBody, Ink, 0.25f), f + new Vector2(0f, 0.25f), new Vector2(0.75f, 0.6f), 13);
            AddZone(nose.gameObject, NarcanZoneKind.Nose, true);

            // Two nostrils so the nose reads as a nose.
            PlaceholderArt.Shape("Nostril L", transform, PlaceholderArt.Circle, Ink,
                f + new Vector2(-0.14f, 0.15f), new Vector2(0.12f, 0.1f), 14);
            PlaceholderArt.Shape("Nostril R", transform, PlaceholderArt.Circle, Ink,
                f + new Vector2(0.14f, 0.15f), new Vector2(0.12f, 0.1f), 14);

            lips = PlaceholderArt.Shape("Mouth", transform, PlaceholderArt.Circle, BlueLips,
                f + new Vector2(0f, -0.75f), new Vector2(1.1f, 0.45f), 12);
            AddZone(lips.gameObject, NarcanZoneKind.Mouth, true);
        }

        // Full-body drawn friend in trouble, on the couch. The nose and mouth zones sit on the drawn nose and mouth.
        private bool BuildCloseup()
        {
            if (!MonsterArt.HasArt)
            {
                return false;
            }

            closeupMonster = MonsterArt.PickDifferent(1)[0];
            string name = MonsterArt.Name(closeupMonster);
            NoseInfo c = Noses[(int)closeupMonster];
            float k = WorldPerDrawingPixel;
            closeupArt = ArtSprites.Place("Friend", transform, name + "_narcan_trouble", new Vector2(0.5f, 0f),
                DrawnFeet, c.Height * k, 10);
            if (closeupArt == null)
            {
                return false;
            }

            Vector2 Point(float px, float py) =>
                new Vector2(DrawnFeet.x + (px - c.Width * 0.5f) * k, DrawnFeet.y + (c.Height - py) * k);

            Vector2 nosePos = Point(c.NoseX, c.NoseY);
            Vector2 mouthPos = Point(c.MouthX, c.MouthY);

            // Tinted circle over the nose after the round: yellow = the answer, green = saved.
            noseMark = PlaceholderArt.Shape("Nose Mark", transform, PlaceholderArt.Circle, Color.clear,
                nosePos, new Vector2(42f * k, 34f * k), 12);

            // Targets sized to the drawn nose (about 30 px wide) and mouth, with a little slack.
            var nose = new GameObject("Nose Zone");
            nose.transform.SetParent(transform, false);
            nose.transform.localPosition = nosePos;
            nose.AddComponent<CircleCollider2D>().radius = 24f * k;
            nose.AddComponent<NarcanZone>().Kind = NarcanZoneKind.Nose;

            var mouth = new GameObject("Mouth Zone");
            mouth.transform.SetParent(transform, false);
            mouth.transform.localPosition = mouthPos;
            mouth.AddComponent<CircleCollider2D>().radius = 9f * k;
            mouth.AddComponent<NarcanZone>().Kind = NarcanZoneKind.Mouth;
            return true;
        }

        private static void AddZone(GameObject target, NarcanZoneKind kind, bool round)
        {
            if (round)
            {
                target.AddComponent<CircleCollider2D>().radius = 0.5f;
            }
            else
            {
                target.AddComponent<BoxCollider2D>().size = Vector2.one;
            }

            target.AddComponent<NarcanZone>().Kind = kind;
        }

        // Narcan worked: colour comes back, lips turn pink, eyes open.
        private void WakeUp()
        {
            if (closeupArt != null)
            {
                // Drawn version: switch to the awake drawing.
                ArtSprites.Swap(closeupArt, MonsterArt.Name(closeupMonster) + "_narcan_awake", new Vector2(0.5f, 0f));
                return;
            }

            body.color = AwakeBody;
            arm.color = AwakeBody;
            lips.color = HealthyLips;

            foreach (var eye in new[] { eyeLeft, eyeRight })
            {
                eye.sprite = PlaceholderArt.Circle;
                eye.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            }
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null || spray == null)
            {
                return;
            }

            // Hide the label once the spray has tipped over on the floor.
            if (spray.IsFalling || Mathf.Abs(Mathf.DeltaAngle(spray.transform.eulerAngles.z, 0f)) > 1f)
            {
                return;
            }

            // "NARCAN" label rides under the spray so players know what they are holding.
            float sprayScale = spray.transform.localScale.y;
            Vector2 p = GuiDraw.WorldPoint(cam, (Vector2)spray.transform.position + new Vector2(0f, -1.15f * sprayScale));
            UiKit.Tag(new Vector2(p.x, p.y + UiKit.U(14f)), "NARCAN", UiKit.Ink);
        }
    }
}
