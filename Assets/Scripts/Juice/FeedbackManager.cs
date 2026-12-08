using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Core.Events;

namespace NightCast.Juice
{
    /// <summary>
    /// Gestor de Game Feel y VFX 2D (100% UnityEngine.UI, Zero-Inspector, Fase 3):
    /// - Object Pooling pre-asignado para textos flotantes (10 slots) y salpicaduras (48 slots):
    ///   cero Instantiate y cero Destroy durante el bucle de juego.
    /// - Cana curvada parabolica multisegmento sin Outline x8 (reduccion 5x de vertices por frame).
    /// - Starlite luminoso con halo, barra de tension, lluvia, relampagos y Screen Shake.
    /// - Suscripcion limpia a EventBus en OnEnable/OnDisable/OnDestroy.
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        private const int RodSegmentCount = 8;
        private const int RainDropCount = 42;
        private const int FloatingTextPoolSize = 10;
        private const int SplashPoolSize = 48;

        private RectTransform _tensionBarRect;
        private Image _tensionFillImage;
        private Vector2 _tensionBarOriginalPos;

        private RectTransform _fishingScreen;
        private RectTransform _vfxRoot;
        private RectTransform _shakeTarget;
        private Vector2 _shakeBasePos;
        private float _shakeTime;
        private float _shakeMagnitude;

        private Font _defaultFont;

        // EventBus bindings
        private EventBinding<ScreenShakeEvent> _shakeBinding;
        private EventBinding<LightningFlashEvent> _lightningBinding;
        private EventBinding<RainStateChangedEvent> _rainBinding;
        private bool _eventsRegistered;

        // Starlite con halo luminoso
        private RectTransform _starliteRoot;
        private Image _starliteGlow;
        private Image _starliteCore;

        // Cana curvada multisegmento (8 segmentos)
        private readonly RectTransform[] _rodSegments = new RectTransform[RodSegmentCount];
        private readonly Image[] _rodSegmentImages = new Image[RodSegmentCount];
        private Vector2 _currentRodTipLocal;
        public Vector2 CurrentRodTipLocal => _currentRodTipLocal;

        // Efectos climaticos
        private Image _nightTintOverlay;
        private Image _lightningOverlay;
        private float _lightningAlpha;
        private RectTransform _rainContainer;
        private readonly List<RectTransform> _rainDrops = new List<RectTransform>(RainDropCount);
        private bool _rainEnabled;

        // Pool fijo de textos flotantes (0 allocations en runtime)
        private sealed class FloatingTextSlot
        {
            public RectTransform Rect;
            public Text Text;
            public float LifeTime;
            public float MaxLife;
            public float RiseSpeed;
            public Color BaseColor;
            public bool Active;
        }
        private readonly FloatingTextSlot[] _floatingTextPool = new FloatingTextSlot[FloatingTextPoolSize];
        private int _floatingTextCursor;

