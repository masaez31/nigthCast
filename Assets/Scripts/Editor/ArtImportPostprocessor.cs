#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace NightCast.Editor
{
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
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            bool isBackground = file.StartsWith("bg_") || file == "portada";

            importer.filterMode = isBackground ? FilterMode.Bilinear : FilterMode.Point;
            importer.maxTextureSize = isBackground ? 2048 : 1024;
        }
    }
}
#endif
