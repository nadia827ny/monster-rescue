using System;
using UnityEngine;

namespace MonsterRescue.Microgames.CallForHelp
{
    /// <summary>One clickable key on the phone keypad.</summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class PhoneKey : MonoBehaviour
    {
        public int Index;
        public char Digit; // '*' and '#' never count as digits

        public bool Hovered { get; private set; }

        public event Action<PhoneKey> Clicked;

        private void Awake()
        {
            GetComponent<CircleCollider2D>().radius = 0.5f;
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
            Clicked?.Invoke(this);
        }
    }
}
