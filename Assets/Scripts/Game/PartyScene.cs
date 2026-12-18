using System.Collections.Generic;
using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Game
{
    /// <summary>
    /// The house party behind the title screen and the intro: a night-time living room with a disco ball,
    /// sweeping spotlights, light spots on the wall, glowing floor, string lights, thumping speakers, confetti,
    /// and six of the hand-drawn monsters jumping to the beat in front of the couch.
    /// Props are simple shapes in the UI's sticker style (ink outlines, flat colours); the monsters are the drawings.
    /// Intro only (CollapseAt >= 0): one friend collapses on the couch, the music stops, the party lights fade,
    /// the room lights come up and everyone else switches to their worried animation.
    /// </summary>
    public class PartyScene : MonoBehaviour
    {
        // ---------- Tuning ----------
        private const float Bpm = 118f;
        private const float FloorTop = -2.75f;
        private const float CollapseSeconds = 0.9f;
        private const float LightsUpSeconds = 0.8f;

        private static readonly Color Ink = new Color(0.11f, 0.094f, 0.133f);
        private static readonly Color NightWall = new Color(0.20f, 0.14f, 0.32f);
        private static readonly Color LitWall = new Color(0.86f, 0.78f, 0.74f);
        private static readonly Color Floorboards = new Color(0.55f, 0.36f, 0.24f);
        private static readonly Color[] Party =
        {
            new Color(1.00f, 0.40f, 0.62f), // pink
            new Color(0.42f, 0.84f, 0.95f), // blue
            new Color(1.00f, 0.82f, 0.25f), // yellow
            new Color(0.61f, 0.96f, 0.42f), // green
            new Color(0.70f, 0.50f, 1.00f)  // purple
        };

        // Dancers: four in front (on the dance floor), two at the back beside the couch.
        private struct DancerSpot
        {
            public float X, FeetY, Height, Jump; public int Order; public bool Back;
        }

        private static readonly DancerSpot[] Spots =
        {
            new DancerSpot { X = -5.9f, FeetY = -4.05f, Height = 2.3f, Jump = 0.40f, Order = 20 },
            new DancerSpot { X = -2.6f, FeetY = -4.15f, Height = 2.3f, Jump = 0.30f, Order = 25 }, // the friend who collapses
            new DancerSpot { X = 1.7f, FeetY = -4.10f, Height = 2.3f, Jump = 0.45f, Order = 30 },
            new DancerSpot { X = 5.2f, FeetY = -4.00f, Height = 2.3f, Jump = 0.35f, Order = 35 },
            new DancerSpot { X = -6.3f, FeetY = FloorTop - 0.05f, Height = 1.85f, Jump = 0.25f, Order = 10, Back = true },
            new DancerSpot { X = 4.4f, FeetY = FloorTop - 0.05f, Height = 1.85f, Jump = 0.25f, Order = 11, Back = true }
        };

        private const int Victim = 1;
        private const float CouchX = -0.6f;
        private const float CouchWidth = 6.0f;
        private static readonly Vector2 CouchSeatFeet = new Vector2(CouchX, -1.65f);

        /// <summary>Seconds after the scene starts that the friend collapses. Negative = never (title screen).</summary>
        public float CollapseAt = -1f;

        public float Elapsed { get; private set; }

        /// <summary>True once the collapse animation has finished.</summary>
        public bool Collapsed => CollapseAt >= 0f && Elapsed >= CollapseAt + CollapseSeconds;

        public bool Collapsing => CollapseAt >= 0f && Elapsed >= CollapseAt;

        // ---------- Scene pieces ----------
        private SpriteRenderer wall;
        private readonly List<SpriteRenderer> beams = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> wallSpots = new List<SpriteRenderer>();
        private readonly List<Vector2> wallSpotHome = new List<Vector2>();
        private readonly List<SpriteRenderer> floorPools = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> bulbs = new List<SpriteRenderer>();
        private readonly List<Transform> speakerCones = new List<Transform>();
        private readonly List<Vector3> speakerConeScale = new List<Vector3>();
        private readonly List<SpriteRenderer> sparkles = new List<SpriteRenderer>();
        private readonly List<Transform> confetti = new List<Transform>();
        private readonly List<float> confettiSpeed = new List<float>();
        private readonly List<SpriteRenderer> confettiRenderers = new List<SpriteRenderer>();
        private Transform discoTiles;

        private Transform[] dancers;
        private MonsterView[] views;
        private SpriteRenderer[] shadows;
        private bool reacted;

        public static PartyScene Create(float collapseAt)
        {
            var go = new GameObject("Party Scene");
            var scene = go.AddComponent<PartyScene>();
            scene.CollapseAt = collapseAt;
            scene.Build();
            return scene;
        }

        private SpriteRenderer Shape(string name, Sprite sprite, Color color, Vector2 pos, Vector2 scale, int order, Transform parent = null)
        {
            return PlaceholderArt.Shape(name, parent != null ? parent : transform, sprite, color, pos, scale, order);
        }

        // A flat box with an ink outline (sticker style).
        private void OutlinedBox(string name, Color fill, Vector2 pos, Vector2 size, int order, float outline = 0.08f)
        {
            Shape(name + " Outline", PlaceholderArt.Square, Ink, pos, size + Vector2.one * outline * 2f, order);
            Shape(name, PlaceholderArt.Square, fill, pos, size, order + 1);
        }

        private void Build()
        {
            BuildRoom();
            BuildLights();
            BuildSpeakers();
            BuildCouch();
            BuildDancers();
            BuildConfetti();
        }

        // ---------- Room ----------
        private void BuildRoom()
        {
            wall = Shape("Wall", PlaceholderArt.Square, NightWall, new Vector2(0f, 1.5f), new Vector2(20f, 12f), 0);

            // Wallpaper stripes
            for (int i = 0; i < 12; i++)
            {
                Shape("Wall stripe", PlaceholderArt.Square, new Color(1f, 1f, 1f, 0.035f), new Vector2(-9f + i * 1.6f, 1.5f), new Vector2(0.55f, 12f), 1);
            }

            // Dance floor with planks and a skirting board
            Shape("Floor", PlaceholderArt.Square, Floorboards, new Vector2(0f, FloorTop - 2.5f), new Vector2(20f, 5f), 4);
            for (int i = 0; i < 5; i++)
            {
                float y = FloorTop - 0.45f - i * 0.5f;
                Shape("Plank line", PlaceholderArt.Square, new Color(0.42f, 0.26f, 0.17f), new Vector2(0f, y), new Vector2(20f, 0.04f), 5);
            }
            Shape("Skirting", PlaceholderArt.Square, Ink, new Vector2(0f, FloorTop + 0.05f), new Vector2(20f, 0.14f), 5);
        }

        // ---------- Lights ----------
        private void BuildLights()
        {
            // Light spots drifting over the wall (disco ball reflections)
            for (int i = 0; i < 18; i++)
            {
                var home = new Vector2(-8.5f + (i * 7.3f % 17f), -1.6f + (i * 3.1f % 6.2f));
                var s = Shape("Wall light", PlaceholderArt.Glow, Party[i % Party.Length], home, Vector2.one * (0.5f + (i % 3) * 0.25f), 2);
                wallSpots.Add(s); wallSpotHome.Add(home);
            }

            // String lights across the top: a sagging wire with coloured bulbs
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= 24; i++)
            {
                float x = -9.5f + i * 19f / 24f;
                var p = new Vector2(x, 4.2f - 0.7f * (1f - (x / 9.5f) * (x / 9.5f)));
                if (i > 0)
                {
                    Vector2 mid = (prev + p) * 0.5f, d = p - prev;
                    var wire = Shape("Light wire", PlaceholderArt.Square, Ink, mid, new Vector2(d.magnitude + 0.02f, 0.05f), 3);
                    wire.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    var glowBulb = Shape("Bulb glow", PlaceholderArt.Glow, Party[i % Party.Length], mid + new Vector2(0f, -0.2f), Vector2.one * 0.7f, 3);
                    Shape("Bulb outline", PlaceholderArt.Circle, Ink, mid + new Vector2(0f, -0.2f), Vector2.one * 0.24f, 3);
                    var bulb = Shape("Bulb", PlaceholderArt.Circle, Party[i % Party.Length], mid + new Vector2(0f, -0.2f), Vector2.one * 0.17f, 3);
                    bulbs.Add(bulb); bulbs.Add(glowBulb);
                }
                prev = p;
            }

            // Disco ball hanging from the ceiling, with a tiled face and sparkles
            Shape("Disco string", PlaceholderArt.Square, Ink, new Vector2(0f, 5.0f), new Vector2(0.05f, 0.9f), 41);
            Shape("Disco ball outline", PlaceholderArt.Circle, Ink, new Vector2(0f, 4.4f), Vector2.one * 1.06f, 41);
            Shape("Disco ball", PlaceholderArt.Circle, new Color(0.80f, 0.82f, 0.90f), new Vector2(0f, 4.4f), Vector2.one * 0.92f, 42);
            discoTiles = new GameObject("Disco tiles").transform;
            discoTiles.SetParent(transform, false);
            discoTiles.localPosition = new Vector2(0f, 4.4f);
            for (int gx = -3; gx <= 3; gx++)
            {
                for (int gy = -3; gy <= 3; gy++)
                {
                    var p = new Vector2(gx * 0.13f, gy * 0.13f);
                    if (p.magnitude > 0.4f) continue;
                    var tile = Shape("Tile", PlaceholderArt.Square, (gx + gy) % 2 == 0 ? Color.white : new Color(0.62f, 0.66f, 0.78f), p, Vector2.one * 0.1f, 43, discoTiles);
                    sparkles.Add(tile);
                }
            }

            // Spotlight beams from the ceiling and the disco ball
            var beamDefs = new[] { (new Vector2(-7.5f, 5.3f), Party[0]), (new Vector2(0f, 4.0f), Party[1]), (new Vector2(7.5f, 5.3f), Party[2]), (new Vector2(-3.5f, 5.3f), Party[4]), (new Vector2(3.5f, 5.3f), Party[3]) };
            foreach (var (pos, color) in beamDefs)
            {
                var b = Shape("Spotlight", PlaceholderArt.Beam, new Color(color.r, color.g, color.b, 0.16f), pos, new Vector2(4.5f, 10f), 40);
                beams.Add(b);
            }

            // Glowing pools of light on the dance floor
            for (int i = 0; i < 4; i++)
            {
                var pool = Shape("Floor light", PlaceholderArt.Glow, Party[i], new Vector2(-6f + i * 4f, -3.9f), new Vector2(5f, 1.3f), 6);
                floorPools.Add(pool);
            }
        }

        // ---------- Speakers ----------
        private void BuildSpeakers()
        {
            foreach (float x in new[] { -8.1f, 8.1f })
            {
                OutlinedBox("Speaker", new Color(0.24f, 0.2f, 0.3f), new Vector2(x, -3.2f), new Vector2(1.4f, 2.4f), 12);
                foreach (var (y, size) in new[] { (-3.65f, 1.0f), (-2.6f, 0.55f) })
                {
                    var cone = new GameObject("Speaker cone").transform;
                    cone.SetParent(transform, false);
                    cone.localPosition = new Vector2(x, y);
                    Shape("Cone rim", PlaceholderArt.Circle, Ink, Vector2.zero, Vector2.one * size, 14, cone);
                    Shape("Cone", PlaceholderArt.Circle, new Color(0.55f, 0.52f, 0.6f), Vector2.zero, Vector2.one * size * 0.8f, 15, cone);
                    Shape("Cone centre", PlaceholderArt.Circle, Ink, Vector2.zero, Vector2.one * size * 0.28f, 16, cone);
                    speakerCones.Add(cone); speakerConeScale.Add(cone.localScale);
                }
            }
        }

        // ---------- Couch ----------
        private void BuildCouch()
        {
            if (ArtSprites.Place("Couch", transform, "couch", new Vector2(0.5f, 0f), new Vector2(CouchX, FloorTop - 0.05f),
                    CouchWidth / Mathf.Max(0.1f, ArtSprites.Aspect("couch")), 7) == null)
            {
                OutlinedBox("Couch", new Color(0.45f, 0.35f, 0.75f), new Vector2(CouchX, FloorTop + 1.2f), new Vector2(CouchWidth, 2.4f), 7);
            }
        }

        // ---------- Dancers ----------
        private void BuildDancers()
        {
            Monster[] picks = MonsterArt.HasArt ? MonsterArt.PickDifferent(Spots.Length) : null;
            dancers = new Transform[Spots.Length];
            views = new MonsterView[Spots.Length];
            shadows = new SpriteRenderer[Spots.Length];

            for (int i = 0; i < Spots.Length; i++)
            {
                var s = Spots[i];
                shadows[i] = Shape("Shadow", PlaceholderArt.Circle, new Color(0f, 0f, 0f, 0.28f), new Vector2(s.X, s.FeetY), new Vector2(s.Height * 0.65f, 0.28f), s.Order - 1);

                if (picks != null && i < picks.Length)
                {
                    views[i] = MonsterView.Create("Dancer " + (i + 1), transform, picks[i], MonsterAnim.Party, new Vector2(s.X, s.FeetY), s.Height, s.Order);
                }

                if (views[i] != null)
                {
                    dancers[i] = views[i].transform;
                    views[i].SetSpeed(Bpm / 120f);
                }
                else
                {
                    // Fallback if the drawings are missing: a coloured blob.
                    var blob = Shape("Dancer " + (i + 1), PlaceholderArt.Circle, Party[i % Party.Length], new Vector2(s.X, s.FeetY + s.Height * 0.5f), new Vector2(s.Height * 0.75f, s.Height), s.Order);
                    dancers[i] = blob.transform;
                }
            }
        }

        // ---------- Confetti ----------
        private void BuildConfetti()
        {
            for (int i = 0; i < 40; i++)
            {
                var c = Shape("Confetti", PlaceholderArt.Square, Party[i % Party.Length], new Vector2(-9f + (i * 4.7f % 18f), -5f + (i * 2.3f % 10f)), new Vector2(0.18f, 0.1f), 45);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, i * 37f);
                confetti.Add(c.transform); confettiRenderers.Add(c);
                confettiSpeed.Add(0.7f + (i % 5) * 0.2f);
            }
        }

        // ---------- Animation ----------
        private void Update()
        {
            Elapsed += Time.deltaTime;
            float t = Elapsed;
            float beatLength = 60f / Bpm;
            float beatPhase = t / beatLength % 1f;
            float pulse = 1f - beatPhase;                        // 1 on the beat, fading to 0
            pulse *= pulse;

            // 0 while partying, 1 once the room lights are up after the collapse.
            float lightsUp = CollapseAt >= 0f ? Mathf.Clamp01((t - CollapseAt) / LightsUpSeconds) : 0f;
            float party = 1f - lightsUp;

            wall.color = Color.Lerp(NightWall, LitWall, lightsUp);

            for (int i = 0; i < beams.Count; i++)
            {
                float swing = Mathf.Sin(t * (0.6f + i * 0.13f) + i * 1.7f) * 32f;
                beams[i].transform.localRotation = Quaternion.Euler(0f, 0f, swing);
                Color c = beams[i].color; c.a = (0.10f + 0.08f * pulse) * party; beams[i].color = c;
            }

            for (int i = 0; i < wallSpots.Count; i++)
            {
                var home = wallSpotHome[i];
                wallSpots[i].transform.localPosition = home + new Vector2(Mathf.Sin(t * 0.5f + i) * 1.4f, Mathf.Cos(t * 0.37f + i * 1.3f) * 0.7f);
                Color c = Party[(i + Mathf.FloorToInt(t / beatLength)) % Party.Length];
                c.a = (0.30f + 0.25f * pulse) * party;
                wallSpots[i].color = c;
            }

            for (int i = 0; i < floorPools.Count; i++)
            {
                Color c = Party[(i + Mathf.FloorToInt(t / (beatLength * 2f))) % Party.Length];
                c.a = (0.18f + 0.22f * pulse) * party;
                floorPools[i].color = c;
            }

            for (int i = 0; i < bulbs.Count; i++)
            {
                Color c = bulbs[i].color;
                float twinkle = 0.65f + 0.35f * Mathf.Sin(t * 4f + i * 1.9f);
                c.a = i % 2 == 0 ? 1f : 0.35f * Mathf.Lerp(1f, twinkle, party);
                bulbs[i].color = c;
            }

            discoTiles.localRotation = Quaternion.Euler(0f, 0f, t * 40f * party);
            for (int i = 0; i < sparkles.Count; i++)
            {
                float on = Mathf.Sin(t * 6f + i * 2.3f) > 0.85f ? 1f : 0f;
                sparkles[i].color = Color.Lerp(i % 2 == 0 ? Color.white : new Color(0.62f, 0.66f, 0.78f), Party[i % Party.Length], on * party);
            }

            for (int i = 0; i < speakerCones.Count; i++)
            {
                speakerCones[i].localScale = speakerConeScale[i] * (1f + 0.1f * pulse * party);
            }

            for (int i = 0; i < confetti.Count; i++)
            {
                Transform c = confetti[i];
                Vector3 p = c.localPosition;
                p.y -= confettiSpeed[i] * Time.deltaTime;
                p.x += Mathf.Sin(t * 1.5f + i) * 0.3f * Time.deltaTime;
                if (p.y < -5.2f && party > 0.5f) p.y = 5.2f;
                c.localPosition = p;
                c.localRotation = Quaternion.Euler(0f, 0f, i * 37f + t * (60f + i * 7f));
                Color col = confettiRenderers[i].color; col.a = party; confettiRenderers[i].color = col;
            }

            UpdateDancers(t, beatLength);
        }

        private void UpdateDancers(float t, float beatLength)
        {
            for (int i = 0; i < dancers.Length; i++)
            {
                if (dancers[i] == null) continue;
                var s = Spots[i];
                bool victim = i == Victim && CollapseAt >= 0f;

                if (victim && Collapsing)
                {
                    continue; // handled below
                }

                float hop = 0f, sway = 0f;
                if (!Collapsing)
                {
                    // Hop on every beat; alternate dancers are half a beat apart so the crowd bounces.
                    float phase = (t / beatLength + (i % 2) * 0.5f) % 1f;
                    hop = Mathf.Sin(phase * Mathf.PI);
                    // Every fourth beat, one of them does a big jump.
                    if (Mathf.FloorToInt(t / beatLength) % 4 == i % 4) hop *= 1.8f;
                    sway = Mathf.Sin(t * 2.2f + i) * 5f;
                }

                float lift = hop * s.Jump;
                float baseY = s.FeetY;
                dancers[i].localPosition = views[i] != null ? new Vector2(s.X, baseY + lift) : new Vector2(s.X, baseY + s.Height * 0.5f + lift);
                dancers[i].localRotation = Quaternion.Euler(0f, 0f, sway);

                // Shadow shrinks and fades as they leave the floor.
                float k = 1f - Mathf.Clamp01(lift / 0.8f) * 0.5f;
                shadows[i].transform.localScale = new Vector3(s.Height * 0.65f * k, 0.28f * k, 1f);
                shadows[i].color = new Color(0f, 0f, 0f, 0.28f * k);
            }

            if (!Collapsing)
            {
                return;
            }

            if (!reacted)
            {
                reacted = true;
                if (views[Victim] != null) views[Victim].Play(MonsterAnim.Trouble);
                for (int i = 0; i < views.Length; i++)
                {
                    if (i != Victim && views[i] != null)
                    {
                        views[i].SetSpeed(1f);
                        views[i].Play(MonsterAnim.Panic, true);
                    }
                }
            }

            // The friend slumps onto the couch (trouble animation). Not graphic.
            float kk = Mathf.Clamp01((t - CollapseAt) / CollapseSeconds);
            float eased = kk * kk * (3f - 2f * kk);
            var v = Spots[Victim];
            Vector2 from = new Vector2(v.X, v.FeetY);
            Transform d = dancers[Victim];
            d.localPosition = Vector2.Lerp(from, CouchSeatFeet, eased);
            d.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 14f, eased));
            if (views[Victim] != null) views[Victim].Renderer.sortingOrder = 8; // sitting on the couch, behind the front row
            shadows[Victim].color = new Color(0f, 0f, 0f, 0.28f * (1f - eased));
        }
    }
}
