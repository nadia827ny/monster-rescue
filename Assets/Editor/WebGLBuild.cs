using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MonsterRescue.EditorTools
{
    /// <summary>
    /// Menu: Monster Rescue > Build WebGL for itch.
    /// Builds the game for the browser into Builds/WebGL, then zips it to Builds/MonsterRescue-WebGL.zip
    /// with index.html at the top of the zip, which is how itch.io wants it.
    /// On itch: upload the zip, tick "This file will be played in the browser", set the viewport to 960 x 600
    /// (or turn on the fullscreen button).
    /// </summary>
    public static class WebGLBuild
    {
        private const string OutputFolder = "Builds/WebGL";
        private const string ZipPath = "Builds/MonsterRescue-WebGL.zip";

        [MenuItem("Monster Rescue/Build WebGL for itch")]
        public static void Build()
        {
            // itch.io can't send the headers Brotli/Gzip builds need, so a compressed build needs the
            // decompression fallback to load there. (This project's builds are uncompressed, which also works.)
            if (PlayerSettings.WebGL.compressionFormat != WebGLCompressionFormat.Disabled)
            {
                PlayerSettings.WebGL.decompressionFallback = true;
            }

            var scenes = EditorBuildSettings.scenes;
            var paths = new System.Collections.Generic.List<string>();
            foreach (var scene in scenes)
            {
                if (scene.enabled)
                {
                    paths.Add(scene.path);
                }
            }
            if (paths.Count == 0)
            {
                Debug.LogError("[Monster Rescue] No scenes in Build Settings. Add Assets/game.unity and try again.");
                return;
            }

            if (Directory.Exists(OutputFolder))
            {
                Directory.Delete(OutputFolder, true);
            }

            var options = new BuildPlayerOptions
            {
                scenes = paths.ToArray(),
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[Monster Rescue] WebGL build failed: {report.summary.result}, {report.summary.totalErrors} error(s). See the Console.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ZipPath));
            if (File.Exists(ZipPath))
            {
                File.Delete(ZipPath);
            }
            ZipFile.CreateFromDirectory(OutputFolder, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);

            long mb = new FileInfo(ZipPath).Length / (1024 * 1024);
            Debug.Log($"[Monster Rescue] WebGL build done ({mb} MB zip). Upload {Path.GetFullPath(ZipPath)} to itch.");
            EditorUtility.RevealInFinder(ZipPath);
        }
    }
}
