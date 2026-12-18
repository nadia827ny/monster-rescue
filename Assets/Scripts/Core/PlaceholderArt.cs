using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// Plain shapes made at run time, used until the hand-drawn art is ready.
    /// Every sprite is 1 x 1 world units, so scale sets the size in units.
    /// </summary>
    public static class PlaceholderArt
    {
        private const int Size = 128;

        private static Sprite circle;
        private static Sprite square;

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    circle = MakeSprite("Placeholder Circle", true);
                }
                return circle;
            }
        }

        public static Sprite Square
        {
            get
            {
                if (square == null)
                {
                    square = MakeSprite("Placeholder Square", false);
                }
                return square;
            }
        }

        private static Sprite glow;
        private static Sprite beam;

        /// <summary>Soft round glow: bright in the middle, fading to nothing at the edge (party lights).</summary>
        public static Sprite Glow
        {
            get
            {
                if (glow == null)
                {
                    glow = MakeGradientSprite("Glow", (u, v) =>
                    {
                        float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
                        float a = Mathf.Clamp01(1f - d);
                        return a * a;
                    }, new Vector2(0.5f, 0.5f));
                }
                return glow;
            }
        }

        /// <summary>
        /// Spotlight beam: a cone from a point at the top, widening and fading downward.
        /// Pivot at the top point, so rotating the object swings the beam like a stage light.
        /// </summary>
        public static Sprite Beam
        {
            get
            {
                if (beam == null)
                {
                    beam = MakeGradientSprite("Beam", (u, v) =>
                    {
                        float down = 1f - v;                            // 0 at the top point, 1 at the bottom
                        float half = 0.04f + 0.46f * down;              // cone half-width
                        float edge = Mathf.Clamp01((half - Mathf.Abs(u - 0.5f)) / 0.06f);
                        return edge * Mathf.Lerp(1f, 0.15f, down);
                    }, new Vector2(0.5f, 1f));
                }
                return beam;
            }
        }

        /// <summary>Makes a child object with a coloured shape.</summary>
        public static SpriteRenderer Shape(string name, Transform parent, Sprite sprite, Color color,
            Vector2 localPosition, Vector2 localScale, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
            go.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        // A white sprite whose alpha comes from a function of (u, v) in 0..1 (v = 0 at the bottom).
        private static Sprite MakeGradientSprite(string name, System.Func<float, float, float> alpha, Vector2 pivot)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float a = Mathf.Clamp01(alpha((x + 0.5f) / Size, (y + 0.5f) / Size));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), pivot, Size);
            sprite.name = name;
            return sprite;
        }

        private static Sprite MakeSprite(string name, bool round)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[Size * Size];
            float radius = Size * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    byte alpha = 255;
                    if (round)
                    {
                        float dx = x + 0.5f - radius;
                        float dy = y + 0.5f - radius;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        // One pixel of soft edge so circles are not jagged.
                        alpha = (byte)(Mathf.Clamp01(radius - distance) * 255f);
                    }
                    pixels[y * Size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
            sprite.name = name;
            return sprite;
        }
    }
}