        // Pool fijo de particulas de salpicadura (0 allocations en runtime)
        private sealed class SplashSlot
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public Color BaseColor;
            public bool Active;
        }
        private readonly SplashSlot[] _splashPool = new SplashSlot[SplashPoolSize];
        private int _splashCursor;
        private bool _poolsBuilt;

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
            _tensionBarOriginalPos = tensionBar != null ? tensionBar.anchoredPosition : Vector2.zero;
            _fishingScreen = fishingScreen;
            _vfxRoot = vfxLayerParent != null ? vfxLayerParent : fishingScreen;
            _shakeTarget = fishingScreen;
            _shakeBasePos = fishingScreen != null ? fishingScreen.anchoredPosition : Vector2.zero;
            _defaultFont = font;

            if (rodLayerParent != null)
            {
                BuildCurvedRod(rodLayerParent);
                BuildStarlite(rodLayerParent);
            }
            if (weatherLayerParent != null)
            {
                BuildWeatherOverlays(weatherLayerParent);
            }
            if (_vfxRoot != null && !_poolsBuilt)
            {
                BuildVfxPools(_vfxRoot);
                _poolsBuilt = true;
            }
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

            var rainObj = new GameObject("RainLayer");
            _rainContainer = rainObj.AddComponent<RectTransform>();
            _rainContainer.SetParent(parent, false);
            _rainContainer.anchorMin = Vector2.zero;
            _rainContainer.anchorMax = Vector2.one;
            _rainContainer.offsetMin = Vector2.zero;
            _rainContainer.offsetMax = Vector2.zero;

            for (int i = 0; i < RainDropCount; i++)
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

        private void BuildVfxPools(RectTransform parent)
        {
            for (int i = 0; i < SplashPoolSize; i++)
            {
                var obj = new GameObject("SplashPool_" + i);
                var rect = obj.AddComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                var img = obj.AddComponent<Image>();
                img.raycastTarget = false;
                obj.SetActive(false);

                _splashPool[i] = new SplashSlot
                {
                    Rect = rect,
                    Img = img,
                    Active = false
                };
            }

            for (int i = 0; i < FloatingTextPoolSize; i++)
            {
                var obj = new GameObject("FloatingTextPool_" + i);
                var rect = obj.AddComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(1100f, 120f);

                var txt = obj.AddComponent<Text>();
                txt.font = _defaultFont;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.raycastTarget = false;

                var outline = obj.AddComponent<Outline>();
                outline.effectColor = Color.black;
                outline.effectDistance = new Vector2(3f, -3f);

                obj.SetActive(false);

                _floatingTextPool[i] = new FloatingTextSlot
                {
                    Rect = rect,
                    Text = txt,
                    Active = false
                };
            }
        }

        public void ClearTransientVfx()
        {
            for (int i = 0; i < _splashPool.Length; i++)
            {
                var sp = _splashPool[i];
                if (sp != null && sp.Active)
                {
                    sp.Active = false;
                    if (sp.Rect != null) sp.Rect.gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < _floatingTextPool.Length; i++)
            {
                var ft = _floatingTextPool[i];
                if (ft != null && ft.Active)
                {
                    ft.Active = false;
                    if (ft.Rect != null) ft.Rect.gameObject.SetActive(false);
                }
            }

            _shakeTime = 0f;
            _shakeMagnitude = 0f;
            if (_shakeTarget != null) _shakeTarget.anchoredPosition = _shakeBasePos;
            _lightningAlpha = 0f;
            if (_lightningOverlay != null) _lightningOverlay.color = new Color(0.88f, 0.94f, 1f, 0f);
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

        public void UpdateCurvedRod(Vector2 basePos, float length, float baseAngleDeg, float bendAmount, float jerkOffsetDeg)
        {
            float rad = (baseAngleDeg + jerkOffsetDeg) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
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
                if (_starliteRoot.gameObject.activeSelf != active)
                {
                    _starliteRoot.gameObject.SetActive(active);
                }
                if (active) _starliteRoot.anchoredPosition = _currentRodTipLocal;
            }
        }

        public void UpdateStarlite(bool isNibbling, bool isBiting)
        {
            if (_starliteRoot == null || !_starliteRoot.gameObject.activeInHierarchy || _starliteCore == null || _starliteGlow == null) return;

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

        public void UpdateNightCycleTint(float gameHours, bool isFullMoon)
        {
            if (_nightTintOverlay == null) return;
            if (gameHours >= 28.5f)
            {
                float t = Mathf.InverseLerp(28.5f, 30.0f, gameHours);
                _nightTintOverlay.color = new Color(1.0f, 0.55f, 0.30f, t * 0.24f);
            }
            else if (isFullMoon)
            {
                _nightTintOverlay.color = new Color(0.35f, 0.65f, 0.95f, 0.08f);
            }
            else
            {
                float mid = 1f - Mathf.Abs((gameHours - 25f) / 4f);
                _nightTintOverlay.color = new Color(0.02f, 0.04f, 0.12f, Mathf.Clamp01(mid) * 0.10f);
            }
        }

        public void SpawnSplashBurst(Vector2 pos, int count = 10, Color? tint = null)
        {
            if (!_poolsBuilt) return;
            Color col = tint ?? new Color(0.76f, 0.94f, 1f, 0.90f);
            int spawnCount = Mathf.Min(count, SplashPoolSize);

            for (int i = 0; i < spawnCount; i++)
            {
                SplashSlot slot = AcquireSplashSlot();
                if (slot == null || slot.Rect == null || slot.Img == null) break;

                float sz = Random.Range(6f, 13f);
                slot.Rect.anchoredPosition = pos + Random.insideUnitCircle * 10f;
                slot.Rect.sizeDelta = new Vector2(sz, sz);
                slot.BaseColor = col;
                slot.Img.color = col;
                slot.Velocity = new Vector2(Random.Range(-150f, 150f), Random.Range(110f, 290f));
                slot.Life = 0f;
                slot.MaxLife = Random.Range(0.45f, 0.85f);
                slot.Active = true;
                slot.Rect.gameObject.SetActive(true);
            }
        }

        public void SpawnFloatingText(string message, Color color, Vector2 startPos, int fontSize = 46, float duration = 2.3f)
        {
            if (!_poolsBuilt || string.IsNullOrEmpty(message)) return;

            FloatingTextSlot slot = AcquireFloatingTextSlot();
            if (slot == null || slot.Rect == null || slot.Text == null) return;

            slot.Rect.anchoredPosition = startPos;
            slot.Rect.localScale = Vector3.one * 1.35f;
            slot.Text.text = message;
            slot.Text.fontSize = fontSize;
            slot.BaseColor = color;
            slot.Text.color = color;
            slot.LifeTime = 0f;
            slot.MaxLife = Mathf.Max(0.2f, duration);
            slot.RiseSpeed = 52f;
            slot.Active = true;
            slot.Rect.gameObject.SetActive(true);
            slot.Rect.SetAsLastSibling();
        }

        private SplashSlot AcquireSplashSlot()
        {
            for (int i = 0; i < SplashPoolSize; i++)
            {
                int idx = (_splashCursor + i) % SplashPoolSize;
                if (!_splashPool[idx].Active)
                {
                    _splashCursor = (idx + 1) % SplashPoolSize;
                    return _splashPool[idx];
                }
            }
            SplashSlot recycled = _splashPool[_splashCursor];
            _splashCursor = (_splashCursor + 1) % SplashPoolSize;
            return recycled;
        }

        private FloatingTextSlot AcquireFloatingTextSlot()
        {
            for (int i = 0; i < FloatingTextPoolSize; i++)
            {
                int idx = (_floatingTextCursor + i) % FloatingTextPoolSize;
                if (!_floatingTextPool[idx].Active)
                {
                    _floatingTextCursor = (idx + 1) % FloatingTextPoolSize;
                    return _floatingTextPool[idx];
                }
            }
            FloatingTextSlot recycled = _floatingTextPool[_floatingTextCursor];
            _floatingTextCursor = (_floatingTextCursor + 1) % FloatingTextPoolSize;
            return recycled;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, FishingBalanceConfig.MaxDeltaTime);

            // Screen Shake
            if (_shakeTarget != null && _shakeTime > 0f)
            {
                _shakeTime -= dt;
                if (_shakeTime <= 0f)
                {
                    _shakeTime = 0f;
                    _shakeMagnitude = 0f;
                    _shakeTarget.anchoredPosition = _shakeBasePos;
                }
                else
                {
                    _shakeTarget.anchoredPosition = _shakeBasePos + Random.insideUnitCircle * _shakeMagnitude;
                }
            }

            // Rain
            if (_rainEnabled && _rainContainer != null && _rainContainer.gameObject.activeInHierarchy)
            {
                for (int i = 0; i < _rainDrops.Count; i++)
                {
                    var r = _rainDrops[i];
                    if (r == null) continue;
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

            if (!_poolsBuilt) return;

            // Pooled Floating Texts
            for (int i = 0; i < FloatingTextPoolSize; i++)
            {
                var ft = _floatingTextPool[i];
                if (!ft.Active) continue;

                ft.LifeTime += dt;
                if (ft.LifeTime >= ft.MaxLife)
                {
                    ft.Active = false;
                    if (ft.Rect != null) ft.Rect.gameObject.SetActive(false);
                }
                else if (ft.Rect != null && ft.Text != null)
                {
                    ft.Rect.anchoredPosition += Vector2.up * (ft.RiseSpeed * dt);
                    float punch = ft.LifeTime < 0.14f ? Mathf.Lerp(1.35f, 1.0f, ft.LifeTime / 0.14f) : 1.0f;
                    ft.Rect.localScale = Vector3.one * punch;
                    float alpha = ft.LifeTime > ft.MaxLife * 0.65f
                        ? Mathf.InverseLerp(ft.MaxLife, ft.MaxLife * 0.65f, ft.LifeTime)
                        : 1f;
                    Color c = ft.BaseColor;
                    ft.Text.color = new Color(c.r, c.g, c.b, alpha * c.a);
                }
            }

            // Pooled Splash Particles
            for (int i = 0; i < SplashPoolSize; i++)
            {
                var sp = _splashPool[i];
                if (!sp.Active) continue;

                sp.Life += dt;
                if (sp.Life >= sp.MaxLife)
                {
                    sp.Active = false;
                    if (sp.Rect != null) sp.Rect.gameObject.SetActive(false);
                }
                else if (sp.Rect != null && sp.Img != null)
                {
                    sp.Velocity.y -= 580f * dt;
                    sp.Rect.anchoredPosition += sp.Velocity * dt;
                    float alpha = 1f - (sp.Life / sp.MaxLife);
                    Color c = sp.BaseColor;
                    sp.Img.color = new Color(c.r, c.g, c.b, alpha * c.a);
                }
            }
        }
    }
}
