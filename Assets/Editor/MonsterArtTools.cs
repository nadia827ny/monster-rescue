using System.IO;
using MonsterRescue.Core;
using UnityEditor;
using UnityEngine;

namespace MonsterRescue.EditorTools
{
    /// <summary>
    /// Editor-only helpers for the hand-drawn monster art in Assets/Art.
    ///  1. Import settings: every sheet in Assets/Art/&lt;monster&gt;/ is imported as a Sprite, no mipmaps,
    ///     max size 2048, transparent edges kept clean. (_previews GIFs are left alone and not used by the game.)
    ///  2. The art index: Assets/Resources/MonsterArtIndex.asset lists every sheet so the game can load them.
    ///     It rebuilds itself when art in Assets/Art changes, or from the menu: Monster Rescue > Rebuild Art Index.
    /// </summary>
    public class MonsterArtTools : AssetPostprocessor
    {
        private const string ArtFolder = "Assets/Art/";
        private const string PreviewFolder = "Assets/Art/_previews/";
        private const string IndexFolder = "Assets/Resources";
        private const string IndexPath = "Assets/Resources/MonsterArtIndex.asset";

        // Bump this to make Unity reimport the art with the settings below.
        public override uint GetVersion()
        {
            return 1;
        }

        private static bool IsSheet(string path)
        {
            return path.StartsWith(ArtFolder) && !path.StartsWith(PreviewFolder) &&
                   path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);
        }

        private void OnPreprocessTexture()
        {
            if (!IsSheet(assetPath))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool artChanged = false;
            foreach (var list in new[] { imported, deleted, moved, movedFrom })
            {
                foreach (var path in list)
                {
                    if (IsSheet(path))
                    {
                        artChanged = true;
                    }
                }
            }

            if (artChanged || AssetDatabase.LoadAssetAtPath<MonsterArtIndex>(IndexPath) == null)
            {
                // Wait until the import finishes before touching other assets.
                EditorApplication.delayCall += RebuildIndex;
            }
        }

        [MenuItem("Monster Rescue/Rebuild Art Index")]
        public static void RebuildIndex()
        {
            if (!Directory.Exists(IndexFolder))
            {
                Directory.CreateDirectory(IndexFolder);
                AssetDatabase.Refresh();
            }

            var index = AssetDatabase.LoadAssetAtPath<MonsterArtIndex>(IndexPath);
            if (index == null)
            {
                index = ScriptableObject.CreateInstance<MonsterArtIndex>();
                AssetDatabase.CreateAsset(index, IndexPath);
            }

            index.Entries.Clear();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsSheet(path))
                {
                    continue;
                }

                index.Entries.Add(new MonsterArtIndex.Entry
                {
                    Key = Path.GetFileNameWithoutExtension(path),
                    Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                });
            }

            EditorUtility.SetDirty(index);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Monster Rescue] Art index rebuilt: {index.Entries.Count} sheets.");
        }

        [MenuItem("Monster Rescue/Reimport Art")]
        public static void ReimportArt()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (IsSheet(path))
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            RebuildIndex();
        }
    }
}
