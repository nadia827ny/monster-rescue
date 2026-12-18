using UnityEngine;

namespace MonsterRescue.Core
{
    /// <summary>
    /// One animated hand-drawn monster. The object's position is where its feet touch the ground,
    /// and its height (world units) is the standing body height. Switch animations with Play().
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MonsterView : MonoBehaviour
    {
        public Monster Monster { get; private set; }
        public MonsterAnim Anim { get; private set; }
        public SpriteRenderer Renderer { get; private set; }

        private Sprite[] frames;
        private float time;
        private float speed = 1f;

        /// <summary>Creates a monster as a child of parent. Returns null if the art is not available.</summary>
        public static MonsterView Create(string name, Transform parent, Monster monster, MonsterAnim anim,
            Vector2 feetPosition, float height, int sortingOrder)
        {
            if (!MonsterArt.HasArt || MonsterArt.Frames(monster, anim) == null)
            {
                return null;
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feetPosition;
            go.transform.localScale = new Vector3(height, height, 1f);

            var view = go.AddComponent<MonsterView>();
            view.Renderer = go.GetComponent<SpriteRenderer>();
            view.Renderer.sortingOrder = sortingOrder;
            view.Monster = monster;
            view.Play(anim, true);
            return view;
        }

        /// <summary>Switch animation. randomStart starts at a random frame so a crowd does not move in sync.</summary>
        public void Play(MonsterAnim anim, bool randomStart = false)
        {
            var next = MonsterArt.Frames(Monster, anim);
            if (next == null)
            {
                return; // keep the current animation rather than show nothing
            }

            if (frames == next)
            {
                return;
            }

            Anim = anim;
            frames = next;
            time = randomStart ? Random.value * frames.Length / MonsterArt.FramesPerSecond : 0f;
            Renderer.sprite = frames[0];
        }

        /// <summary>1 = normal speed. Used to make dancing look livelier or slower.</summary>
        public void SetSpeed(float value)
        {
            speed = value;
        }

        public void SetFlipped(bool flipped)
        {
            Renderer.flipX = flipped;
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0)
            {
                return;
            }

            time += Time.deltaTime * speed;
            int frame = Mathf.FloorToInt(time * MonsterArt.FramesPerSecond);
            frame = MonsterArt.Loops(Anim) ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
            Renderer.sprite = frames[frame];
        }
    }
}
