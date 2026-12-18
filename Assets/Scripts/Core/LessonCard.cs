using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// The "What just happened" card shown after every microgame, win or fail (Figma: 08/09 Lesson Card).
    /// Win: why the action works. Fail: the right move and the sign that was missed.
    /// Call Draw from OnGUI. The card measures its text and grows to fit, so nothing is cut off.
    /// </summary>
    public static class LessonCard
    {
        /// <summary>Badge colour for each learning objective (same as the results screen).</summary>
        public static Color ObjectiveColor(LearningObjective objective)
        {
            switch (objective)
            {
                case LearningObjective.SpotTheSigns: return UiKit.Blue;
                case LearningObjective.GiveNarcanFast: return UiKit.Primary;
                case LearningObjective.ProtectAndCall: return UiKit.Fail;
                default: return UiKit.Green;
            }
        }

        /// <param name="game">The microgame that just finished.</param>
        /// <param name="timeFraction">1 when the card appears, 0 when it is about to close. Drawn as a thin bar.</param>
        public static void Draw(Microgame game, float timeFraction)
        {
            float w = Screen.width;
            float h = Screen.height;
            bool won = game.Result == MicrogameResult.Success;
            Color accent = won ? UiKit.Save : UiKit.Fail;

            UiKit.Dim(0.6f);

            float cardWidth = Mathf.Min(w * 0.9f, UiKit.U(1240f));
            float pad = UiKit.U(72f);
            float inner = cardWidth - pad * 2f;
            float stripe = UiKit.U(22f);
            float badge = UiKit.U(120f);

            var titleStyle = UiKit.Text(UiKit.Font.Display, 72f, TextAnchor.MiddleLeft, false);
            var lessonStyle = UiKit.Text(UiKit.Font.Body, 36f, TextAnchor.UpperLeft);
            var footStyle = UiKit.Text(UiKit.Font.BodyBold, 24f, TextAnchor.MiddleLeft, false);
            string lesson = won ? game.SuccessLesson : game.FailLesson;
            string objective = LearningObjectiveNames.Of(game.Objective).ToUpperInvariant();

            float lessonH = UiKit.HeightOf(lesson, lessonStyle, inner);

            // Header: title, then the objective tag underneath with a clear gap (they used to touch).
            var tagStyle = UiKit.Text(UiKit.Font.BodyBold, 24f, TextAnchor.MiddleCenter, false);
            float titleH = UiKit.Measure("What just happened", titleStyle).y;
            float tagH = UiKit.Measure(objective, tagStyle).y + UiKit.U(18f);
            float titleGap = UiKit.U(18f);
            float headerH = Mathf.Max(badge, titleH + titleGap + tagH);
            float cardHeight = stripe + UiKit.U(54f) + headerH + UiKit.U(30f) + lessonH + UiKit.U(30f) + UiKit.U(14f) + UiKit.U(22f) + UiKit.U(30f) + UiKit.U(48f);
            var card = new Rect((w - cardWidth) * 0.5f, (h - cardHeight) * 0.5f, cardWidth, cardHeight);

            UiKit.Panel(card, UiKit.Paper, 32f, 6f, 8f);
            // Coloured stripe along the top: green for a save, red for a fail.
            float s = Mathf.Max(2f, Mathf.Round(UiKit.U(6f)));
            UiKit.Fill(new Rect(card.x + s, card.y + s, card.width - s * 2f, stripe), accent, 24f);

            float x = card.x + pad;
            float y = card.y + stripe + UiKit.U(54f);

            // Header: objective badge, title, objective tag.
            UiKit.Badge(new Vector2(x + badge * 0.5f, y + headerH * 0.5f), badge, ObjectiveColor(game.Objective), won);
            float tx = x + badge + UiKit.U(28f);
            float ty = y + (headerH - (titleH + titleGap + tagH)) * 0.5f;
            UiKit.Label(new Rect(tx, ty, inner - badge, titleH), "What just happened", titleStyle, UiKit.Ink);
            Vector2 tagSize = UiKit.Measure(objective, tagStyle);
            UiKit.Tag(new Vector2(tx + tagSize.x * 0.5f + UiKit.U(18f), ty + titleH + titleGap + tagH * 0.5f), objective, won ? GuiDraw.GoodColor : GuiDraw.BadColor);
            y += headerH + UiKit.U(30f);

            UiKit.Label(new Rect(x, y, inner, lessonH), lesson, lessonStyle, UiKit.Ink);
            y += lessonH + UiKit.U(30f);

            // How long the card stays up.
            var bar = new Rect(x, y, inner, UiKit.U(14f));
            UiKit.Fill(bar, UiKit.PaperShade);
            UiKit.Fill(new Rect(bar.x, bar.y, Mathf.Max(bar.height, bar.width * Mathf.Clamp01(timeFraction)), bar.height), UiKit.Ink);
            y += bar.height + UiKit.U(22f);

            UiKit.Label(new Rect(x, y, inner, UiKit.U(30f)), "Space or click to continue", footStyle, UiKit.Muted);

            if (won)
            {
                // Tilted "SAVED!" sticker on the top-right corner.
                var sticker = UiKit.Text(UiKit.Font.Display, 34f, TextAnchor.MiddleCenter, false);
                Vector2 size = UiKit.Measure("SAVED!", sticker);
                var rect = new Rect(card.xMax - size.x - UiKit.U(90f), card.y - UiKit.U(34f), size.x + UiKit.U(56f), size.y + UiKit.U(20f));
                Matrix4x4 m = UiKit.BeginRotate(8f, rect.center);
                UiKit.Pill(rect, UiKit.Save, 5f, 5f);
                UiKit.Label(rect, "SAVED!", sticker, UiKit.White);
                UiKit.EndRotate(m);
            }
        }
    }
}
