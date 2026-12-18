using UnityEngine;

namespace MonsterRescue.Microgames.NarcanRush
{
    public enum NarcanZoneKind
    {
        Nose,
        Mouth,
        Arm
    }

    /// <summary>A body part the spray can be dropped on. Only the nose is correct.</summary>
    [RequireComponent(typeof(Collider2D))]
    public class NarcanZone : MonoBehaviour
    {
        public NarcanZoneKind Kind;
    }
}
