using System.Collections.Generic;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// Single (non-animated) drawings from Assets/Art: props, close-ups, lying poses.
    /// Every sprite made here is 1 world unit tall, so a renderer's scale is its height in world units.
    /// Returns null when a drawing is missing, so callers can fall back to placeholder shapes.
    /// </summary>
    public static class ArtSprites
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static bool Has(string key)
        {
            return MonsterArt.Texture(key) != null;
        }

        /// <summary>Width divided by height of a drawing (1 if missing).</summary>
        public static float Aspect(string key)
        {
            Texture2D t = MonsterArt.Texture(key);
            return t != null ? (float)t.width / t.height : 1f;
        }

        /// <summary>A drawing as a sprite 1 unit tall. Pivot is in 0..1 of the image (0,0 = bottom left).</summary>
        public static Sprite Get(string key, Vector2 pivot)
        {
            string cacheKey = $"{key}@{pivot.x:0.###},{pivot.y:0.###}";
            if (Cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            Texture2D t = MonsterArt.Texture(key);
            Sprite sprite = null;
            if (t != null)
            {
                sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.height, 0, SpriteMeshType.FullRect);
                sprite.name = key;
            }

            Cache[cacheKey] = sprite;
            return sprite;
        }

        /// <summary>A child object showing a drawing at a given height (world units). Null if the drawing is missing.</summary>
        public static SpriteRenderer Place(string name, Transform parent, string key, Vector2 pivot,
            Vector2 position, float height, int sortingOrder)
        {
            Sprite sprite = Get(key, pivot);
            if (sprite == null)
            {
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(height, height, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        /// <summary>Swap the drawing on an existing renderer (same pivot). Does nothing if the drawing is missing.</summary>
        public static void Swap(SpriteRenderer renderer, string key, Vector2 pivot)
        {
            Sprite sprite = Get(key, pivot);
            if (renderer != null && sprite != null)
            {
                renderer.sprite = sprite;
            }
        }
    }
}
