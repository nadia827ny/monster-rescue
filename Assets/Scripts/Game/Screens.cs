using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Game
{
    /// <summary>
    /// The menu screens around the microgame loop, drawn with IMGUI in the Figma sticker style (UiKit).
    /// Call from OnGUI. Each Draw method returns which button was pressed this frame (or None).
    /// Figma frames: 01 Title, 02 How to Play, 03 Intro, 10 Results, 11 Resources.
    /// </summary>
    public static class Screens
    {
        public enum Choice
        {
            None,
            Play,
            HowToPlay,
            Back,
            Next,
            PlayAgain,
            TitleScreen
        }

        private static readonly LearningObjective[] AllObjectives =
        {
            LearningObjective.SpotTheSigns,
            LearningObjective.GiveNarcanFast,
            LearningObjective.ProtectAndCall,
            LearningObjective.CantTellByLooking
        };

        private static float W => Screen.width;
        private static float H => Screen.height;
        private static float U(float px) => UiKit.U(px);

        // ---------- 01 Title ----------

        public static Choice DrawTitle()
        {
            // Big orange outlined title, slightly tilted.
            var titleStyle = UiKit.Text(UiKit.Font.Display, 150f, TextAnchor.MiddleCenter, false);
            Vector2 ts = UiKit.Measure("MONSTER RESCUE", titleStyle);
            var titleRect = new Rect((W - ts.x) * 0.5f, U(110f), ts.x, ts.y);
            Matrix4x4 m = UiKit.BeginRotate(-2f, titleRect.center);
            UiKit.OutlinedLabel(titleRect, "MONSTER RESCUE", titleStyle, UiKit.Primary, 14f, 12f);
            UiKit.EndRotate(m);

            // Tagline sticker.
            const string tagline = "Be the friend who knows what to do.";
            var tagStyle = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.MiddleCenter, false);
            Vector2 tg = UiKit.Measure(tagline, tagStyle);
            var tagRect = new Rect((W - tg.x) * 0.5f - U(32f), titleRect.yMax + U(26f), tg.x + U(64f), tg.y + U(28f));
            m = UiKit.BeginRotate(1.5f, tagRect.center);
            UiKit.Pill(tagRect, UiKit.White, 5f, 5f);
            UiKit.Label(tagRect, tagline, tagStyle, UiKit.Ink);
            UiKit.EndRotate(m);

            // Buttons.
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Primary);
            float playW = UiKit.ButtonWidth("PLAY", UiKit.ButtonKind.Primary);
            float howW = UiKit.ButtonWidth("HOW TO PLAY", UiKit.ButtonKind.Secondary);
            float gap = U(32f);
            float x = (W - playW - gap - howW) * 0.5f;
            float y = tagRect.yMax + U(36f);
            if (UiKit.Button(new Rect(x, y, playW, bh), "PLAY", UiKit.ButtonKind.Primary))
            {
                return Choice.Play;
            }
            if (UiKit.Button(new Rect(x + playW + gap, y, howW, bh), "HOW TO PLAY", UiKit.ButtonKind.Secondary))
            {
                return Choice.HowToPlay;
            }

            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) ? Choice.Play : Choice.None;
        }

        // ---------- 02 How to Play ----------

        public static Choice DrawHowToPlay()
        {
            UiKit.Dim(0.55f);

            string[] rules =
            {
                "A friend at the party is in trouble. Each round gives you a few seconds to help.",
                "The word at the start tells you what to do, like SPOT IT! or SPRAY IT!",
                "Click and drag with the mouse. Roll ’Em Over uses the arrow keys.",
                "You have 3 lives. A wrong move or running out of time costs one.",
                "Saves in a row earn double, then triple points. Every 6 rounds it speeds up.",
                "After each round, a card explains the real-life move. Press Space to keep going."
            };
            Color[] colors = { UiKit.Primary, UiKit.Blue, UiKit.Highlight, UiKit.Fail, UiKit.Green, new Color(0.94f, 0.35f, 0.54f) };

            float cardW = Mathf.Min(W * 0.9f, U(1180f));
            float pad = U(72f);
            float dot = U(76f);
            float textX = dot + U(28f);
            float textW = cardW - pad * 2f - textX;
            var titleStyle = UiKit.Text(UiKit.Font.Display, 72f, TextAnchor.MiddleLeft, false);
            var body = UiKit.Text(UiKit.Font.Body, 30f, TextAnchor.MiddleLeft);
            float titleH = UiKit.Measure("How to Play", titleStyle).y;

            float rowsH = 0f;
            var rowH = new float[rules.Length];
            for (int i = 0; i < rules.Length; i++)
            {
                rowH[i] = Mathf.Max(dot, UiKit.HeightOf(rules[i], body, textW));
                rowsH += rowH[i] + U(28f);
            }
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Secondary);
            float cardH = U(64f) + titleH + U(28f) + rowsH + bh + U(56f) + U(8f);
            var card = new Rect((W - cardW) * 0.5f, (H - cardH) * 0.5f, cardW, cardH);
            UiKit.Panel(card, UiKit.Paper, 32f, 6f, 8f);

            float x = card.x + pad, y = card.y + U(64f);
            UiKit.Label(new Rect(x, y, cardW - pad * 2f, titleH), "How to Play", titleStyle, UiKit.Ink);
            y += titleH + U(28f);

            var num = UiKit.Text(UiKit.Font.Display, 48f, TextAnchor.MiddleCenter, false);
            for (int i = 0; i < rules.Length; i++)
            {
                var c = new Vector2(x + dot * 0.5f, y + rowH[i] * 0.5f);
                UiKit.Circle(c, dot, colors[i], 5f, 5f);
                UiKit.Label(new Rect(c.x - dot * 0.5f, c.y - dot * 0.5f, dot, dot), (i + 1).ToString(), num, UiKit.Ink);
                UiKit.Label(new Rect(x + textX, y, textW, rowH[i]), rules[i], body, UiKit.Ink);
                y += rowH[i] + U(28f);
            }

            float bw = UiKit.ButtonWidth("BACK", UiKit.ButtonKind.Secondary);
            if (UiKit.Button(new Rect(x, y, bw, bh), "BACK", UiKit.ButtonKind.Secondary) || Input.GetKeyDown(KeyCode.Escape))
            {
                return Choice.Back;
            }
            return Choice.None;
        }

        // ---------- 03 Intro (drawn over the party scene) ----------

        public static void DrawIntroText(PartyScene party)
        {
            string line = !party.Collapsing ? "House party!" : !party.Collapsed ? "Wait..." : "Oh no! Your friend collapsed on the couch.";

            var capStyle = UiKit.Text(UiKit.Font.Display, 48f, TextAnchor.MiddleCenter, false);
            Vector2 cs = UiKit.Measure(line, capStyle);
            var cap = new Rect((W - cs.x) * 0.5f - U(44f), U(70f), cs.x + U(88f), cs.y + U(44f));
            Matrix4x4 m = UiKit.BeginRotate(-1f, cap.center);
            UiKit.Panel(cap, UiKit.White, 28f, 6f, 8f);
            UiKit.Label(cap, line, capStyle, UiKit.Ink);
            UiKit.EndRotate(m);

            if (party.Collapsed)
            {
                const string goal = "You’re the friend who knows what to do. Save as many friends as you can.";
                var goalStyle = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleLeft);
                float maxW = W * 0.86f;
                float star = U(40f);
                float textW = Mathf.Min(UiKit.Measure(goal, goalStyle).x, maxW - star - U(90f));
                float textH = UiKit.HeightOf(goal, goalStyle, textW);
                var box = new Rect((W - (textW + star + U(90f))) * 0.5f, cap.yMax + U(40f), textW + star + U(90f), textH + U(40f));
                UiKit.Fill(box, UiKit.Ink, 22f);
                UiKit.Star(new Rect(box.x + U(36f), box.center.y - star * 0.5f, star, star), UiKit.Highlight, 0f);
                UiKit.Label(new Rect(box.x + U(36f) + star + U(18f), box.y + U(20f), textW, textH), goal, goalStyle, UiKit.White);
            }

            const string hint = "Space or click to start";
            var hintStyle = UiKit.Text(UiKit.Font.BodyBold, 24f, TextAnchor.MiddleCenter, false);
            Vector2 hs = UiKit.Measure(hint, hintStyle);
            var hr = new Rect((W - hs.x) * 0.5f - U(28f), H - hs.y - U(60f), hs.x + U(56f), hs.y + U(24f));
            UiKit.Pill(hr, UiKit.Paper, 4f, 0f);
            UiKit.Label(hr, hint, hintStyle, UiKit.Ink);
        }

        // ---------- 10 Results ----------

        public static Choice DrawResults(RunStats stats)
        {
            DrawConfetti();

            float cardW = Mathf.Min(W * 0.9f, U(1280f));
            float pad = U(72f);
            float inner = cardW - pad * 2f;
            var runOver = UiKit.Text(UiKit.Font.Display, 48f, TextAnchor.MiddleCenter, false);
            var scoreStyle = UiKit.Text(UiKit.Font.BodyBold, 128f, TextAnchor.MiddleCenter, false); // Nunito: Titan One's 0 fills in under the outline
            var statNum = UiKit.Text(UiKit.Font.BodyBold, 48f, TextAnchor.MiddleLeft, false);
            var statLabel = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleLeft, false);
            var small = UiKit.Text(UiKit.Font.BodyBold, 24f, TextAnchor.UpperCenter);
            var tipStyle = UiKit.Text(UiKit.Font.BodyBold, 30f, TextAnchor.MiddleLeft);

            string score = stats.Score.ToString("N0");
            LearningObjective? weakest = stats.WeakestObjective();
            string tip = weakest.HasValue ? TipFor(weakest.Value) : "No fails. You knew every move!";
            float tagW = UiKit.Measure("PRACTICE", UiKit.Text(UiKit.Font.BodyBold, 24f, TextAnchor.MiddleCenter, false)).x + U(36f);
            float tipTextW = inner - U(64f) - tagW - U(20f);
            float tipH = UiKit.HeightOf(tip, tipStyle, tipTextW) + U(44f);

            float runH = UiKit.Measure("Run Over", runOver).y;
            float scoreH = UiKit.Measure(score, scoreStyle).y;
            float statH = U(76f);
            float badge = U(120f);
            float labelH = U(64f);
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Primary);
            float cardH = U(56f) + runH + U(10f) + scoreH + U(24f) + statH + U(30f) + U(30f) + U(16f) + badge + U(10f) + labelH + U(24f) + tipH + U(30f) + bh + U(56f);
            var card = new Rect((W - cardW) * 0.5f, Mathf.Max(U(20f), (H - cardH) * 0.5f), cardW, cardH);
            UiKit.Panel(card, UiKit.Paper, 32f, 6f, 8f);

            float x = card.x + pad, y = card.y + U(56f);
            UiKit.Label(new Rect(card.x, y, cardW, runH), "Run Over", runOver, UiKit.Muted);
            y += runH + U(10f);
            UiKit.OutlinedLabel(new Rect(card.x, y, cardW, scoreH), score, scoreStyle, UiKit.Primary, 10f, 8f);
            y += scoreH + U(24f);

            // Stat pills.
            string friends = stats.FriendsSaved == 1 ? "friend saved" : "friends saved";
            string[] nums = { stats.FriendsSaved.ToString(), stats.BestStreak.ToString() };
            string[] labels = { friends, "best streak" };
            float[] widths = new float[2];
            float total = U(24f);
            for (int i = 0; i < 2; i++)
            {
                widths[i] = UiKit.Measure(nums[i], statNum).x + U(14f) + UiKit.Measure(labels[i], statLabel).x + U(56f);
                total += widths[i];
            }
            float sx = card.x + (cardW - total) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                var r = new Rect(sx, y, widths[i], statH);
                UiKit.Pill(r, UiKit.White, 4f, 5f);
                float nw = UiKit.Measure(nums[i], statNum).x;
                UiKit.Label(new Rect(r.x + U(28f), r.y, nw, r.height), nums[i], statNum, UiKit.Ink);
                UiKit.Label(new Rect(r.x + U(28f) + nw + U(14f), r.y, r.width, r.height), labels[i], statLabel, UiKit.Muted);
                sx += widths[i] + U(24f);
            }
            y += statH + U(30f);

            // Badges.
            UiKit.Label(new Rect(card.x, y, cardW, U(30f)), $"RESCUE BADGES  {stats.Badges.Count} of 4", UiKit.Text(UiKit.Font.BodyBold, 24f), UiKit.Muted);
            y += U(30f) + U(16f);
            float slot = U(220f);
            float bx = card.x + (cardW - slot * AllObjectives.Length) * 0.5f;
            for (int i = 0; i < AllObjectives.Length; i++)
            {
                bool earned = stats.Badges.Contains(AllObjectives[i]);
                float cx = bx + slot * (i + 0.5f);
                UiKit.Badge(new Vector2(cx, y + badge * 0.5f), badge, LessonCard.ObjectiveColor(AllObjectives[i]), earned);
                UiKit.Label(new Rect(cx - slot * 0.5f, y + badge + U(10f), slot, labelH), LearningObjectiveNames.Of(AllObjectives[i]), small,
                    earned ? UiKit.Ink : UiKit.Muted);
            }
            y += badge + U(10f) + labelH + U(24f);

            // Practice tip.
            var tipRect = new Rect(x, y, inner, tipH);
            UiKit.Panel(tipRect, UiKit.Highlight, 22f, 4f, 0f);
            Rect tag = UiKit.Tag(new Vector2(tipRect.x + U(32f) + tagW * 0.5f, tipRect.center.y), weakest.HasValue ? "PRACTICE" : "PERFECT", weakest.HasValue ? GuiDraw.BadColor : GuiDraw.GoodColor);
            UiKit.Label(new Rect(tag.xMax + U(20f), tipRect.y, tipTextW, tipH), tip, tipStyle, UiKit.Ink);
            y += tipH + U(30f);

            float bw = UiKit.ButtonWidth("NEXT", UiKit.ButtonKind.Primary);
            if (UiKit.Button(new Rect(card.x + (cardW - bw) * 0.5f, y, bw, bh), "NEXT", UiKit.ButtonKind.Primary) || Input.GetKeyDown(KeyCode.Space))
            {
                return Choice.Next;
            }
            return Choice.None;
        }

        // ---------- 11 Resources ----------

        public static Choice DrawResources()
        {
            (Color color, string mark, string head, string body)[] items =
            {
                (UiKit.Fail, "911", "Call 911", "If someone won’t wake up, is barely breathing, or has blue or gray lips, call right away."),
                (UiKit.Primary, "Rx", "Get Narcan (naloxone)", "Narcan nasal spray is sold at pharmacies without a prescription. Many health departments and schools give it out free."),
                (UiKit.Blue, "24/7", "SAMHSA National Helpline: 1-800-662-4357", "Free, confidential, 24/7 help and treatment referrals for substance use, in English and Spanish.")
            };

            float cardW = Mathf.Min(W * 0.92f, U(1320f));
            float pad = U(72f);
            float inner = cardW - pad * 2f;
            float mark = U(104f);
            float textW = inner - U(56f) - mark - U(28f);
            var titleStyle = UiKit.Text(UiKit.Font.Display, 72f, TextAnchor.MiddleLeft, false);
            var head = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.UpperLeft);
            var body = UiKit.Text(UiKit.Font.Body, 30f, TextAnchor.UpperLeft);

            float titleH = UiKit.Measure("In Real Life", titleStyle).y;
            var rowH = new float[items.Length];
            float rowsH = 0f;
            for (int i = 0; i < items.Length; i++)
            {
                float content = UiKit.HeightOf(items[i].head, head, textW) + U(6f) + UiKit.HeightOf(items[i].body, body, textW);
                rowH[i] = Mathf.Max(mark, content) + U(48f);
                rowsH += rowH[i] + U(28f);
            }
            float bh = UiKit.ButtonHeight(UiKit.ButtonKind.Primary);
            float cardH = U(64f) + titleH + U(28f) + rowsH + bh + U(60f) + U(8f);
            var card = new Rect((W - cardW) * 0.5f, Mathf.Max(U(20f), (H - cardH) * 0.5f), cardW, cardH);
            UiKit.Panel(card, UiKit.Paper, 32f, 6f, 8f);

            float x = card.x + pad, y = card.y + U(64f);
            UiKit.Label(new Rect(x, y, inner, titleH), "In Real Life", titleStyle, UiKit.Ink);
            y += titleH + U(28f);

            for (int i = 0; i < items.Length; i++)
            {
                var row = new Rect(x, y, inner, rowH[i]);
                UiKit.Panel(row, UiKit.White, 24f, 4f, 0f);
                var c = new Vector2(row.x + U(28f) + mark * 0.5f, row.center.y);
                UiKit.Circle(c, mark, items[i].color, 5f, 5f);
                var markStyle = UiKit.Text(UiKit.Font.Display, items[i].mark.Length > 3 ? 28f : 34f, TextAnchor.MiddleCenter, false);
                UiKit.Label(new Rect(c.x - mark * 0.5f, c.y - mark * 0.5f, mark, mark), items[i].mark, markStyle, UiKit.White);

                float tx = row.x + U(28f) + mark + U(28f);
                float ty = row.y + U(24f);
                float hh = UiKit.HeightOf(items[i].head, head, textW);
                Color headColor = items[i].color == UiKit.Blue ? UiKit.Ink : items[i].color;
                UiKit.Label(new Rect(tx, ty, textW, hh), items[i].head, head, headColor);
                UiKit.Label(new Rect(tx, ty + hh + U(6f), textW, UiKit.HeightOf(items[i].body, body, textW)), items[i].body, body, UiKit.Ink);
                y += rowH[i] + U(28f);
            }

            float againW = UiKit.ButtonWidth("PLAY AGAIN", UiKit.ButtonKind.Primary);
            float titleW = UiKit.ButtonWidth("TITLE SCREEN", UiKit.ButtonKind.Secondary);
            if (UiKit.Button(new Rect(x, y, againW, bh), "PLAY AGAIN", UiKit.ButtonKind.Primary) || Input.GetKeyDown(KeyCode.Space))
            {
                return Choice.PlayAgain;
            }
            if (UiKit.Button(new Rect(x + againW + U(28f), y, titleW, bh), "TITLE SCREEN", UiKit.ButtonKind.Secondary))
            {
                return Choice.TitleScreen;
            }
            return Choice.None;
        }

        // ---------- Helpers ----------

        private static string TipFor(LearningObjective objective)
        {
            switch (objective)
            {
                case LearningObjective.SpotTheSigns:
                    return "Can you wake them? Are they breathing? Are their lips blue or gray? If not waking, it's an emergency.";
                case LearningObjective.GiveNarcanFast:
                    return "Narcan goes in the nose: nozzle in one nostril, press the plunger, then call 911.";
                case LearningObjective.ProtectAndCall:
                    return "Call 911 right away, then roll them on their side with the top knee bent and head tilted back.";
                case LearningObjective.CantTellByLooking:
                    return "Fake pills can look real. Test with a fentanyl test strip, and never mix pills with alcohol.";
                default:
                    return "";
            }
        }

        // Soft confetti behind the results card (fixed pattern, so it doesn't flicker).
        private static void DrawConfetti()
        {
            Color[] cols = { new Color(0.94f, 0.35f, 0.54f, 0.55f), new Color(0.42f, 0.84f, 0.88f, 0.55f), new Color(1f, 0.82f, 0.25f, 0.6f), new Color(0.61f, 0.96f, 0.42f, 0.55f), new Color(0.95f, 0.42f, 0.11f, 0.5f) };
            for (int i = 0; i < 26; i++)
            {
                float x = (i * 137 % 1900) / 1920f * W;
                float y = (i * 89 % 1060) / 1080f * H;
                var r = new Rect(x, y, U(22f), U(12f));
                Matrix4x4 m = UiKit.BeginRotate((i * 47) % 180, r.center);
                UiKit.Fill(r, cols[i % cols.Length], 4f);
                UiKit.EndRotate(m);
            }
        }
    }
}
