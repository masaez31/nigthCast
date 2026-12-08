using System.Collections.Generic;
using UnityEngine;

namespace NightCast.Runtime.UI
{
    public enum ScreenId
    {
        Splash,
        Title,
        Prologue,
        Port,
        Garage,
        Shop,
        Journal,
        Map,
        Fishing,
        Dawn
    }

    /// <summary>
    /// Enrutador central de pantallas para activar una unica pantalla principal a la vez.
    /// </summary>
    public sealed class ScreenRouter
    {
        private readonly Dictionary<ScreenId, RectTransform> _screens = new Dictionary<ScreenId, RectTransform>(10);

        public ScreenId CurrentScreen { get; private set; } = ScreenId.Splash;

        public void Register(ScreenId id, RectTransform root)
        {
            if (root != null)
            {
                _screens[id] = root;
            }
        }

        public void ShowOnly(ScreenId target)
        {
            CurrentScreen = target;
            foreach (var kv in _screens)
            {
                if (kv.Value != null)
                {
                    kv.Value.gameObject.SetActive(kv.Key == target);
                }
            }
        }

        public bool IsActive(ScreenId id)
        {
            return _screens.TryGetValue(id, out RectTransform rt) && rt != null && rt.gameObject.activeInHierarchy;
        }
    }
}
