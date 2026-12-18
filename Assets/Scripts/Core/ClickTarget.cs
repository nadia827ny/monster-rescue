using System;
using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// Makes an object clickable with the mouse. Needs any 2D collider on the same object.
    /// Grows a little while hovered so players can see what they will click.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ClickTarget : MonoBehaviour
    {
        public bool Interactable = true;
        public float HoverScale = 1.06f;

        public bool Hovered { get; private set; }

        public event Action<ClickTarget> Clicked;

        private Vector3 baseScale;

        private void Awake()
        {
            baseScale = transform.localScale;
        }

        private void Update()
        {
            bool grow = Interactable && Hovered;
            transform.localScale = grow ? baseScale * HoverScale : baseScale;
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
            if (Interactable)
            {
                Clicked?.Invoke(this);
            }
        }
    }
}
