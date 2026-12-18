using UnityEngine;

namespace MonsterRescue.Core
{
    public enum ArmPose
    {
        Open,  // _arm_open: open palm (holding out, pushing)
        Grab,  // _arm_grab: closed fist
        Point  // _arm_point: pointing finger
    }

    /// <summary>
    /// A hand-drawn monster arm (Assets/Art/arms/&lt;monster&gt;_arm_&lt;pose&gt;.png) that reaches from a shoulder to a point.
    /// The drawing is split in two: the tube of the arm stretches to fit the distance, the hand keeps its shape.
    /// Drawings have the shoulder on the left and the hand on the right.
    /// </summary>
    public class ArmView : MonoBehaviour
    {
        // Measured on the arm drawings: the hand starts at about 62% of the width, its centre is at about 82%.
        private const float HandStart = 0.62f;
        private const float HandCentre = 0.82f;

        private Monster monster;
        private ArmPose pose;
        private float thickness;
        private SpriteRenderer tube;
        private SpriteRenderer hand;
        private float worldPerPixel;
        private float tubePixels;
        private float handOffsetPixels;

        /// <summary>Creates an arm. Returns null if the drawings are missing.</summary>
        public static ArmView Create(string name, Transform parent, Monster monster, ArmPose pose, float thickness, int sortingOrder)
        {
            if (MonsterArt.Texture(Key(monster, pose)) == null)
            {
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var arm = go.AddComponent<ArmView>();
            arm.monster = monster;
            arm.thickness = thickness;

            arm.tube = new GameObject("Arm").AddComponent<SpriteRenderer>();
            arm.tube.transform.SetParent(go.transform, false);
            arm.tube.sortingOrder = sortingOrder;

            arm.hand = new GameObject("Hand").AddComponent<SpriteRenderer>();
            arm.hand.transform.SetParent(go.transform, false);
            arm.hand.sortingOrder = sortingOrder + 1;

            arm.SetPose(pose);
            return arm;
        }

        private static string Key(Monster monster, ArmPose pose)
        {
            string suffix = pose == ArmPose.Open ? "open" : pose == ArmPose.Grab ? "grab" : "point";
            return $"{MonsterArt.Name(monster)}_arm_{suffix}";
        }

        public void SetPose(ArmPose next)
        {
            Texture2D t = MonsterArt.Texture(Key(monster, next));
            if (t == null)
            {
                return;
            }

            pose = next;
            float split = Mathf.Clamp(Mathf.Round(t.width * HandStart), 1f, t.width - 1f); // whole pixels, inside the texture
            tube.sprite = Sprite.Create(t, new Rect(0, 0, split, t.height), new Vector2(0f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            float handPivot = (HandCentre - HandStart) / (1f - HandStart);
            hand.sprite = Sprite.Create(t, new Rect(split, 0, t.width - split, t.height), new Vector2(handPivot, 0.5f), 1f, 0,
                SpriteMeshType.FullRect);

            worldPerPixel = thickness / t.height;
            tubePixels = split;
            handOffsetPixels = t.width * (HandCentre - HandStart);
        }

        public ArmPose Pose => pose;

        /// <summary>Stretch the arm from the shoulder so the centre of the hand is at handCentre (local positions).</summary>
        public void Aim(Vector2 shoulder, Vector2 handCentre)
        {
            Vector2 delta = handCentre - shoulder;
            float distance = Mathf.Max(0.01f, delta.magnitude);
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            bool pointingLeft = Mathf.Abs(angle) > 90f;
            var rotation = Quaternion.Euler(0f, 0f, angle);

            // Hand: fixed size, centred on the target. Flip it when reaching left so it is not upside down.
            hand.transform.localPosition = handCentre;
            hand.transform.localRotation = rotation;
            hand.transform.localScale = new Vector3(worldPerPixel, worldPerPixel, 1f);
            hand.flipY = pointingLeft;

            // Tube: from the shoulder to where the hand piece starts, stretched to fit.
            float tubeLength = Mathf.Max(0.05f, distance - handOffsetPixels * worldPerPixel);
            float stretch = tubeLength / (tubePixels * worldPerPixel);
            tube.transform.localPosition = shoulder;
            tube.transform.localRotation = rotation;
            tube.transform.localScale = new Vector3(worldPerPixel * stretch, worldPerPixel, 1f);
            tube.flipY = pointingLeft;
        }
    }
}
