using System.Collections.Generic;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// The game's UI look, matching the Figma file "Monster Rescue — UI" (sticker style):
    /// thick ink outlines, flat monster colours, hard drop shadows, rounded shapes.
    /// Fonts: Titan One (bubbly: titles, commands, headings, buttons, score) and Nunito (readable text).
    /// Draws with IMGUI, so call everything from OnGUI. Sizes are given for a 1080-pixel-tall screen and
    /// scale with the screen (see U()).
    /// Shapes are made from small generated textures (rounded rectangles drawn as 9-slices, stars, arrows).
    /// </summary>
    public static class UiKit
    {
        // ---------- Palette (same names as the Figma colour variables) ----------
        public static readonly Color Ink = Hex(0x1C1822);
        public static readonly Color Paper = Hex(0xFFF6E6);
        public static readonly Color PaperShade = Hex(0xF3E2C4);
        public static readonly Color White = Color.white;
        public static readonly Color Primary = Hex(0xF26A1B);
        public static readonly Color Highlight = Hex(0xFFD23F);
        public static readonly Color Save = Hex(0x3DBE5A);
        public static readonly Color Fail = Hex(0xE2453C);
        public static readonly Color Blue = Hex(0x6AD5E0);
        public static readonly Color Green = Hex(0x9CF56B);
        public static readonly Color Muted = Hex(0x6E6676);

        public enum Font
        {
            Display,   // Titan One
            Body,      // Nunito SemiBold
            BodyBold   // Nunito ExtraBold
        }

        public enum ButtonKind
        {
            Primary,   // orange: main actions
            Secondary, // paper: other menu actions
            Choice     // white: in-game answers, plain so they don't give the answer away
        }

        private static UnityEngine.Font titan, nunitoSemi, nunitoExtra;
        private static bool fontsLoaded;
        private static readonly Dictionary<string, GUIStyle> BoxStyles = new Dictionary<string, GUIStyle>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, GUIStyle> TextStyles = new Dictionary<string, GUIStyle>();

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
        }

        /// <summary>Converts a size designed for a 1080-pixel-tall screen to this screen.</summary>
        public static float U(float px1080)
        {
            return px1080 * GuiDraw.UnitHeight / 1080f;
        }

        private static float Stroke(float px1080)
        {
            return Mathf.Max(2f, Mathf.Round(U(px1080)));
        }

        // ---------- Fonts and text ----------

        private static void LoadFonts()
        {
            if (fontsLoaded)
            {
                return;
            }
            fontsLoaded = true;
            titan = Resources.Load<UnityEngine.Font>("Fonts/TitanOne-Regular");
            nunitoSemi = Resources.Load<UnityEngine.Font>("Fonts/Nunito-SemiBold");
            nunitoExtra = Resources.Load<UnityEngine.Font>("Fonts/Nunito-ExtraBold");
            if (titan == null || nunitoSemi == null || nunitoExtra == null)
            {
                Debug.LogWarning("[Monster Rescue] UI fonts missing from Assets/Resources/Fonts; using the default font.");
            }
        }

        public static UnityEngine.Font FontAsset(Font font)
        {
            LoadFonts();
            switch (font)
            {
                case Font.Display: return titan;
                case Font.BodyBold: return nunitoExtra;
                default: return nunitoSemi;
            }
        }

        /// <summary>A text style in one of the UI fonts. size is for a 1080-pixel-tall screen.</summary>
        public static GUIStyle Text(Font font, float size, TextAnchor anchor = TextAnchor.MiddleCenter, bool wrap = true)
        {
            string key = $"{font}|{anchor}|{wrap}|{size}"; // size too: two sizes of one style on a screen must not share (and resize) one GUIStyle
            if (!TextStyles.TryGetValue(key, out var style))
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    font = FontAsset(font),
                    fontStyle = FontAsset(font) == null && font != Font.Body ? FontStyle.Bold : FontStyle.Normal,
                    alignment = anchor,
                    wordWrap = wrap,
                    richText = false,
                    clipping = TextClipping.Overflow,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                TextStyles[key] = style;
            }
            style.fontSize = Mathf.Max(11, Mathf.RoundToInt(U(size)));
            return style;
        }

        public static void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            GuiDraw.Label(rect, text, style, color);
        }

        /// <summary>Text with a thick ink outline and a hard shadow, like the Figma title and command lettering.</summary>
        public static void OutlinedLabel(Rect rect, string text, GUIStyle style, Color fill, float outline1080, float shadow1080)
        {
            float o = Mathf.Max(1f, U(outline1080));
            float s = U(shadow1080);
            if (s > 0f)
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI * 2f / 12f;
                    Label(new Rect(rect.x + Mathf.Cos(a) * o, rect.y + s + Mathf.Sin(a) * o, rect.width, rect.height), text, style, Ink);
                }
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                Label(new Rect(rect.x + Mathf.Cos(a) * o, rect.y + Mathf.Sin(a) * o, rect.width, rect.height), text, style, Ink);
            }
            Label(rect, text, style, fill);
        }

        public static Vector2 Measure(string text, GUIStyle style)
        {
            return style.CalcSize(new GUIContent(text));
        }

        public static float HeightOf(string text, GUIStyle style, float width)
        {
            return style.CalcHeight(new GUIContent(text), width);
        }

        // ---------- Panels, pills, circles ----------

        /// <summary>
        /// Rounded panel with an ink outline and a hard drop shadow. All sizes are for a 1080-pixel-tall screen.
        /// radius1080 &lt; 0 means fully rounded ends (pill / circle).
        /// </summary>
        public static void Panel(Rect rect, Color fill, float radius1080 = 32f, float stroke1080 = 6f, float shadow1080 = 8f)
        {
            float maxR = Mathf.Min(rect.width, rect.height) * 0.5f;
            int r = Mathf.Clamp(Mathf.RoundToInt(radius1080 < 0f ? maxR : U(radius1080)), 1, Mathf.Max(1, Mathf.FloorToInt(maxR)));
            int s = stroke1080 > 0f ? Mathf.RoundToInt(Stroke(stroke1080)) : 0;
            float sh = shadow1080 > 0f ? Mathf.Max(2f, Mathf.Round(U(shadow1080))) : 0f;

            if (sh > 0f)
            {
                DrawRounded(new Rect(rect.x, rect.y + sh, rect.width, rect.height), r, 0, Ink, Ink);
            }
            DrawRounded(rect, r, s, fill, Ink);
        }

        public static void Pill(Rect rect, Color fill, float stroke1080 = 4f, float shadow1080 = 0f)
        {
            Panel(rect, fill, -1f, stroke1080, shadow1080);
        }

        public static void Circle(Vector2 center, float diameterPx, Color fill, float stroke1080 = 5f, float shadow1080 = 0f)
        {
            Panel(new Rect(center.x - diameterPx * 0.5f, center.y - diameterPx * 0.5f, diameterPx, diameterPx), fill, -1f, stroke1080, shadow1080);
        }

        /// <summary>Plain rounded fill with no outline or shadow (bars, highlights).</summary>
        public static void Fill(Rect rect, Color color, float radius1080 = -1f)
        {
            float maxR = Mathf.Min(rect.width, rect.height) * 0.5f;
            int r = Mathf.Clamp(Mathf.RoundToInt(radius1080 < 0f ? maxR : U(radius1080)), 1, Mathf.Max(1, Mathf.FloorToInt(maxR)));
            if (rect.width < 1f || rect.height < 1f)
            {
                return;
            }
            DrawRounded(rect, r, 0, color, color);
        }

        private static void DrawRounded(Rect rect, int r, int stroke, Color fill, Color strokeColor)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            string key = $"rr|{r}|{stroke}|{ColorUtility.ToHtmlStringRGBA(fill)}|{ColorUtility.ToHtmlStringRGBA(strokeColor)}";
            if (!BoxStyles.TryGetValue(key, out var style))
            {
                var tex = MakeRoundedTexture(r, stroke, fill, strokeColor);
                style = new GUIStyle { border = new RectOffset(r + 1, r + 1, r + 1, r + 1) };
                style.normal.background = tex;
                BoxStyles[key] = style;
            }
            style.Draw(rect, GUIContent.none, false, false, false, false);
        }

        private static Texture2D MakeRoundedTexture(int r, int stroke, Color fill, Color strokeColor)
        {
            int n = 2 * r + 2;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float half = n * 0.5f;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - (half - r), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - (half - r), 0f);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - r; // < 0 inside the shape
                    float outer = Mathf.Clamp01(0.5f - d);
                    Color c = stroke > 0 ? Color.Lerp(strokeColor, fill, Mathf.Clamp01(0.5f - (d + stroke))) : fill;
                    c.a *= outer;
                    px[y * n + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // ---------- Shapes: star, arrow, bubble tail ----------

        /// <summary>A five-point star with an ink outline (badges, goal line).</summary>
        public static void Star(Rect rect, Color fill, float strokeFraction = 0.08f)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float rad = i % 2 == 0 ? 0.46f : 0.21f;
                pts[i] = new Vector2(0.5f + Mathf.Cos(a) * rad, 0.53f + Mathf.Sin(a) * rad);
            }
            DrawPolygon(rect, "star", pts, fill, strokeFraction);
        }

        /// <summary>Arrow for key caps: direction 0 = right, 1 = up, 2 = left, 3 = down.</summary>
        public static void Arrow(Rect rect, int direction, Color color)
        {
            Vector2[] right =
            {
                new Vector2(0.16f, 0.42f), new Vector2(0.54f, 0.42f), new Vector2(0.54f, 0.22f), new Vector2(0.86f, 0.5f),
                new Vector2(0.54f, 0.78f), new Vector2(0.54f, 0.58f), new Vector2(0.16f, 0.58f)
            };
            var pts = new Vector2[right.Length];
            float angle = -direction * Mathf.PI * 0.5f; // GUI y points down, so "up" is a negative turn
            for (int i = 0; i < right.Length; i++)
            {
                Vector2 p = right[i] - new Vector2(0.5f, 0.5f);
                pts[i] = new Vector2(0.5f + p.x * Mathf.Cos(angle) - p.y * Mathf.Sin(angle), 0.5f + p.x * Mathf.Sin(angle) + p.y * Mathf.Cos(angle));
            }
            DrawPolygon(rect, "arrow" + direction, pts, color, 0f);
        }

        /// <summary>A tick mark (done steps). Drawn as a shape because the font subset has no ✓.</summary>
        public static void Check(Rect rect, Color color)
        {
            Vector2[] pts =
            {
                new Vector2(0.10f, 0.52f), new Vector2(0.26f, 0.36f), new Vector2(0.42f, 0.52f),
                new Vector2(0.76f, 0.16f), new Vector2(0.92f, 0.32f), new Vector2(0.42f, 0.84f)
            };
            DrawPolygon(rect, "check", pts, color, 0f);
        }

        private static void DrawPolygon(Rect rect, string name, Vector2[] pts, Color fill, float strokeFraction)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            string key = $"poly|{name}|{strokeFraction}|{ColorUtility.ToHtmlStringRGBA(fill)}";
            if (!Textures.TryGetValue(key, out var tex))
            {
                tex = MakePolygonTexture(pts, 128, fill, Ink, strokeFraction);
                Textures[key] = tex;
            }
            GUI.DrawTexture(rect, tex);
        }

        private static Texture2D MakePolygonTexture(Vector2[] pts, int size, Color fill, Color stroke, float strokeFraction)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            float strokePx = strokeFraction * size;
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    // Points are in GUI space (y down); texture rows count from the bottom.
                    var p = new Vector2((i + 0.5f) / size, 1f - (j + 0.5f) / size);
                    bool inside = false;
                    float best = float.MaxValue;
                    for (int k = 0, l = pts.Length - 1; k < pts.Length; l = k++)
                    {
                        Vector2 a = pts[k], b = pts[l];
                        if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                        {
                            inside = !inside;
                        }
                        Vector2 ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                        best = Mathf.Min(best, (a + ab * t - p).magnitude);
                    }
                    float d = (inside ? -best : best) * size; // signed distance in pixels, < 0 inside
                    float outer = Mathf.Clamp01(0.5f - d);
                    Color c = strokePx > 0f ? Color.Lerp(stroke, fill, Mathf.Clamp01(0.5f - (d + strokePx))) : fill;
                    c.a *= outer;
                    px[j * size + i] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        // ---------- Composite pieces ----------

        /// <summary>Sticker button. Returns true when clicked. Disabled (greyed) when GUI.enabled is false.</summary>
        public static bool Button(Rect rect, string label, ButtonKind kind)
        {
            Color fill = kind == ButtonKind.Primary ? Primary : kind == ButtonKind.Secondary ? Paper : White;
            float stroke = kind == ButtonKind.Choice ? 4f : 5f;
            float shadow = kind == ButtonKind.Choice ? 5f : 8f;
            bool enabled = GUI.enabled;
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            bool down = hover && Input.GetMouseButton(0);

            Color old = GUI.color;
            if (!enabled)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
            }

            Rect face = rect;
            if (down)
            {
                face.y += U(shadow) * 0.6f;
            }
            Panel(face, hover ? Color.Lerp(fill, White, 0.15f) : fill, 22f, stroke, down ? shadow * 0.4f : shadow);

            var style = kind == ButtonKind.Choice ? Text(Font.BodyBold, 30) : Text(Font.Display, 34);
            Label(face, label, style, Ink);
            GUI.color = old;

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none) && enabled;
            if (clicked)
            {
                Sound.Play(Sfx.ButtonClick);
            }
            return clicked;
        }

        /// <summary>Width a button needs for its label (for a 1080 screen layout).</summary>
        public static float ButtonWidth(string label, ButtonKind kind)
        {
            var style = kind == ButtonKind.Choice ? Text(Font.BodyBold, 30) : Text(Font.Display, 34);
            return Measure(label, style).x + U(kind == ButtonKind.Choice ? 64f : 112f);
        }

        public static float ButtonHeight(ButtonKind kind)
        {
            return U(kind == ButtonKind.Choice ? 68f : 86f);
        }

        /// <summary>Small white label tag (object labels, objective names). tone: ink, red or green text.</summary>
        public static Rect Tag(Vector2 center, string text, Color textColor, float size1080 = 24f)
        {
            var style = Text(Font.BodyBold, size1080, TextAnchor.MiddleCenter, false);
            Vector2 sz = Measure(text, style);
            var rect = new Rect(center.x - sz.x * 0.5f - U(18f), center.y - sz.y * 0.5f - U(9f), sz.x + U(36f), sz.y + U(18f));
            Panel(rect, White, 14f, 4f, 5f);
            Label(rect, text, style, textColor);
            return rect;
        }

        /// <summary>Speech bubble with a tail pointing down-left at the speaker. center = middle of the bubble body.</summary>
        public static Rect SpeechBubble(Vector2 center, string text, float size1080 = 30f)
        {
            var style = Text(Font.BodyBold, size1080, TextAnchor.MiddleCenter, false);
            Vector2 sz = Measure(text, style);
            var rect = new Rect(center.x - sz.x * 0.5f - U(28f), center.y - sz.y * 0.5f - U(16f), sz.x + U(56f), sz.y + U(32f));
            float s = Stroke(4f);

            Panel(rect, White, 26f, 4f, 0f);

            // Tail: white triangle with ink edges, joined into the bubble's bottom edge.
            float tw = U(36f), th = U(30f);
            float tx = rect.x + Mathf.Min(U(34f), rect.width * 0.3f);
            DrawPolygon(new Rect(tx - s, rect.yMax - s * 2f, tw + s * 2f, th + s * 2f), "tail",
                new[] { new Vector2(0.04f, 0f), new Vector2(0.96f, 0f), new Vector2(0.2f, 0.96f) }, White, 0.12f);
            GuiDraw.Box(new Rect(tx + s * 0.5f, rect.yMax - s * 2.2f, tw - s, s * 2.1f), White); // hide the seam
            Label(rect, text, style, Ink);
            return rect;
        }

        /// <summary>Round life token. Lost lives stay in place, faded.</summary>
        public static void Life(Vector2 center, float diameterPx, bool full)
        {
            Color old = GUI.color;
            if (!full)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.55f);
            }
            Circle(center, diameterPx, full ? Fail : PaperShade, 5f, 0f);
            if (full)
            {
                Fill(new Rect(center.x - diameterPx * 0.25f, center.y - diameterPx * 0.3f, diameterPx * 0.26f, diameterPx * 0.2f), new Color(1f, 1f, 1f, 0.75f));
            }
            GUI.color = old;
        }

        /// <summary>Rounded progress bar with an ink outline. fraction 0..1.</summary>
        public static void Bar(Rect rect, float fraction, Color fillColor, Color backColor, float stroke1080 = 5f)
        {
            Panel(rect, backColor, -1f, stroke1080, 0f);
            float inset = Stroke(stroke1080);
            var inner = new Rect(rect.x + inset, rect.y + inset, (rect.width - inset * 2f) * Mathf.Clamp01(fraction), rect.height - inset * 2f);
            if (inner.width > inner.height * 0.5f)
            {
                Fill(inner, fillColor);
                Fill(new Rect(inner.x + U(10f), inner.y + inner.height * 0.2f, Mathf.Max(0f, inner.width - U(20f)), inner.height * 0.18f), new Color(1f, 1f, 1f, 0.45f));
            }
        }

        /// <summary>Round badge with a star: coloured when earned, pale when locked.</summary>
        public static void Badge(Vector2 center, float diameterPx, Color color, bool earned)
        {
            Color old = GUI.color;
            if (!earned)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.7f);
            }
            Circle(center, diameterPx, earned ? color : PaperShade, 6f, 0f);
            float star = diameterPx * 0.56f;
            Color starColor = earned ? White : new Color(Paper.r, Paper.g, Paper.b, 0.6f);
            Star(new Rect(center.x - star * 0.5f, center.y - star * 0.52f, star, star), starColor);
            GUI.color = old;
        }

        /// <summary>Key cap with an arrow (direction 0 right, 1 up, 2 left, 3 down) and an optional "×3" count.</summary>
        public static Rect KeyCap(Rect rect, int direction, string count, bool faded)
        {
            Color old = GUI.color;
            if (faded)
            {
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
            }
            Panel(rect, White, 16f, 5f, 5f);
            float a = rect.height * 0.62f;
            float ax = string.IsNullOrEmpty(count) ? rect.center.x - a * 0.5f : rect.x + U(10f);
            Arrow(new Rect(ax, rect.center.y - a * 0.5f, a, a), direction, Ink);
            if (!string.IsNullOrEmpty(count))
            {
                Label(new Rect(ax + a, rect.y, rect.xMax - (ax + a) - U(6f), rect.height), count, Text(Font.Display, 34), Ink);
            }
            GUI.color = old;
            return rect;
        }

        /// <summary>Darkens the whole screen behind a card.</summary>
        public static void Dim(float alpha)
        {
            GuiDraw.Box(new Rect(0, 0, Screen.width, Screen.height), new Color(Ink.r, Ink.g, Ink.b, alpha));
        }

        /// <summary>Rotate everything drawn until EndRotate() around a pivot (for tilted stickers).</summary>
        public static Matrix4x4 BeginRotate(float degrees, Vector2 pivot)
        {
            Matrix4x4 saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(degrees, pivot);
            return saved;
        }

        public static void EndRotate(Matrix4x4 saved)
        {
            GUI.matrix = saved;
        }
    }
}
