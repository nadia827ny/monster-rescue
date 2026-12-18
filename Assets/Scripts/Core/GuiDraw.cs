using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// Small helpers for on-screen text and boxes (IMGUI). Call only from OnGUI.
    /// Text sizes follow the smaller side of the screen (16:9 reference), so text stays readable in a small
    /// Game view and never overflows a narrow one.
    /// Fonts follow the Figma UI: Big and Medium use Titan One (bubbly), Body and Small use Nunito (readable).
    /// The full sticker look (panels, buttons, tags) lives in UiKit.
    /// </summary>
    public static class GuiDraw
    {
        private static GUIStyle big;
        private static GUIStyle medium;
        private static GUIStyle body;
        private static GUIStyle small;

        /// <summary>Headlines: "SPOT IT!", "SAVED!". Titan One.</summary>
        public static GUIStyle Big => Style(ref big, 0.10f, 28, UiKit.Font.Display, TextAnchor.MiddleCenter);

        /// <summary>Card titles. Titan One.</summary>
        public static GUIStyle Medium => Style(ref medium, 0.06f, 22, UiKit.Font.Display, TextAnchor.MiddleCenter);

        /// <summary>Lesson sentences: large, left-aligned, wraps. Nunito SemiBold.</summary>
        public static GUIStyle Body => Style(ref body, 0.05f, 20, UiKit.Font.Body, TextAnchor.UpperLeft);

        /// <summary>Hints and labels. Nunito ExtraBold.</summary>
        public static GUIStyle Small => Style(ref small, 0.038f, 16, UiKit.Font.BodyBold, TextAnchor.MiddleCenter);

        public static readonly Color DarkText = UiKit.Ink;
        public static readonly Color GoodColor = new Color(0.10f, 0.55f, 0.22f); // a darker shade of UiKit.Save, for text on paper
        public static readonly Color BadColor = new Color(0.80f, 0.20f, 0.16f);   // a darker shade of UiKit.Fail, for text on paper

        /// <summary>Height to size text against: screen height, capped so wide-but-short or narrow windows still fit.</summary>
        public static float UnitHeight => Mathf.Min(Screen.height, Screen.width * 9f / 16f);

        public static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            // Set every state, not just normal: otherwise the skin's own colour shows
            // until the mouse moves over the text (the "hover to read it" bug).
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
            style.onNormal.textColor = color;
            style.onHover.textColor = color;
            style.onActive.textColor = color;
            style.onFocused.textColor = color;
            GUI.Label(rect, text, style);
        }

        /// <summary>Height the text needs at this width, so boxes can grow to fit it.</summary>
        public static float HeightOf(string text, GUIStyle style, float width)
        {
            return style.CalcHeight(new GUIContent(text), width);
        }

        public static void Box(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color * old;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Screen rect (IMGUI coordinates) of a given pixel size, centred on a world point.</summary>
        public static Rect WorldRect(Camera cam, Vector2 world, float width, float height)
        {
            Vector3 screen = cam.WorldToScreenPoint(world);
            return new Rect(screen.x - width * 0.5f, Screen.height - screen.y - height * 0.5f, width, height);
        }

        /// <summary>Screen point (IMGUI coordinates) of a world point.</summary>
        public static Vector2 WorldPoint(Camera cam, Vector2 world)
        {
            Vector3 screen = cam.WorldToScreenPoint(world);
            return new Vector2(screen.x, Screen.height - screen.y);
        }

        /// <summary>
        /// A sticker tag (white, ink outline, small hard shadow) with text, centred on a world point.
        /// border = true draws the speech-bubble version (with a tail) instead.
        /// </summary>
        public static void WorldTag(Camera cam, Vector2 world, string text, GUIStyle style, Color color, bool border)
        {
            Vector2 p = WorldPoint(cam, world);
            if (border)
            {
                UiKit.SpeechBubble(p, text);
            }
            else
            {
                UiKit.Tag(p, text, color);
            }
        }

        public static void Shade(Color color)
        {
            Box(new Rect(0, 0, Screen.width, Screen.height), color);
        }

        private static GUIStyle Style(ref GUIStyle style, float sizeFraction, int minSize, UiKit.Font font, TextAnchor anchor)
        {
            if (style == null)
            {
                Font asset = UiKit.FontAsset(font);
                style = new GUIStyle(GUI.skin.label)
                {
                    font = asset,
                    alignment = anchor,
                    fontStyle = asset == null && font != UiKit.Font.Body ? FontStyle.Bold : FontStyle.Normal,
                    wordWrap = true,
                    richText = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            style.fontSize = Mathf.Max(minSize, Mathf.RoundToInt(UnitHeight * sizeFraction));
            return style;
        }
    }
}
