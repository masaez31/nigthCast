#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace NightCast.Editor
{
    /// <summary>
    /// Configura la importacion de sprites en Assets/Resources/Art/ sin editar .meta a mano:
    /// - Fondos grandes (bg_*, portada): FilterMode.Bilinear + CompressedHQ (~75% menos VRAM)
    /// - Sprites pixel-art (peces, equipo, personajes): FilterMode.Point + nitidez intacta
    /// </summary>
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/Art/")) return;

            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;

            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool isBackground = file.StartsWith("bg_") || file == "portada";

            importer.textureCompression = isBackground
                ? TextureImporterCompression.CompressedHQ
                : TextureImporterCompression.Uncompressed;
            importer.filterMode = isBackground ? FilterMode.Bilinear : FilterMode.Point;
            importer.maxTextureSize = isBackground ? 2048 : 1024;
        }

        [MenuItem("CLI/Optimize Art Import Settings")]
        public static void ReimportAllArt()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            Debug.Log($"[ArtImportPostprocessor] Reimportadas {guids.Length} texturas de arte con configuracion optima.");
        }
    }
}
#endif
