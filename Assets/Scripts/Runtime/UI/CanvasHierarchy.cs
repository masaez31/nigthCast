using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightCast.Runtime.UI
{
    /// <summary>
    /// Construye la jerarquia de sub-Canvas por codigo (Zero-Inspector Wiring) para aislar
    /// los rebuilds de geometria uGUI entre menus estaticos, escenario, HUD, VFX y modales.
    /// </summary>
    public sealed class CanvasHierarchy
    {
        public Canvas RootCanvas { get; }
        public RectTransform StaticMenusRoot { get; }
        public RectTransform FishingRoot { get; }
        public RectTransform FishingStageRoot { get; }
        public RectTransform FishingHudRoot { get; }
        public RectTransform FishingVfxRoot { get; }
        public RectTransform ModalOverlayRoot { get; }
        public Font DefaultFont { get; }

        public CanvasHierarchy()
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasObj = new GameObject("MainCanvas");
            RootCanvas = canvasObj.AddComponent<Canvas>();
            RootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RootCanvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            DefaultFont = UIHelper.GetDefaultFont();

            StaticMenusRoot = CreateSubCanvas("StaticMenusCanvas", canvasObj.transform, 0, interactive: true);

            FishingRoot = UIHelper.CreatePanel("FishingScreen", canvasObj.transform);
            FishingStageRoot = CreateSubCanvas("FishingStageCanvas", FishingRoot, 10, interactive: false);
            FishingHudRoot = CreateSubCanvas("FishingHudCanvas", FishingRoot, 20, interactive: true);
            FishingVfxRoot = CreateSubCanvas("FishingVfxCanvas", FishingRoot, 30, interactive: false);

            ModalOverlayRoot = CreateSubCanvas("ModalOverlayCanvas", canvasObj.transform, 50, interactive: true);
        }

        private static RectTransform CreateSubCanvas(string name, Transform parent, int sortingOrder, bool interactive)
        {
            RectTransform rect = UIHelper.CreatePanel(name, parent);
            Canvas sub = rect.gameObject.AddComponent<Canvas>();
            sub.overrideSorting = true;
            sub.sortingOrder = sortingOrder;
            if (interactive)
            {
                rect.gameObject.AddComponent<GraphicRaycaster>();
            }
            return rect;
        }
    }
}
