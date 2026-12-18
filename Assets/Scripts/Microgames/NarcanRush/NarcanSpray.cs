using System;
using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.NarcanRush
{
    /// <summary>
    /// The draggable Narcan nasal spray. Click and hold to pick it up, release to drop.
    /// Where it lands is decided by the nozzle tip, not the middle of the spray.
    /// Uses the drawn spray when it is in Assets/Art/props, placeholder shapes otherwise.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class NarcanSpray : MonoBehaviour
    {
        private static readonly Color BodyColor = new Color(0.95f, 0.95f, 0.97f);
        private static readonly Color PlungerColor = new Color(0.95f, 0.45f, 0.15f);
        private static readonly Color NozzleColor = new Color(0.85f, 0.85f, 0.9f);

        /// <summary>Nozzle tip, relative to the spray's centre.</summary>
        private static readonly Vector2 TipOffset = new Vector2(0f, 1.15f);

        /// <summary>Raised on release with the world position of the nozzle tip.</summary>
        public event Action<Vector2> Dropped;

        public bool Draggable { get; set; }

        /// <summary>True once the player has picked the spray up at least once.</summary>
        public bool WasPickedUp { get; private set; }

        public bool IsFalling => falling;

        /// <summary>World position of the nozzle tip (follows the spray's size and rotation).</summary>
        public Vector2 TipPosition => transform.TransformPoint(TipOffset);

        private const float Gravity = 28f;
        private const float SpinSpeed = 420f;      // degrees per second while tipping over
        private const float HalfThicknessOnSide = 0.4f;
        private const float Bounce = 0.3f;
        private const float StopSpeed = 2.5f;

        // Drawn spray: props/naloxone_spray_idle / _pressed / _spraying.png (140 x 250 px).
        // The nozzle tip is at pixel (69, 87) from the top-left in all three; the drawn spray (nozzle to the
        // bottom of the plunger) is 149 px tall, sized to match the old placeholder spray (1.95 units before scaling).
        private const string IdleKey = "naloxone_spray_idle";
        private const string PressedKey = "naloxone_spray_pressed";
        private const string SprayingKey = "naloxone_spray_spraying";
        private static readonly Vector2 ArtTip = new Vector2(69f / 140f, (250f - 87f) / 250f);
        private const float ArtHeight = 250f * 1.95f / 149f;
        private const float PressSeconds = 0.15f;
        private SpriteRenderer art;
        private float sprayAt = -1f;

        private Vector3 grabOffset;
        private bool dragging;
        private bool falling;
        private float fallSpeed;
        private float floorY;
        private float landAngle;
        private float angle;

        /// <summary>Let go of the spray: it drops to the floor, tips onto its side and bounces once.</summary>
        public void Fall(float floorTop)
        {
            Draggable = false;
            dragging = false;
            falling = true;
            fallSpeed = 0f;
            floorY = floorTop + HalfThicknessOnSide * transform.localScale.y;
            landAngle = UnityEngine.Random.value < 0.5f ? 90f : -90f;
            angle = 0f;
        }

        private void Update()
        {
            if (sprayAt > 0f && Time.time >= sprayAt)
            {
                sprayAt = -1f;
                ArtSprites.Swap(art, SprayingKey, ArtTip);
            }

            if (!falling)
            {
                return;
            }

            float dt = Time.deltaTime;
            fallSpeed -= Gravity * dt;

            Vector3 position = transform.position;
            position.y += fallSpeed * dt;

            angle = Mathf.MoveTowards(angle, landAngle, SpinSpeed * dt);

            if (position.y <= floorY)
            {
                position.y = floorY;
                angle = landAngle; // lying on its side

                if (-fallSpeed > StopSpeed)
                {
                    Sound.Play(Sfx.SprayClatter, Mathf.Clamp01(-fallSpeed / 12f));
                    fallSpeed = -fallSpeed * Bounce;
                }
                else
                {
                    fallSpeed = 0f;
                    falling = false;
                }
            }

            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <param name="size">1 = original size; smaller next to the regular-size drawings.</param>
        public void Build(float size = 1f)
        {
            transform.localScale = new Vector3(size, size, 1f);

            var box = GetComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 2.4f);
            box.offset = new Vector2(0f, 0.2f);

            // Drawn spray (props/naloxone_spray_idle.png). The drawing's nozzle tip is pinned to TipOffset,
            // so the aiming point stays on the drawn tip in every state.
            art = ArtSprites.Place("Spray Drawing", transform, IdleKey, ArtTip, TipOffset, ArtHeight, 50);
            if (art != null)
            {
                box.size = new Vector2(1.3f, 2.2f); // the drawing is wider (side wings)
                return;
            }

            PlaceholderArt.Shape("Plunger", transform, PlaceholderArt.Square, PlungerColor,
                new Vector2(0f, -0.55f), new Vector2(0.8f, 0.5f), 50);
            PlaceholderArt.Shape("Body", transform, PlaceholderArt.Square, BodyColor,
                new Vector2(0f, 0.1f), new Vector2(0.6f, 1.1f), 51);
            PlaceholderArt.Shape("Nozzle", transform, PlaceholderArt.Square, NozzleColor,
                new Vector2(0f, 0.85f), new Vector2(0.22f, 0.6f), 52);
            PlaceholderArt.Shape("Tip", transform, PlaceholderArt.Circle, PlungerColor,
                TipOffset, new Vector2(0.18f, 0.18f), 53);
        }

        /// <summary>Press the plunger: shows the pressed drawing, then the spraying one with the mist.</summary>
        public void Spray()
        {
            if (art == null)
            {
                return;
            }

            ArtSprites.Swap(art, PressedKey, ArtTip);
            sprayAt = Time.time + PressSeconds;
            Sound.Play(Sfx.SprayHiss, 1f, 1f, PressSeconds);
        }

        private void OnMouseDown()
        {
            if (!Draggable)
            {
                return;
            }

            dragging = true;
            WasPickedUp = true;
            Sound.Play(Sfx.PickUp, 0.8f);
            grabOffset = transform.position - MouseWorld();
        }

        private void OnMouseDrag()
        {
            if (!dragging)
            {
                return;
            }

            if (!Draggable)
            {
                dragging = false;
                return;
            }

            transform.position = MouseWorld() + grabOffset;
        }

        private void OnMouseUp()
        {
            if (!dragging)
            {
                return;
            }

            dragging = false;
            if (Draggable)
            {
                Dropped?.Invoke(TipPosition);
            }
        }

        private static Vector3 MouseWorld()
        {
            var cam = Camera.main;
            Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            return world;
        }
    }
}
