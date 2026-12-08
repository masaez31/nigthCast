using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core.Events;

namespace NightCast.Juice
{
    /// <summary>
    /// Gestor de Game Feel y VFX 2D (100% UnityEngine.UI, Zero-Inspector):
    /// - Barra de tension con temblor y parpadeo (verde/ambar/rojo + alerta de tentaculo Eging)
    /// - Starlite luminoso con halo y vibracion diferenciada (calma / toque / picada)
    /// - Cana curvada parabolica multisegmento (se dobla de verdad segun la tension!)
    /// - Textos flotantes con punch de escala
    /// - Particulas de salpicaduras de agua
    /// - Lluvia dinamica, relampagos y tinte del ciclo nocturno -> amanecer
    /// - Temblor de pantalla (Screen Shake)
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        private RectTransform _tensionBarRect;
        private Image _tensionFillImage;
        private Vector2 _tensionBarOriginalPos;

        private RectTransform _fishingScreen;
        private RectTransform _vfxRoot;
        private RectTransform _shakeTarget;
        private Vector2 _shakeBasePos;
        private float _shakeTime = 0f;
        private float _shakeMagnitude = 0f;

        private EventBinding<ScreenShakeEvent> _shakeBinding;
        private EventBinding<LightningFlashEvent> _lightningBinding;
        private EventBinding<RainStateChangedEvent> _rainBinding;
        private bool _eventsRegistered;

        private Font _defaultFont;

        // Starlite con halo luminoso
        private RectTransform _starliteRoot;
        private Image _starliteGlow;
        private Image _starliteCore;

        // Cana curvada multisegmento (8 segmentos)
        private const int RodSegmentCount = 8;
        private readonly RectTransform[] _rodSegments = new RectTransform[RodSegmentCount];
        private readonly Image[] _rodSegmentImages = new Image[RodSegmentCount];
        private Vector2 _currentRodTipLocal;
        public Vector2 CurrentRodTipLocal => _currentRodTipLocal;

        // Efectos climaticos
        private Image _nightTintOverlay;
        private Image _lightningOverlay;
        private float _lightningAlpha = 0f;
        private RectTransform _rainContainer;
        private readonly List<RectTransform> _rainDrops = new List<RectTransform>();
        private bool _rainEnabled = false;

        // Textos flotantes
        private class FloatingText
        {
            public RectTransform rect;
            public Text text;
            public float lifeTime;
            public float maxLife;
            public float riseSpeed;
        }
        private readonly List<FloatingText> _floatingTexts = new List<FloatingText>();

        // Particulas de salpicadura
        private class SplashParticle
        {
            public RectTransform rect;
            public Image img;
            public Vector2 velocity;
            public float life;
            public float maxLife;
        }
        private readonly List<SplashParticle> _splashes = new List<SplashParticle>();

        private void Awake()
        {
            _shakeBinding = new EventBinding<ScreenShakeEvent>(e => TriggerScreenShake(e.Duration, e.Magnitude));
            _lightningBinding = new EventBinding<LightningFlashEvent>(TriggerLightningFlash);
            _rainBinding = new EventBinding<RainStateChangedEvent>(e => SetRainActive(e.Active));
        }

