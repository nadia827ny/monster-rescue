using System.Collections.Generic;
using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.SpotTheSigns
{
    /// <summary>
    /// Learning objective: spot the signs.
    /// Three monsters on a couch. Two are just asleep (breathing, snoring).
    /// One is overdosing (no breathing, blue lips, greyish skin).
    /// Win: click the overdosing monster. Lose: click a sleeping one, or time runs out.
    /// </summary>
    public class SpotTheSignsGame : Microgame
    {
        private static readonly Color[] MonsterColors =
        {
            new Color(0.45f, 0.80f, 0.45f), // green
            new Color(0.95f, 0.60f, 0.25f), // orange
            new Color(0.70f, 0.50f, 0.90f), // purple
            new Color(0.95f, 0.80f, 0.30f), // yellow
            new Color(0.40f, 0.75f, 0.90f), // sky blue
            new Color(0.95f, 0.55f, 0.70f)  // pink
        };

        private static readonly Color CorrectMark = new Color(0.30f, 0.90f, 0.40f, 0.9f);
        private static readonly Color WrongMark = new Color(0.95f, 0.25f, 0.25f, 0.9f);
        private static readonly Color AnswerMark = new Color(1.0f, 0.85f, 0.20f, 0.9f);

        private readonly List<SpotMonster> monsters = new List<SpotMonster>();
        private SpotMonster picked;
        public override string Title => "Spot the Signs";
        public override string Command => "SPOT IT!";
        public override string InputHint => "Hover to nudge. Click the friend who won't wake up.";
        public override float BaseTime => 7f;
        public override LearningObjective Objective => LearningObjective.SpotTheSigns;

        public override string SuccessLesson =>
            "They wouldn't wake up, weren't breathing, and had blue lips. That's an overdose, not sleep. Act right away.";

        public override string FailLesson =>
            "Won't wake up when you nudge them? Slow or no breathing? Blue or gray lips? That's an overdose. Call 911. Don't let them sleep it off.";

        public override string WrongActionReason => "That friend was just asleep";

        protected override void OnSetup()
        {
            BuildCouch();

            int overdosingIndex = Random.Range(0, 3);
            var colors = new List<Color>(MonsterColors);
            float[] seatX = { -3.6f, 0f, 3.6f };
            Monster[] drawings = MonsterArt.HasArt ? MonsterArt.PickDifferent(3) : null; // hand-drawn monsters

            for (int i = 0; i < 3; i++)
            {
                int colorIndex = Random.Range(0, colors.Count);
                Color color = colors[colorIndex];
                colors.RemoveAt(colorIndex);

                var go = new GameObject("Monster " + (i + 1));
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(seatX[i], -0.3f, 0f);

                var monster = go.AddComponent<SpotMonster>();
                monster.Build(color, i == overdosingIndex, drawings != null ? drawings[i] : (Monster?)null);
                monster.SetClickable(false);
                monster.Clicked += OnMonsterClicked;
                monsters.Add(monster);
            }
        }

        protected override void OnBegin()
        {
            foreach (var monster in monsters)
            {
                monster.SetClickable(true);
            }
        }

        protected override void OnEnd(MicrogameResult result)
        {
            foreach (var monster in monsters)
            {
                monster.SetClickable(false);
                monster.SetNudgeEnabled(false);
                if (monster.IsOverdosing)
                {
                    monster.Mark(result == MicrogameResult.Success ? CorrectMark : AnswerMark);
                }
            }

            if (result == MicrogameResult.Fail && picked != null)
            {
                picked.Mark(WrongMark);
            }
        }

        private void OnMonsterClicked(SpotMonster monster)
        {
            if (!IsRunning)
            {
                return;
            }

            picked = monster;
            if (monster.IsOverdosing)
            {
                Succeed();
            }
            else
            {
                Fail();
            }
        }

        private void BuildCouch()
        {
            var couchColor = new Color(0.55f, 0.32f, 0.25f);
            var seatColor = new Color(0.45f, 0.25f, 0.20f);

            // Drawn couch behind the three monsters (they sit on the cushions); blocks if the drawing is missing.
            if (ArtSprites.Place("Couch", transform, "couch", new Vector2(0.5f, 0f),
                    new Vector2(0f, -3.8f), 5.9f, 1) != null)
            {
                return;
            }

            PlaceholderArt.Shape("Couch Back", transform, PlaceholderArt.Square, couchColor,
                new Vector2(0f, -0.2f), new Vector2(11.5f, 2.6f), 1);
            PlaceholderArt.Shape("Couch Seat", transform, PlaceholderArt.Square, seatColor,
                new Vector2(0f, -1.7f), new Vector2(12f, 1.1f), 20);
            PlaceholderArt.Shape("Couch Arm L", transform, PlaceholderArt.Square, seatColor,
                new Vector2(-6.1f, -1.0f), new Vector2(0.9f, 2.4f), 21);
            PlaceholderArt.Shape("Couch Arm R", transform, PlaceholderArt.Square, seatColor,
                new Vector2(6.1f, -1.0f), new Vector2(0.9f, 2.4f), 21);
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            // A nudged sleeping monster says "Hm?". The overdosing one never reacts.
            foreach (var monster in monsters)
            {
                if (!monster.IsStirring)
                {
                    continue;
                }

                // Speech bubble (Figma 12), tail pointing down at the nudged monster.
                Vector2 p = GuiDraw.WorldPoint(cam, (Vector2)monster.transform.position + new Vector2(0.15f, 1.75f));
                UiKit.SpeechBubble(p, "Hm?");
            }
        }
    }
}
