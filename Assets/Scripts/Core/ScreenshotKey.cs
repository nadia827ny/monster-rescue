#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace MonsterRescue.Core
{
    // Editor-only: press F12 in Play mode to save a PNG of the Game view to Builds/Screenshots.
    public class ScreenshotKey : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("ScreenshotKey");
            DontDestroyOnLoad(go);
            go.AddComponent<ScreenshotKey>();
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.F12)) return;
            string dir = Path.Combine(Application.dataPath, "..", "Builds", "Screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, $"shot_{System.DateTime.Now:HHmmss_fff}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("Saved screenshot " + path);
        }
    }
}
#endif