        private void OnEnable()
        {
            if (_eventsRegistered || _shakeBinding == null) return;
            EventBus<ScreenShakeEvent>.Register(_shakeBinding);
            EventBus<LightningFlashEvent>.Register(_lightningBinding);
            EventBus<RainStateChangedEvent>.Register(_rainBinding);
            _eventsRegistered = true;
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        private void OnDestroy()
        {
            UnregisterEvents();
        }

        private void UnregisterEvents()
        {
            if (!_eventsRegistered) return;
            EventBus<ScreenShakeEvent>.Deregister(_shakeBinding);
            EventBus<LightningFlashEvent>.Deregister(_lightningBinding);
            EventBus<RainStateChangedEvent>.Deregister(_rainBinding);
            _eventsRegistered = false;
        }

        public void Init(
            RectTransform tensionBar,
            Image tensionFill,
            RectTransform fishingScreen,
            RectTransform rodLayerParent,
            RectTransform weatherLayerParent,
            Font font,
            RectTransform vfxLayerParent = null)
        {
            _tensionBarRect = tensionBar;
            _tensionFillImage = tensionFill;
            _tensionBarOriginalPos = tensionBar.anchoredPosition;
            _fishingScreen = fishingScreen;
            _vfxRoot = vfxLayerParent != null ? vfxLayerParent : fishingScreen;
            _shakeTarget = fishingScreen;
            _shakeBasePos = fishingScreen.anchoredPosition;
            _defaultFont = font;

            BuildCurvedRod(rodLayerParent);
            BuildStarlite(rodLayerParent);
            BuildWeatherOverlays(weatherLayerParent);
        }

        private void BuildCurvedRod(RectTransform parent)
        {
            for (int i = 0; i < RodSegmentCount; i++)
            {
                var segObj = new GameObject("RodSeg_" + i);
                var rect = segObj.AddComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0f, 0.5f);

                var img = segObj.AddComponent<Image>();
                img.raycastTarget = false;
                img.color = Color.Lerp(new Color(0.28f, 0.22f, 0.16f), new Color(0.18f, 0.26f, 0.34f), i / (float)(RodSegmentCount - 1));

                var outline = segObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.03f, 0.05f, 0.08f, 0.85f);
                outline.effectDistance = new Vector2(1f, -1f);

                _rodSegments[i] = rect;
                _rodSegmentImages[i] = img;
            }
        }

        private void BuildStarlite(RectTransform parent)
        {
            var root = new GameObject("StarliteRoot");
            _starliteRoot = root.AddComponent<RectTransform>();
            _starliteRoot.SetParent(parent, false);
            _starliteRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _starliteRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _starliteRoot.pivot = new Vector2(0.5f, 0.5f);
            _starliteRoot.sizeDelta = new Vector2(36f, 36f);

            var glowObj = new GameObject("Glow");
            var glowRect = glowObj.AddComponent<RectTransform>();
            glowRect.SetParent(_starliteRoot, false);
            glowRect.anchorMin = Vector2.zero;
            glowRect.anchorMax = Vector2.one;
            glowRect.offsetMin = Vector2.zero;
            glowRect.offsetMax = Vector2.zero;
            _starliteGlow = glowObj.AddComponent<Image>();
            _starliteGlow.color = new Color(0.15f, 1f, 0.45f, 0.30f);
            _starliteGlow.raycastTarget = false;

            var coreObj = new GameObject("Core");
            var coreRect = coreObj.AddComponent<RectTransform>();
            coreRect.SetParent(_starliteRoot, false);
            coreRect.anchorMin = new Vector2(0.5f, 0.5f);
            coreRect.anchorMax = new Vector2(0.5f, 0.5f);
            coreRect.sizeDelta = new Vector2(12f, 12f);
            _starliteCore = coreObj.AddComponent<Image>();
            _starliteCore.color = new Color(0.45f, 1f, 0.55f, 1f);
            _starliteCore.raycastTarget = false;

            _starliteRoot.gameObject.SetActive(false);
        }

        private void BuildWeatherOverlays(RectTransform parent)
        {
            // Tinte dinamico de ciclo nocturno (noche -> amanecer)
            var tintObj = new GameObject("NightCycleTint");
            var tintRect = tintObj.AddComponent<RectTransform>();
            tintRect.SetParent(parent, false);
            tintRect.anchorMin = Vector2.zero;
            tintRect.anchorMax = Vector2.one;
            tintRect.offsetMin = Vector2.zero;
            tintRect.offsetMax = Vector2.zero;
            _nightTintOverlay = tintObj.AddComponent<Image>();
            _nightTintOverlay.color = new Color(0f, 0f, 0f, 0f);
            _nightTintOverlay.raycastTarget = false;

            // Contenedor de lluvia
            var rainObj = new GameObject("RainLayer");
            _rainContainer = rainObj.AddComponent<RectTransform>();
            _rainContainer.SetParent(parent, false);
            _rainContainer.anchorMin = Vector2.zero;
            _rainContainer.anchorMax = Vector2.one;
            _rainContainer.offsetMin = Vector2.zero;
            _rainContainer.offsetMax = Vector2.zero;

            for (int i = 0; i < 42; i++)
            {
                var d = new GameObject("Rain_" + i);
                var r = d.AddComponent<RectTransform>();
                r.SetParent(_rainContainer, false);
                r.anchorMin = new Vector2(0.5f, 0.5f);
                r.anchorMax = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(2.5f, Random.Range(34f, 62f));
                r.anchoredPosition = new Vector2(Random.Range(-1000f, 1000f), Random.Range(-560f, 560f));
                r.localRotation = Quaternion.Euler(0f, 0f, -16f);
                var img = d.AddComponent<Image>();
                img.color = new Color(0.68f, 0.84f, 1f, Random.Range(0.22f, 0.45f));
                img.raycastTarget = false;
                _rainDrops.Add(r);
            }
            _rainContainer.gameObject.SetActive(false);

            // Flash de relampago
            var flashObj = new GameObject("LightningFlash");
            var flashRect = flashObj.AddComponent<RectTransform>();
            flashRect.SetParent(parent, false);
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;
            _lightningOverlay = flashObj.AddComponent<Image>();
            _lightningOverlay.color = new Color(0.85f, 0.93f, 1f, 0f);
            _lightningOverlay.raycastTarget = false;
        }

        public void SetRodStyleColor(Color buttColor, Color tipColor)
        {
            for (int i = 0; i < RodSegmentCount; i++)
            {
                if (_rodSegmentImages[i] != null)
                {
                    _rodSegmentImages[i].color = Color.Lerp(buttColor, tipColor, i / (float)(RodSegmentCount - 1));
                }
            }
        }

        /// <summary>
        /// Actualiza la cana curvada parabolica desde la base (manos del pescador) hasta la puntera.
        /// bendAmount: negativo = cargando atras, 0 = reposo, +0.1..+1.0 = combada por lucha/tension.
        /// </summary>
        public void UpdateCurvedRod(Vector2 basePos, float length, float baseAngleDeg, float bendAmount, float jerkOffsetDeg)
        {
            float rad = (baseAngleDeg + jerkOffsetDeg) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            // Normal perpendicular hacia abajo/izquierda (hacia el mar)
            Vector2 bendDir = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));

            Vector2 p0 = basePos;
            Vector2 p1 = basePos + dir * (length * 0.55f) + bendDir * (length * 0.10f * bendAmount);
            Vector2 p2 = basePos + dir * (length * (1.0f - 0.18f * Mathf.Abs(bendAmount))) + bendDir * (length * 0.52f * bendAmount);

            Vector2 prev = p0;
            for (int i = 0; i < RodSegmentCount; i++)
            {
                float t = (i + 1) / (float)RodSegmentCount;
                float inv = 1f - t;
                Vector2 next = (inv * inv) * p0 + (2f * inv * t) * p1 + (t * t) * p2;

                Vector2 segVec = next - prev;
                float segLen = segVec.magnitude + 1.5f;
                float segAngle = Mathf.Atan2(segVec.y, segVec.x) * Mathf.Rad2Deg;
                float thickness = Mathf.Lerp(9.5f, 3.2f, i / (float)(RodSegmentCount - 1));

                RectTransform sr = _rodSegments[i];
                if (sr != null)
                {
                    sr.anchoredPosition = prev;
                    sr.sizeDelta = new Vector2(segLen, thickness);
                    sr.localRotation = Quaternion.Euler(0f, 0f, segAngle);
                }
                prev = next;
            }
            _currentRodTipLocal = prev;

            if (_starliteRoot != null && _starliteRoot.gameObject.activeSelf)
            {
                _starliteRoot.anchoredPosition = _currentRodTipLocal;
            }
        }

        public void SetStarliteActive(bool active)
        {
            if (_starliteRoot != null)
            {
                _starliteRoot.gameObject.SetActive(active);
                if (active) _starliteRoot.anchoredPosition = _currentRodTipLocal;
            }
        }

        public void UpdateStarlite(bool isNibbling, bool isBiting)
        {
            if (_starliteRoot == null || !_starliteRoot.gameObject.activeInHierarchy) return;

            if (isBiting)
            {
                _starliteRoot.anchoredPosition = _currentRodTipLocal + new Vector2(Random.Range(-10f, 10f), Random.Range(-18f, 8f));
                float pulse = 1.4f + Mathf.PingPong(Time.time * 16f, 0.8f);
                _starliteRoot.localScale = Vector3.one * pulse;
                _starliteCore.color = new Color(1f, 0.92f, 0.25f, 1f);
                _starliteGlow.color = new Color(1f, 0.35f, 0.15f, 0.65f);
            }
            else if (isNibbling)
            {
                float twitch = Mathf.Sin(Time.time * 28f) * 6f;
                _starliteRoot.anchoredPosition = _currentRodTipLocal + new Vector2(twitch * 0.4f, twitch);
                _starliteRoot.localScale = Vector3.one * 1.2f;
                _starliteCore.color = new Color(0.65f, 1f, 0.35f, 1f);
                _starliteGlow.color = new Color(0.35f, 1f, 0.45f, 0.50f);
            }
            else
            {
                _starliteRoot.anchoredPosition = _currentRodTipLocal + new Vector2(0f, Mathf.Sin(Time.time * 2.5f) * 3f);
                float breathe = 0.95f + Mathf.Sin(Time.time * 3f) * 0.12f;
                _starliteRoot.localScale = Vector3.one * breathe;
                _starliteCore.color = new Color(0.45f, 1f, 0.55f, 1f);
                _starliteGlow.color = new Color(0.15f, 1f, 0.45f, 0.30f);
            }
        }

        public void UpdateTensionFeedback(float tensionPct, bool cephalopodWarning = false)
        {
            if (_tensionBarRect == null || _tensionFillImage == null) return;

            if (cephalopodWarning)
            {
                _tensionBarRect.anchoredPosition = _tensionBarOriginalPos + Random.insideUnitCircle * 7f;
                _tensionFillImage.color = Color.Lerp(new Color(0.85f, 0.25f, 1f), Color.red, Mathf.PingPong(Time.time * 14f, 1f));
                return;
            }

            if (tensionPct >= 0.80f)
            {
                float intensity = Mathf.Clamp((tensionPct - 0.80f) * 36f, 2f, 18f);
                _tensionBarRect.anchoredPosition = _tensionBarOriginalPos + Random.insideUnitCircle * intensity;
                _tensionFillImage.color = Color.Lerp(new Color(1f, 0.45f, 0f), Color.red, Mathf.PingPong(Time.time * 16f, 1f));
            }
            else
            {
                _tensionBarRect.anchoredPosition = _tensionBarOriginalPos;
                _tensionFillImage.color = tensionPct < 0.72f ? new Color(0.20f, 0.88f, 0.38f) : new Color(1f, 0.62f, 0.12f);
            }
        }

        public void ResetTensionFeedback()
        {
            if (_tensionBarRect != null) _tensionBarRect.anchoredPosition = _tensionBarOriginalPos;
            if (_tensionFillImage != null) _tensionFillImage.color = new Color(0.20f, 0.88f, 0.38f);
        }

        public void TriggerScreenShake(float duration, float magnitude)
        {
            _shakeTime = Mathf.Max(_shakeTime, duration);
            _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        }

        public void SetRainActive(bool active)
        {
            _rainEnabled = active;
            if (_rainContainer != null) _rainContainer.gameObject.SetActive(active);
        }

        public void TriggerLightningFlash()
        {
            _lightningAlpha = 0.78f;
            TriggerScreenShake(0.25f, 9f);
        }

        /// <summary>
        /// Tinte atmosferico sutil segun la hora nocturna (21:00 -> 06:00 AM).
        /// </summary>
        public void UpdateNightCycleTint(float gameHours, bool isFullMoon)
        {
            if (_nightTintOverlay == null) return;
            // gameHours va de 21.0 a 30.0 (06:00 AM)
            if (gameHours >= 28.5f)
            {
                // Pre-amanecer calido ambar/rosa entre 04:30 y 06:00 AM
                float t = Mathf.InverseLerp(28.5f, 30.0f, gameHours);
                _nightTintOverlay.color = new Color(1.0f, 0.55f, 0.30f, t * 0.24f);
            }
            else if (isFullMoon)
            {
                _nightTintOverlay.color = new Color(0.35f, 0.65f, 0.95f, 0.08f);
            }
            else
            {
                // Profundidad de medianoche sutil
                float mid = 1f - Mathf.Abs((gameHours - 25f) / 4f);
                _nightTintOverlay.color = new Color(0.02f, 0.04f, 0.12f, Mathf.Clamp01(mid) * 0.10f);
            }
        }

        public void SpawnSplashBurst(Vector2 pos, int count = 10, Color? tint = null)
        {
            RectTransform targetRoot = _vfxRoot != null ? _vfxRoot : _fishingScreen;
            if (targetRoot == null) return;
            Color col = tint ?? new Color(0.76f, 0.94f, 1f, 0.90f);
            for (int i = 0; i < count; i++)
            {
                var obj = new GameObject("SplashDrop");
                var rect = obj.AddComponent<RectTransform>();
                rect.SetParent(targetRoot, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = pos + Random.insideUnitCircle * 10f;
                float sz = Random.Range(6f, 13f);
                rect.sizeDelta = new Vector2(sz, sz);

                var img = obj.AddComponent<Image>();
                img.color = col;
                img.raycastTarget = false;

                _splashes.Add(new SplashParticle
                {
                    rect = rect,
                    img = img,
                    velocity = new Vector2(Random.Range(-150f, 150f), Random.Range(110f, 290f)),
                    life = 0f,
                    maxLife = Random.Range(0.45f, 0.85f)
                });
            }
        }

        public void SpawnFloatingText(string message, Color color, Vector2 startPos, int fontSize = 46, float duration = 2.3f)
        {
            RectTransform targetRoot = _vfxRoot != null ? _vfxRoot : _fishingScreen;
            if (targetRoot == null) return;
            GameObject obj = new GameObject("FloatingText");
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.SetParent(targetRoot, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = startPos;
            rect.sizeDelta = new Vector2(1100, 120);

            Text txt = obj.AddComponent<Text>();
            txt.text = message;
            txt.font = _defaultFont;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            Outline outline = obj.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3, -3);

            _floatingTexts.Add(new FloatingText
            {
                rect = rect,
                text = txt,
                lifeTime = 0f,
                maxLife = duration,
                riseSpeed = 52f
            });
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Screen Shake
            if (_shakeTarget != null)
            {
                if (_shakeTime > 0f)
                {
                    _shakeTime -= dt;
                    _shakeTarget.anchoredPosition = _shakeBasePos + Random.insideUnitCircle * _shakeMagnitude;
                    if (_shakeTime <= 0f)
                    {
                        _shakeTarget.anchoredPosition = _shakeBasePos;
                        _shakeMagnitude = 0f;
                    }
                }
            }

            // Rain
            if (_rainEnabled && _rainContainer != null && _rainContainer.gameObject.activeInHierarchy)
            {
                for (int i = 0; i < _rainDrops.Count; i++)
                {
                    var r = _rainDrops[i];
                    Vector2 p = r.anchoredPosition;
                    p.x -= 260f * dt;
                    p.y -= 920f * dt;
                    if (p.y < -590f)
                    {
                        p.y = 590f;
                        p.x = Random.Range(-880f, 1180f);
                    }
                    r.anchoredPosition = p;
                }
            }

            // Lightning fade
            if (_lightningAlpha > 0f && _lightningOverlay != null)
            {
                _lightningAlpha = Mathf.Max(0f, _lightningAlpha - dt * 2.6f);
                _lightningOverlay.color = new Color(0.88f, 0.94f, 1f, _lightningAlpha);
            }

            // Floating Texts
            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                var ft = _floatingTexts[i];
                ft.lifeTime += dt;
                if (ft.lifeTime >= ft.maxLife)
                {
                    if (ft.rect != null) Destroy(ft.rect.gameObject);
                    _floatingTexts.RemoveAt(i);
                }
                else if (ft.rect != null && ft.text != null)
                {
                    ft.rect.anchoredPosition += Vector2.up * ft.riseSpeed * dt;
                    float punch = ft.lifeTime < 0.14f ? Mathf.Lerp(1.35f, 1.0f, ft.lifeTime / 0.14f) : 1.0f;
                    ft.rect.localScale = Vector3.one * punch;
                    float alpha = ft.lifeTime > ft.maxLife * 0.65f
                        ? Mathf.InverseLerp(ft.maxLife, ft.maxLife * 0.65f, ft.lifeTime)
                        : 1f;
                    Color c = ft.text.color;
                    ft.text.color = new Color(c.r, c.g, c.b, alpha);
                }
            }

            // Splash Particles
            for (int i = _splashes.Count - 1; i >= 0; i--)
            {
                var sp = _splashes[i];
                sp.life += dt;
                if (sp.life >= sp.maxLife)
                {
                    if (sp.rect != null) Destroy(sp.rect.gameObject);
                    _splashes.RemoveAt(i);
                }
                else if (sp.rect != null && sp.img != null)
                {
                    sp.velocity.y -= 580f * dt;
                    sp.rect.anchoredPosition += sp.velocity * dt;
                    float alpha = 1f - (sp.life / sp.maxLife);
                    Color c = sp.img.color;
                    sp.img.color = new Color(c.r, c.g, c.b, alpha);
                }
            }
        }
    }
}
