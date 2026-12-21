#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NightCast.Editor
{
    /// <summary>
    /// Configura automaticamente la importacion de audio en Assets/Resources/Audio/
    /// siguiendo las guias de optimize-audio sin editar archivos .meta manualmente:
    /// - Musica y ambiente (>10s): Streaming + Vorbis 0.70 (RAM casi nula)
    /// - Voces narradas (10-20s): CompressedInMemory + Vorbis 0.65 + 22050 Hz + LoadInBackground
    /// - SFX cortos: DecompressOnLoad + ADPCM + PreloadAudioData (latencia cero)
    /// </summary>
    public class AudioImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string normalized = assetPath.Replace('\\', '/');
            if (!normalized.Contains("Assets/Resources/Audio/")) return;

            var importer = assetImporter as AudioImporter;
            if (importer == null) return;

            string file = Path.GetFileNameWithoutExtension(normalized).ToLowerInvariant();
            importer.forceToMono = true;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;

            if (file.StartsWith("music_") || file.StartsWith("amb_"))
            {
                settings.loadType = AudioClipLoadType.Streaming;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.70f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.loadInBackground = false; // Streaming ya carga en segundo plano
            }
            else if (file.StartsWith("voice_"))
            {
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.65f;
                settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
                settings.sampleRateOverride = 22050u;
                importer.loadInBackground = true;
            }
            else
            {
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.ADPCM;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.loadInBackground = false;
            }

            importer.defaultSampleSettings = settings;
        }

        [MenuItem("CLI/Optimize Audio Import Settings")]
        public static void ReimportAllAudio()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            Debug.Log($"[AudioImportPostprocessor] Reimportados {guids.Length} clips de audio con configuracion optima.");
        }
    }
}
#endif
