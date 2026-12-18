using System;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// Click, hold and drag an object with the mouse. Needs any 2D collider on the same object.
    /// Grows a little on hover and lifts (grows more) while held, so it feels picked up.
    /// On release it raises Dropped; the microgame decides what the drop means.
    /// ReturnHome() glides it back to where it started.
    /// Turning Interactable off puts it back to its normal size, so set any custom scale after that.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Draggable : MonoBehaviour
    {
        /// <summary>Local position it returns to. Set when building the object.</summary>
        public Vector3 Home;

        public float ReturnSpeed = 18f;
        public float HoverScale = 1.06f;
        public float LiftScale = 1.18f;

        public bool Interactable
        {
            get => interactable;
            set
            {
                bool turningOff = interactable && !value;
                interactable = value;
                if (turningOff)
                {
                    IsDragging = false;
                    Hovered = false;
                    if (baseScaleSet)
                    {
                        transform.localScale = baseScale;
                    }
                }
            }
        }

        public bool IsDragging { get; private set; }
        public bool IsReturning => returning;
        public bool Hovered { get; private set; }

        public event Action<Draggable> Dropped;

        private bool interactable = true;
        private Vector3 grabOffset;
        private bool returning;
        private Vector3 baseScale = Vector3.one;
        private bool baseScaleSet;

        public void ReturnHome()
        {
            returning = true;
        }

        public void Place(Vector3 localPosition)
        {
            returning = false;
            transform.localPosition = localPosition;
        }

        private void Awake()
        {
            baseScale = transform.localScale;
            baseScaleSet = true;
        }

        private void Update()
        {
            if (interactable)
            {
                float target = IsDragging ? LiftScale : (Hovered ? HoverScale : 1f);
                transform.localScale = Vector3.Lerp(transform.localScale, baseScale * target, 1f - Mathf.Exp(-20f * Time.deltaTime));
            }

            if (!returning)
            {
                return;
            }

            transform.localPosition = Vector3.MoveTowards(transform.localPosition, Home, ReturnSpeed * Time.deltaTime);
            if ((transform.localPosition - Home).sqrMagnitude < 0.0001f)
            {
                transform.localPosition = Home;
                returning = false;
            }
        }

        private void OnMouseEnter()
        {
            Hovered = true;
        }

        private void OnMouseExit()
        {
            Hovered = false;
        }

        private void OnMouseDown()
        {
            if (!interactable)
            {
                return;
            }

            IsDragging = true;
            returning = false;
            Sound.Play(Sfx.PickUp, 0.8f);
            grabOffset = transform.position - MouseWorld();
        }

        private void OnMouseDrag()
        {
            if (!IsDragging)
            {
                return;
            }

            if (!interactable)
            {
                IsDragging = false;
                return;
            }

            transform.position = MouseWorld() + grabOffset;
        }

        private void OnMouseUp()
        {
            if (!IsDragging)
            {
                return;
            }

            IsDragging = false;
            if (interactable)
            {
                Sound.Play(Sfx.PutDown, 0.7f);
                Dropped?.Invoke(this);
            }
        }

        private static Vector3 MouseWorld()
        {
            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            return world;
        }
    }
}
