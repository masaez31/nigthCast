using System;
using System.IO;
using UnityEngine;

namespace NightCast.Core
{
    public static class SaveService
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "nightcast_save_v1.json");

        public static bool HasSave()
        {
            try
            {
                return File.Exists(SavePath);
            }
            catch
            {
                return false;
            }
        }

        public static void Save(PlayerState state)
        {
            if (state == null) return;
            try
            {
                string json = JsonUtility.ToJson(state, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] No se pudo guardar partida: {ex.Message}");
            }
        }

        public static PlayerState LoadOrDefault()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<PlayerState>(json);
                    if (loaded != null && !string.IsNullOrEmpty(loaded.equippedRodId))
                    {
                        EnsureCollectionsValid(loaded);
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Error al cargar partida, iniciando nueva: {ex.Message}");
            }
            return PlayerState.CreateDefault();
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Error al borrar partida: {ex.Message}");
            }
        }

        private static void EnsureCollectionsValid(PlayerState s)
        {
            if (s.ownedRodIds == null) s.ownedRodIds = new System.Collections.Generic.List<string>();
            if (s.ownedReelIds == null) s.ownedReelIds = new System.Collections.Generic.List<string>();
            if (s.ownedLineIds == null) s.ownedLineIds = new System.Collections.Generic.List<string>();
            if (s.ownedLicenseIds == null) s.ownedLicenseIds = new System.Collections.Generic.List<string>();
            if (s.defeatedBossIds == null) s.defeatedBossIds = new System.Collections.Generic.List<string>();
            if (s.seenDialogs == null) s.seenDialogs = new System.Collections.Generic.List<string>();
            if (s.rodDurabilities == null) s.rodDurabilities = new System.Collections.Generic.List<RodDurabilityEntry>();
            if (s.baitStocks == null) s.baitStocks = new System.Collections.Generic.List<BaitStockEntry>();
            if (s.catchRecords == null) s.catchRecords = new System.Collections.Generic.List<CatchRecord>();

            if (!s.ownedRodIds.Contains("rod_basica")) s.ownedRodIds.Add("rod_basica");
            if (!s.ownedReelIds.Contains("reel_basico")) s.ownedReelIds.Add("reel_basico");
            if (!s.ownedLineIds.Contains("line_mono")) s.ownedLineIds.Add("line_mono");
            s.RebuildIndices();
        }
    }
}
