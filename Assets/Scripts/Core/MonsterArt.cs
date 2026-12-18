using System.Collections.Generic;
using UnityEngine;

namespace MonsterRescue.Core
{
    public enum Monster
    {
        Blue,
        Ghost,
        Green,
        Orange,
        Pink,
        Purple,
        Red
    }

    /// <summary>The animations drawn for every monster (sheet name suffix in brackets).</summary>
    public enum MonsterAnim
    {
        Idle,      // _idle: awake, standing
        Party,     // _party: dancing
        Asleep,    // _asleep: just asleep (with Zzz)
        Trouble,   // _trouble: overdosing: droopy eyes, slumped
        Panic,     // _panic: worried
        SavedHop   // _saved_hop: happy hop with sparkles
    }

    /// <summary>
    /// Loads the hand-drawn monster sprite sheets from Assets/Art and cuts them into animation frames.
    /// Every sheet is a 6-column grid. Frame counts and where the feet sit in each cell were measured from the PNGs.
    /// Sprites are made so the monster's standing body is 1 world unit tall, with the pivot at the feet,
    /// so scale = height in world units and position = where the feet touch the ground.
    /// If the art index is missing (e.g. Unity has not imported it yet), HasArt is false and callers
    /// fall back to the placeholder shapes.
    /// </summary>
    public static class MonsterArt
    {
        public const float FramesPerSecond = 12.5f; // 80 ms per frame, same as the GIF previews
        private const int Columns = 6;

        private struct AnimInfo
        {
            public string Suffix;
            public int Rows;
            public int Frames;
            public bool Loop;
        }

        private static readonly AnimInfo[] Anims =
        {
            new AnimInfo { Suffix = "idle", Rows = 2, Frames = 12, Loop = true },
            new AnimInfo { Suffix = "party", Rows = 3, Frames = 16, Loop = true },
            new AnimInfo { Suffix = "asleep", Rows = 4, Frames = 24, Loop = true },
            new AnimInfo { Suffix = "trouble", Rows = 4, Frames = 24, Loop = true },
            new AnimInfo { Suffix = "panic", Rows = 2, Frames = 8, Loop = true },
            new AnimInfo { Suffix = "saved_hop", Rows = 3, Frames = 14, Loop = true }
        };

        /// <summary>Measured per monster, in the original PNG's pixels (y measured from the top of a cell).</summary>
        private struct MonsterInfo
        {
            public string Name;
            public int CellWidth;
            public int CellHeight;
            public int IdleTop;      // top of the standing body (idle)
            public int IdleLeft;
            public int IdleRight;
            public int[] FeetY;      // bottom of the drawing, per MonsterAnim
            public Color Color;      // main body colour, for placeholder arms and hands
        }

        private static readonly MonsterInfo[] Monsters =
        {
            new MonsterInfo { Name = "blue", CellWidth = 422, CellHeight = 462, IdleTop = 164, IdleLeft = 90, IdleRight = 330,
                FeetY = new[] { 440, 440, 444, 454, 444, 440 }, Color = new Color(0.42f, 0.84f, 0.88f) },
            new MonsterInfo { Name = "ghost", CellWidth = 416, CellHeight = 454, IdleTop = 162, IdleLeft = 102, IdleRight = 314,
                FeetY = new[] { 432, 432, 436, 448, 436, 432 }, Color = new Color(0.96f, 0.96f, 0.96f) },
            new MonsterInfo { Name = "green", CellWidth = 396, CellHeight = 434, IdleTop = 156, IdleLeft = 80, IdleRight = 314,
                FeetY = new[] { 412, 412, 412, 432, 416, 412 }, Color = new Color(0.61f, 0.96f, 0.42f) },
            new MonsterInfo { Name = "orange", CellWidth = 416, CellHeight = 454, IdleTop = 162, IdleLeft = 94, IdleRight = 322,
                FeetY = new[] { 432, 432, 436, 444, 436, 432 }, Color = new Color(1.00f, 0.35f, 0.06f) },
            new MonsterInfo { Name = "pink", CellWidth = 438, CellHeight = 478, IdleTop = 170, IdleLeft = 112, IdleRight = 324,
                FeetY = new[] { 456, 456, 460, 468, 458, 456 }, Color = new Color(0.94f, 0.34f, 0.54f) },
            new MonsterInfo { Name = "purple", CellWidth = 418, CellHeight = 434, IdleTop = 156, IdleLeft = 76, IdleRight = 342,
                FeetY = new[] { 414, 414, 416, 430, 418, 414 }, Color = new Color(0.56f, 0.38f, 0.82f) },
            new MonsterInfo { Name = "red", CellWidth = 424, CellHeight = 464, IdleTop = 164, IdleLeft = 90, IdleRight = 332,
                FeetY = new[] { 442, 442, 448, 458, 446, 442 }, Color = new Color(0.81f, 0.21f, 0.17f) }
        };

