using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NightCast.Runtime
{
    public static class UIHelper
    {
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static Sprite _circleSprite;
        private static Texture2D _circleTexture;
        private static Sprite _sonarConeSprite;
        private static Texture2D _sonarConeTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCaches()
        {
            _spriteCache.Clear();
            DestroyIfAlive(ref _circleSprite);
            DestroyIfAlive(ref _circleTexture);
            DestroyIfAlive(ref _sonarConeSprite);
            DestroyIfAlive(ref _sonarConeTexture);
        }

        private static void DestroyIfAlive<T>(ref T obj) where T : Object
        {
            if (obj != null)
            {
                if (Application.isPlaying) Object.Destroy(obj);
                else Object.DestroyImmediate(obj);
                obj = null;
            }
        }

        public static Font GetDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        /// <summary>
        /// Carga segura de sprites desde Assets/Resources/Art/ con fallback automatico a Texture2D
        /// para que nunca falle por configuracion de importacion ni lance NullReferenceException.
        /// </summary>
        public static Sprite LoadSprite(string resourcePath, bool pointFilter = false)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_spriteCache.TryGetValue(resourcePath, out Sprite cached) && cached != null) return cached;

            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(resourcePath);
                if (tex != null)
                {
                    if (pointFilter) tex.filterMode = FilterMode.Point;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }
            _spriteCache[resourcePath] = sp;
            return sp;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - r) / r;
                    float dy = (y + 0.5f - r) / r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1.0f - d) * 28f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _circleTexture = tex;
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }

        public static Sprite GetSonarConeSprite()
        {
            if (_sonarConeSprite != null) return _sonarConeSprite;
            const int w = 128;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = 1f - (y / (float)(h - 1)); // 0 en parte superior, 1 abajo
                float halfWidth = Mathf.Lerp(0.06f, 0.48f, ny);
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs((x / (float)(w - 1)) - 0.5f);
                    if (nx <= halfWidth)
                    {
                        float edge = 1f - (nx / halfWidth);
                        float fadeY = (1f - ny * 0.85f);
                        float a = Mathf.Clamp01(edge * 1.4f) * fadeY * 0.45f;
                        tex.SetPixel(x, y, new Color(0.25f, 1f, 0.72f, a));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            _sonarConeTexture = tex;
            _sonarConeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f), 100f);
            return _sonarConeSprite;
        }

        public static RectTransform CreatePanel(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static RectTransform CreateImagePanel(string name, Transform parent, Color color, float minX = 0, float minY = 0, float maxX = 1, float maxY = 1, bool raycast = true)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image img = obj.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return rect;
        }

        public static Image SetBackgroundImage(RectTransform panel, string spritePath, Color fallbackColor)
        {
            if (panel == null) return null;
            if (!panel.gameObject.TryGetComponent(out Image img))
            {
                img = panel.gameObject.AddComponent<Image>();
            }
            Sprite sp = LoadSprite(spritePath, false);
            if (sp != null)
            {
                img.sprite = sp;
                img.color = Color.white;
            }
            else
            {
                img.sprite = null;
                img.color = fallbackColor;
            }
            return img;
        }

        public static RectTransform CreateHudBg(string name, Transform parent, float anchorX, float anchorY, Vector2 anchoredPos, Vector2 size, Color? bgColor = null, Color? borderColor = null, bool raycast = false)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(anchorX, anchorY);
            rect.anchorMax = new Vector2(anchorX, anchorY);
            rect.pivot = new Vector2(anchorX, anchorY);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.color = bgColor ?? new Color(0.03f, 0.06f, 0.13f, 0.78f);
            img.raycastTarget = raycast;

            if (borderColor.HasValue)
            {
                Outline o = obj.AddComponent<Outline>();
                o.effectColor = borderColor.Value;
                o.effectDistance = new Vector2(2f, -2f);
            }
            return rect;
        }

        public static RectTransform CreateCenteredSprite(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 pivot, Color? fallbackColor = null)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = pivot;
            rect.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor ?? new Color(0.3f, 0.6f, 0.8f, 0.8f);
            }
            img.raycastTarget = false;
            return rect;
        }

        public static Button CreateButton(string name, Transform parent, string text, Font font, Vector2 pos, Vector2 size, Vector2 pivot, int fontSize = 24)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = pivot;
            rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Image img = obj.AddComponent<Image>();
            img.color = new Color(0.12f, 0.22f, 0.36f);
            Button btn = obj.AddComponent<Button>();

            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0.92f, 0.94f, 0.98f, 1f);
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.76f, 0.84f, 0.94f, 1f);
            cb.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.7f);
            btn.colors = cb;

            Text txt = new GameObject("Text").AddComponent<Text>();
            txt.rectTransform.SetParent(rect, false);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = new Vector2(10, 4);
            txt.rectTransform.offsetMax = new Vector2(-10, -4);
            txt.text = text;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.raycastTarget = false;

            return btn;
        }

        public static void StyleButton(Button b, Color bgColor, Color borderColor, Color? textColor = null)
        {
            if (b == null) return;
            if (b.TryGetComponent(out Image img)) img.color = bgColor;
            Text txt = b.GetComponentInChildren<Text>();
            if (txt != null) txt.color = textColor ?? Color.white;
            if (!b.gameObject.TryGetComponent(out Outline outline))
            {
                outline = b.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = borderColor;
            outline.effectDistance = new Vector2(2, -2);
        }

        public static Text CreateText(string name, Transform parent, string text, Font font, int size, Vector2 pos, Vector2 rectSize, Vector2 pivot, TextAnchor alignment = TextAnchor.MiddleCenter, bool bold = false)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = pivot;
            rect.anchorMax = pivot;
            rect.pivot = pivot;
            rect.anchoredPosition = pos;
            rect.sizeDelta = rectSize;

            Text txt = obj.AddComponent<Text>();
            txt.text = text;
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            txt.alignment = alignment;
            txt.color = Color.white;
            txt.raycastTarget = false;
            return txt;
        }

        public static void AddOutline(Text txt, Color color, float dist = 2f)
        {
            if (txt == null) return;
            if (!txt.gameObject.TryGetComponent(out Outline outline))
            {
                outline = txt.gameObject.AddComponent<Outline>();
            }
            outline.effectColor = color;
            outline.effectDistance = new Vector2(dist, -dist);
        }

        public static Slider CreateSlider(string name, Transform parent, Vector2 pos, Vector2 size, Color? fillColor = null)
        {
            GameObject obj = new GameObject(name);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;

            Slider slider = obj.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;

            RectTransform bg = CreateImagePanel("Background", rect, new Color(0.05f, 0.07f, 0.12f, 0.96f), 0f, 0f, 1f, 1f, false);
            Outline o = bg.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.35f, 0.65f, 0.85f, 0.65f);
            o.effectDistance = new Vector2(2f, -2f);

            RectTransform fillAreaRect = new GameObject("Fill Area").AddComponent<RectTransform>();
            fillAreaRect.SetParent(rect, false);
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(3, 3);
            fillAreaRect.offsetMax = new Vector2(-3, -3);

            RectTransform fillRect = CreateImagePanel("Fill", fillAreaRect, fillColor ?? new Color(0.20f, 0.88f, 0.38f), 0f, 0f, 1f, 1f, false);
            slider.fillRect = fillRect;
            slider.handleRect = null;

            return slider;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
