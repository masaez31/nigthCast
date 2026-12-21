using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NightCast.Core.Services;
using NightCast.Runtime.Persistence;

namespace NightCast.Core
{
    /// <summary>
    /// Fachada de persistencia compatible con todo el proyecto.
    /// Delega en ISaveRepository (por defecto JsonFileSaveRepository atomico con .tmp + .bak)
    /// y ofrece debounce de escritura para evitar guardados redundantes en el mismo frame.
    /// </summary>
    public static class SaveService
    {
        private static ISaveRepository _repository;
        private static bool _isDirty;
        private static float _lastSaveTime = -10f;
        private const float MinSaveIntervalSeconds = 0.25f;

        private static ISaveRepository Repository
        {
            get
            {
                if (_repository == null)
                {
                    string path = Path.Combine(Application.persistentDataPath, "nightcast_save_v1.json");
                    _repository = new JsonFileSaveRepository(path);
                }
                return _repository;
            }
        }

        public static void SetRepository(ISaveRepository repository)
        {
            _repository = repository;
            _isDirty = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _repository = null;
            _isDirty = false;
            _lastSaveTime = -10f;
        }

        public static bool HasSave() => Repository.Exists();

        public static void MarkDirty()
        {
            _isDirty = true;
        }

        public static void FlushIfDirty(PlayerState state, float currentTime, bool forceImmediate = false)
        {
            if (!_isDirty || state == null) return;
            if (!forceImmediate && (currentTime - _lastSaveTime) < MinSaveIntervalSeconds) return;

            Save(state);
            _lastSaveTime = currentTime;
        }

        public static void Save(PlayerState state)
        {
            if (state == null) return;
            _isDirty = false;
            Repository.Save(state);
        }

        public static PlayerState LoadOrDefault()
        {
            if (Repository.TryLoad(out PlayerState loaded) && loaded != null)
            {
                EnsureCollectionsValid(loaded);
                return loaded;
            }
            return PlayerState.CreateDefault();
        }

        public static void DeleteSave()
        {
            _isDirty = false;
            Repository.Delete();
        }

        private static void EnsureCollectionsValid(PlayerState s)
        {
            if (s.ownedRodIds == null) s.ownedRodIds = new List<string>();
            if (s.ownedReelIds == null) s.ownedReelIds = new List<string>();
            if (s.ownedLineIds == null) s.ownedLineIds = new List<string>();
            if (s.ownedLicenseIds == null) s.ownedLicenseIds = new List<string>();
            if (s.defeatedBossIds == null) s.defeatedBossIds = new List<string>();
            if (s.seenDialogs == null) s.seenDialogs = new List<string>();
            if (s.rodDurabilities == null) s.rodDurabilities = new List<RodDurabilityEntry>();
            if (s.baitStocks == null) s.baitStocks = new List<BaitStockEntry>();
            if (s.catchRecords == null) s.catchRecords = new List<CatchRecord>();

            if (!s.ownedRodIds.Contains("rod_basica")) s.ownedRodIds.Add("rod_basica");
            if (!s.ownedReelIds.Contains("reel_basico")) s.ownedReelIds.Add("reel_basico");
            if (!s.ownedLineIds.Contains("line_mono")) s.ownedLineIds.Add("line_mono");

            if (!s.volumesInitialized)
            {
                s.musicVolume = 1.0f;
                s.sfxVolume = 1.0f;
                s.volumesInitialized = true;
            }
            else
            {
                s.musicVolume = CoreMath.Clamp01(s.musicVolume);
                s.sfxVolume = CoreMath.Clamp01(s.sfxVolume);
            }

            s.RebuildIndices();
        }
    }
}
