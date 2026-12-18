using System;
using MonsterRescue.Core;
using UnityEngine;

namespace MonsterRescue.Microgames.SpotTheSigns
{
    /// <summary>
    /// One monster on the couch.
    /// Just asleep: belly rises and falls, normal colour, pink lips, shifts now and then,
    /// and stirs (eyes open, "Hm?") when nudged by hovering the mouse over it.
    /// Overdosing: no breathing motion, greyish, blue lips, never shifts, does not react to a nudge.
    /// No snoring cue: snoring or gurgling sounds can themselves be an overdose sign.
    /// Placeholder shapes only; real art replaces these later.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class SpotMonster : MonoBehaviour
    {
        private static readonly Color HealthyLips = new Color(0.95f, 0.45f, 0.55f);
        private static readonly Color BlueLips = new Color(0.30f, 0.45f, 0.95f);
        private static readonly Color Ink = new Color(0.15f, 0.12f, 0.18f);

        private static readonly Vector2 ClosedEyeScale = new Vector2(0.35f, 0.07f);
        private static readonly Vector2 OpenEyeScale = new Vector2(0.24f, 0.24f);

        private const float ShiftDuration = 0.7f;
        private const float ShiftAngle = 7f;

        public bool IsOverdosing { get; private set; }

        /// <summary>True while a sleeping monster is being nudged and has stirred.</summary>
        public bool IsStirring => !IsOverdosing && hovered && nudgeEnabled;

        public event Action<SpotMonster> Clicked;

        private Transform belly;
        private Vector3 bellyScale;
        private SpriteRenderer ring;
        private SpriteRenderer eyeLeft;
        private SpriteRenderer eyeRight;
        private float breathOffset;
        private bool clickable = true;
        private bool nudgeEnabled = true;
        private bool hovered;

        private float nextShiftTime;
        private float shiftStartTime = -10f;
        private float shiftDirection = 1f;

        // Hand-drawn version: asleep animation (wakes to idle when nudged), or trouble animation if overdosing.
        private MonsterView art;

        /// <summary>A slightly cooler, greyer tint on the overdosing monster's drawing (a warning sign).</summary>
        private static readonly Color TroubleTint = new Color(0.86f, 0.89f, 0.98f);

        public void Build(Color bodyColor, bool overdosing, Monster? drawing = null)
        {
            IsOverdosing = overdosing;
            breathOffset = UnityEngine.Random.value * 10f;
            nextShiftTime = Time.time + UnityEngine.Random.Range(1.5f, 3.5f);

            if (drawing.HasValue)
            {
                art = MonsterView.Create("Drawing", transform, drawing.Value,
                    overdosing ? MonsterAnim.Trouble : MonsterAnim.Asleep, new Vector2(0f, -1.05f), 2.1f, 10);
            }

            if (art != null)
            {
                if (overdosing)
                {
                    art.Renderer.color = TroubleTint;
                }

                ring = PlaceholderArt.Shape("Ring", transform, PlaceholderArt.Circle, Color.clear,
                    Vector2.zero, new Vector2(2.4f, 2.7f), 9);
                GetComponent<CircleCollider2D>().radius = 1.1f;
                return;
            }

            Color body = overdosing ? Color.Lerp(bodyColor, new Color(0.6f, 0.62f, 0.68f), 0.45f) : bodyColor;
            Color bellyColor = Color.Lerp(body, Color.white, 0.35f);

            // Ring behind the monster, shown after the round to mark the answer.
            ring = PlaceholderArt.Shape("Ring", transform, PlaceholderArt.Circle, Color.clear,
                Vector2.zero, new Vector2(2.2f, 2.5f), 9);

            PlaceholderArt.Shape("Body", transform, PlaceholderArt.Circle, body,
                Vector2.zero, new Vector2(1.8f, 2.1f), 10);

            belly = PlaceholderArt.Shape("Belly", transform, PlaceholderArt.Circle, bellyColor,
                new Vector2(0f, -0.45f), new Vector2(1.0f, 0.8f), 11).transform;
            bellyScale = belly.localScale;

            // Closed eyes on everyone: they all look asleep at first glance.
            eyeLeft = PlaceholderArt.Shape("Eye L", transform, PlaceholderArt.Square, Ink,
                new Vector2(-0.35f, 0.45f), ClosedEyeScale, 12);
            eyeRight = PlaceholderArt.Shape("Eye R", transform, PlaceholderArt.Square, Ink,
                new Vector2(0.35f, 0.45f), ClosedEyeScale, 12);

            PlaceholderArt.Shape("Lips", transform, PlaceholderArt.Circle, overdosing ? BlueLips : HealthyLips,
                new Vector2(0f, 0.08f), new Vector2(0.38f, 0.22f), 12);

            var collider = GetComponent<CircleCollider2D>();
            collider.radius = 1.05f;
        }

        public void SetClickable(bool value)
        {
            clickable = value;
            if (!value)
            {
                transform.localScale = Vector3.one;
            }
        }

        /// <summary>Turn nudging off once the round is over.</summary>
        public void SetNudgeEnabled(bool value)
        {
            nudgeEnabled = value;
        }

        public void Mark(Color color)
        {
            ring.color = color;
        }

        private void Update()
        {
            if (IsOverdosing)
            {
                return; // Still: no breathing, no shifting, no reaction. These are the warning signs.
            }

            if (art != null)
            {
                // Just asleep: shifts now and then, and wakes up (idle animation) while nudged.
                UpdateShift();
                art.Play(IsStirring ? MonsterAnim.Idle : MonsterAnim.Asleep);
                return;
            }

            if (belly == null)
            {
                return;
            }

            float breath = Mathf.Sin((Time.time + breathOffset) * 2.4f) * 0.12f;
            belly.localScale = new Vector3(bellyScale.x * (1f + breath), bellyScale.y * (1f + breath * 1.5f), 1f);

            UpdateShift();
            UpdateEyes();
        }

        // Every few seconds a sleeping monster shifts on the couch: a small tilt and back.
        private void UpdateShift()
        {
            if (Time.time >= nextShiftTime)
            {
                shiftStartTime = Time.time;
                shiftDirection = UnityEngine.Random.value < 0.5f ? -1f : 1f;
                nextShiftTime = Time.time + UnityEngine.Random.Range(2.5f, 4.5f);
            }

            float t = (Time.time - shiftStartTime) / ShiftDuration;
            float angle = t >= 0f && t <= 1f ? Mathf.Sin(t * Mathf.PI) * ShiftAngle * shiftDirection : 0f;
            transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        // Nudged (hovered): a sleeping monster opens its eyes.
        private void UpdateEyes()
        {
            bool open = IsStirring;
            Sprite sprite = open ? PlaceholderArt.Circle : PlaceholderArt.Square;
            Vector2 scale = open ? OpenEyeScale : ClosedEyeScale;

            eyeLeft.sprite = sprite;
            eyeRight.sprite = sprite;
            eyeLeft.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            eyeRight.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        private void OnMouseEnter()
        {
            hovered = true;
            if (IsStirring)
            {
                Sound.Play(Sfx.Hm, 0.7f, UnityEngine.Random.Range(0.9f, 1.15f));
            }
            if (clickable)
            {
                transform.localScale = Vector3.one * 1.06f;
            }
        }

        private void OnMouseExit()
        {
            hovered = false;
            transform.localScale = Vector3.one;
        }

        private void OnMouseDown()
        {
            if (clickable)
            {
                Clicked?.Invoke(this);
            }
        }
    }
}
