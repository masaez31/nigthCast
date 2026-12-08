using System;
using System.IO;
using UnityEngine;
using NightCast.Core;
using NightCast.Core.Services;

namespace NightCast.Runtime.Persistence
{
    /// <summary>
    /// Persistencia JSON atomica con archivo temporal (.tmp) y respaldo automatico (.bak)
    /// para evitar corrupcion de partida ante cierres abruptos.
    /// </summary>
    public sealed class JsonFileSaveRepository : ISaveRepository
    {
        private readonly string _primaryPath;
        private readonly string _tempPath;
        private readonly string _backupPath;

        public JsonFileSaveRepository(string filePath)
        {
            _primaryPath = filePath;
            _tempPath = filePath + ".tmp";
            _backupPath = filePath + ".bak";
        }

        public bool Exists()
        {
            try
            {
                return File.Exists(_primaryPath) || File.Exists(_backupPath);
            }
            catch
            {
                return false;
            }
        }

        public void Save(PlayerState state)
        {
            if (state == null) return;
            try
            {
                string dir = Path.GetDirectoryName(_primaryPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(state, true);
                File.WriteAllText(_tempPath, json);

                if (File.Exists(_primaryPath))
                {
                    File.Copy(_primaryPath, _backupPath, true);
                    File.Delete(_primaryPath);
                }
                File.Move(_tempPath, _primaryPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonFileSaveRepository] Error al guardar partida: {ex.Message}");
            }
        }

        public bool TryLoad(out PlayerState state)
        {
            if (TryReadFile(_primaryPath, out state))
            {
                return true;
            }

            if (TryReadFile(_backupPath, out state))
            {
                Debug.LogWarning("[JsonFileSaveRepository] Partida recuperada desde respaldo .bak.");
                return true;
            }

            state = null;
            return false;
        }

        public void Delete()
        {
            TryDeleteFile(_primaryPath);
            TryDeleteFile(_tempPath);
            TryDeleteFile(_backupPath);
        }

        private static bool TryReadFile(string path, out PlayerState loaded)
        {
            loaded = null;
            try
            {
                if (!File.Exists(path)) return false;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;

                var parsed = JsonUtility.FromJson<PlayerState>(json);
                if (parsed != null && !string.IsNullOrEmpty(parsed.equippedRodId))
                {
                    loaded = parsed;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonFileSaveRepository] Fallo al leer '{path}': {ex.Message}");
            }
            return false;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonFileSaveRepository] No se pudo borrar '{path}': {ex.Message}");
            }
        }
    }
}