        public static readonly Monster[] All =
        {
            Monster.Blue, Monster.Ghost, Monster.Green, Monster.Orange, Monster.Pink, Monster.Purple, Monster.Red
        };

        private static MonsterArtIndex index;
        private static bool indexLoaded;
        private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();

        /// <summary>True when the art index exists and lists this monster's sheets.</summary>
        public static bool HasArt
        {
            get
            {
                LoadIndex();
                return index != null && index.Entries.Count > 0;
            }
        }

        /// <summary>File-name prefix of a monster's art, e.g. "blue".</summary>
        public static string Name(Monster monster)
        {
            return Monsters[(int)monster].Name;
        }

        /// <summary>Any texture listed in the art index, by file name without extension (e.g. "couch"). Null if missing.</summary>
        public static Texture2D Texture(string key)
        {
            LoadIndex();
            return index != null ? index.Find(key) : null;
        }

        public static Color BodyColor(Monster monster)
        {
            return Monsters[(int)monster].Color;
        }

        public static bool Loops(MonsterAnim anim)
        {
            return Anims[(int)anim].Loop;
        }

        /// <summary>Width of the standing body, in world units, for a monster drawn 1 unit tall.</summary>
        public static float BodyWidth(Monster monster)
        {
            var m = Monsters[(int)monster];
            return (float)(m.IdleRight - m.IdleLeft) / (m.FeetY[0] - m.IdleTop);
        }

        /// <summary>Random monsters, all different.</summary>
        public static Monster[] PickDifferent(int count)
        {
            var pool = new List<Monster>(All);
            var result = new Monster[Mathf.Min(count, pool.Count)];
            for (int i = 0; i < result.Length; i++)
            {
                int pick = Random.Range(0, pool.Count);
                result[i] = pool[pick];
                pool.RemoveAt(pick);
            }
            return result;
        }

        /// <summary>The frames of one animation, or null if the sheet is missing.</summary>
        public static Sprite[] Frames(Monster monster, MonsterAnim anim)
        {
            var m = Monsters[(int)monster];
            var a = Anims[(int)anim];
            string key = m.Name + "_" + a.Suffix;

            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            LoadIndex();
            Texture2D texture = index != null ? index.Find(key) : null;
            if (texture == null)
            {
                Cache[key] = null;
                return null;
            }

            // The texture may have been scaled down on import (max 2048), so work in fractions of the sheet.
            float cellH = texture.height / (float)a.Rows;
            float scale = cellH / m.CellHeight; // imported pixels per original pixel

            float bodyHeight = (m.FeetY[0] - m.IdleTop) * scale;               // standing height in imported pixels
            float pivotX = (m.IdleLeft + m.IdleRight) * 0.5f / m.CellWidth;     // centre of the body
            float pivotY = 1f - (float)m.FeetY[(int)anim] / m.CellHeight;      // feet, measured from the bottom

            var frames = new Sprite[a.Frames];
            for (int i = 0; i < a.Frames; i++)
            {
                int col = i % Columns;
                int row = i / Columns;
                // Rows count from the top of the image; texture coordinates count from the bottom.
                // Whole pixels, kept inside the texture: a sheet shrunk on import (e.g. 2628 -> 2048 wide) doesn't
                // split evenly, and a fractional edge can land a hair outside the texture, which Sprite.Create rejects.
                int x0 = CellEdge(col, Columns, texture.width);
                int x1 = CellEdge(col + 1, Columns, texture.width);
                int top = CellEdge(row, a.Rows, texture.height);
                int bottom = CellEdge(row + 1, a.Rows, texture.height);
                var rect = new Rect(x0, texture.height - bottom, Mathf.Max(1, x1 - x0), Mathf.Max(1, bottom - top));
                frames[i] = Sprite.Create(texture, rect, new Vector2(pivotX, pivotY), bodyHeight, 0, SpriteMeshType.FullRect);
                frames[i].name = $"{key}_{i}";
            }

            Cache[key] = frames;
            return frames;
        }

        /// <summary>Pixel position of the edge before cell `index` of `count`, rounded and kept inside `size`.</summary>
        private static int CellEdge(int index, int count, int size)
        {
            return Mathf.Clamp(Mathf.RoundToInt((float)index * size / count), 0, size);
        }

        private static void LoadIndex()
        {
            if (indexLoaded)
            {
                return;
            }
            indexLoaded = true;
            index = Resources.Load<MonsterArtIndex>("MonsterArtIndex");
            if (index == null)
            {
                Debug.LogWarning("[Monster Rescue] Art index not found, using placeholder shapes. " +
                                 "In Unity, run Monster Rescue > Rebuild Art Index.");
            }
        }
    }
}
