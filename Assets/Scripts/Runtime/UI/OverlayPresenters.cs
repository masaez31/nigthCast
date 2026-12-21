using System;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Core.Events;

namespace NightCast.Runtime.UI
{
    /// <summary>
    /// Modal unificado de Pausa, Ajustes de Volumen (Musica / SFX-Voces) y Guia Rapida de Controles.
    /// 100% UnityEngine.UI, Zero-Inspector Wiring, reutilizable tanto en menus como durante la pesca.
    /// </summary>
    public sealed class PauseSettingsPresenter
    {
        private readonly Font _font;
        private readonly Action _onResumeOrClose;
        private readonly Action _onReturnToPortFromFishing;
        private readonly Action _onToggleMute;
        private readonly Action<float, float> _onVolumesChanged;

        public RectTransform Root { get; private set; }
        public bool IsOpen => Root != null && Root.gameObject.activeSelf;

        private Text _titleText;
        private Text _musicValText;
        private Text _sfxValText;
        private Slider _musicSlider;
        private Slider _sfxSlider;
        private Button _muteBtn;
        private Text _muteBtnText;
        private Button _primaryBtn;
        private Text _primaryBtnText;
        private Button _portBtn;
        private bool _suppressCallbacks;

        public PauseSettingsPresenter(
            Transform modalRoot,
            Font font,
            Action onResumeOrClose,
            Action onReturnToPortFromFishing,
            Action onToggleMute,
            Action<float, float> onVolumesChanged)
        {
            _font = font;
            _onResumeOrClose = onResumeOrClose;
            _onReturnToPortFromFishing = onReturnToPortFromFishing;
            _onToggleMute = onToggleMute;
            _onVolumesChanged = onVolumesChanged;
            Build(modalRoot);
        }

        private void Build(Transform modalRoot)
        {
            Root = UIHelper.CreatePanel("PauseSettingsOverlay", modalRoot);
            Root.gameObject.AddComponent<Image>().color = new Color(0.01f, 0.03f, 0.08f, 0.84f);

            RectTransform box = UIHelper.CreateHudBg("PauseBox", Root, 0.5f, 0.5f, Vector2.zero, new Vector2(1240, 740),
                new Color(0.04f, 0.08f, 0.16f, 0.98f), new Color(0.42f, 0.88f, 1f, 0.90f));

            _titleText = UIHelper.CreateText("PTitle", box, "PAUSA — AJUSTES Y CONTROLES", _font, 44,
                new Vector2(0, 305), new Vector2(1140, 62), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _titleText.color = new Color(0.92f, 0.98f, 1f);
            UIHelper.AddOutline(_titleText, Color.black, 3f);

            // --- COLUMNA IZQUIERDA: AUDIO ---
            RectTransform audioBox = UIHelper.CreateHudBg("AudioBox", box, 0.5f, 0.5f, new Vector2(-305, 35), new Vector2(540, 420),
                new Color(0.03f, 0.06f, 0.13f, 0.95f), new Color(0.35f, 0.72f, 0.95f, 0.65f));

            UIHelper.CreateText("AudioHdr", audioBox, "AUDIO", _font, 28,
                new Vector2(0, 170), new Vector2(480, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(0.55f, 0.92f, 1f);

            _musicValText = UIHelper.CreateText("MusicLbl", audioBox, "Música y Ambiente: 100%", _font, 22,
                new Vector2(0, 98), new Vector2(460, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _musicSlider = CreateInteractiveSlider("MusicSlider", audioBox, new Vector2(0, 52), new Vector2(460, 28), new Color(0.32f, 0.86f, 1f));
            _musicSlider.onValueChanged.AddListener(OnSliderChanged);

            _sfxValText = UIHelper.CreateText("SfxLbl", audioBox, "Efectos, Carraca y Voces: 100%", _font, 22,
                new Vector2(0, -18), new Vector2(460, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _sfxSlider = CreateInteractiveSlider("SfxSlider", audioBox, new Vector2(0, -64), new Vector2(460, 28), new Color(1f, 0.78f, 0.28f));
            _sfxSlider.onValueChanged.AddListener(OnSliderChanged);

            _muteBtn = UIHelper.CreateButton("PauseMuteBtn", audioBox, "Audio General: ACTIVADO", _font,
                new Vector2(0, -148), new Vector2(360, 56), new Vector2(0.5f, 0.5f), 21);
            _muteBtnText = _muteBtn.GetComponentInChildren<Text>();
            _muteBtn.onClick.AddListener(() => _onToggleMute?.Invoke());
            UIHelper.StyleButton(_muteBtn, new Color(0.10f, 0.26f, 0.40f), new Color(0.45f, 0.90f, 1f));

            // --- COLUMNA DERECHA: GUIA DE CONTROLES ---
            RectTransform ctrlBox = UIHelper.CreateHudBg("CtrlBox", box, 0.5f, 0.5f, new Vector2(305, 35), new Vector2(540, 420),
                new Color(0.03f, 0.06f, 0.13f, 0.95f), new Color(1f, 0.78f, 0.32f, 0.65f));

            UIHelper.CreateText("CtrlHdr", ctrlBox, "CONTROLES", _font, 28,
                new Vector2(0, 170), new Vector2(480, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true).color = new Color(1f, 0.86f, 0.40f);

            const string controlsBody =
                "• Lanzar / Recoger:  Clic Izquierdo (mantener)\n" +
                "• Clavar anzuelo:  [ESPACIO] o tirón ratón arriba\n" +
                "• Ajustar freno:  Rueda ratón, [W]/[S] o [-] [+]\n" +
                "• Tirón rítmico (N2-N3):  [E] o [Clic Izq.] (Eging)\n" +
                "• Mover / Contrapesar Kayak (N4):  [A]/[D] o [◄]/[►]\n" +
                "• Cortar sedal (seguro):  [Clic Der.] + [C] o x2 clic\n" +
                "• Pausa / Volver:  [ESC]\n\n" +
                "Consejo: Mantén la tensión en verde (<75%) para\n" +
                "agotar al pez sin desgastar tu caña ni partir hilo.";

            Text ctrlText = UIHelper.CreateText("CtrlBody", ctrlBox, controlsBody, _font, 19,
                new Vector2(0, -24), new Vector2(495, 330), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            ctrlText.color = new Color(0.90f, 0.96f, 1f);

            // --- BOTONES INFERIORES ---
            _primaryBtn = UIHelper.CreateButton("ResumeBtn", box, "REANUDAR [ESC]", _font,
                new Vector2(-210, -280), new Vector2(360, 68), new Vector2(0.5f, 0.5f), 24);
            _primaryBtnText = _primaryBtn.GetComponentInChildren<Text>();
            _primaryBtn.onClick.AddListener(() => _onResumeOrClose?.Invoke());
            UIHelper.StyleButton(_primaryBtn, new Color(0.12f, 0.40f, 0.56f), new Color(0.45f, 0.95f, 1f));

            _portBtn = UIHelper.CreateButton("PausePortBtn", box, "TERMINAR NOCHE / PUERTO", _font,
                new Vector2(210, -280), new Vector2(380, 68), new Vector2(0.5f, 0.5f), 22);
            _portBtn.onClick.AddListener(() => _onReturnToPortFromFishing?.Invoke());
            UIHelper.StyleButton(_portBtn, new Color(0.32f, 0.16f, 0.10f), new Color(1f, 0.65f, 0.35f));

            Root.gameObject.SetActive(false);
        }

        private static Slider CreateInteractiveSlider(string name, Transform parent, Vector2 pos, Vector2 size, Color fillColor)
        {
            Slider slider = UIHelper.CreateSlider(name, parent, pos, size, fillColor);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.interactable = true;
            slider.transition = Selectable.Transition.ColorTint;

            GameObject handleArea = new GameObject("Handle Slide Area");
            RectTransform haRect = handleArea.AddComponent<RectTransform>();
            haRect.SetParent(slider.transform, false);
            haRect.anchorMin = Vector2.zero;
            haRect.anchorMax = Vector2.one;
            haRect.offsetMin = new Vector2(10f, 0f);
            haRect.offsetMax = new Vector2(-10f, 0f);

            RectTransform handleRect = UIHelper.CreateCenteredSprite("Handle", haRect, UIHelper.GetCircleSprite(), new Vector2(30f, 30f), new Vector2(0.5f, 0.5f), Color.white);
            if (handleRect.TryGetComponent(out Image handleImg))
            {
                handleImg.color = Color.white;
                handleImg.raycastTarget = true;
            }
            slider.handleRect = handleRect;
            slider.targetGraphic = handleRect.GetComponent<Image>();
            return slider;
        }

        public void Open(PlayerState player, bool inFishing)
        {
            if (player == null) return;
            _suppressCallbacks = true;
            _musicSlider.value = Mathf.Clamp01(player.musicVolume);
            _sfxSlider.value = Mathf.Clamp01(player.sfxVolume);
            _suppressCallbacks = false;

            UpdateLabels(player.musicVolume, player.sfxVolume);
            UpdateMuteState(player.audioMuted);

            _titleText.text = inFishing ? "PAUSA — NOCHE EN CURSO" : "AJUSTES Y CONTROLES";
            _primaryBtnText.text = inFishing ? "REANUDAR [ESC]" : "CERRAR [ESC]";

            _portBtn.gameObject.SetActive(inFishing);
            if (_primaryBtn.TryGetComponent(out RectTransform pRect))
            {
                pRect.anchoredPosition = inFishing ? new Vector2(-210f, -280f) : new Vector2(0f, -280f);
            }

            Root.SetAsLastSibling();
            Root.gameObject.SetActive(true);
        }

        public void Close()
        {
            if (Root != null) Root.gameObject.SetActive(false);
        }

        public void UpdateMuteState(bool audioMuted)
        {
            if (_muteBtnText != null)
            {
                _muteBtnText.text = audioMuted ? "Audio General: SILENCIADO" : "Audio General: ACTIVADO";
            }
            UIHelper.StyleButton(_muteBtn,
                audioMuted ? new Color(0.36f, 0.12f, 0.14f) : new Color(0.10f, 0.26f, 0.40f),
                audioMuted ? new Color(1f, 0.45f, 0.45f) : new Color(0.45f, 0.90f, 1f));
        }

        private void OnSliderChanged(float _)
        {
            if (_suppressCallbacks) return;
            float m = _musicSlider.value;
            float s = _sfxSlider.value;
            UpdateLabels(m, s);
            _onVolumesChanged?.Invoke(m, s);
        }

        private void UpdateLabels(float musicVol, float sfxVol)
        {
            if (_musicValText != null) _musicValText.text = $"Música y Ambiente: {Mathf.RoundToInt(musicVol * 100f)}%";
            if (_sfxValText != null) _sfxValText.text = $"Efectos, Carraca y Voces: {Mathf.RoundToInt(sfxVol * 100f)}%";
        }
    }

    /// <summary>
    /// Tarjeta visual de trofeo tras capturar un pez (muestra sprite real, peso, premio y medalla).
    /// No bloquea el juego y se recicla in-place con 0 allocations por frame.
    /// </summary>
    public sealed class CatchPopupPresenter
    {
        private readonly RectTransform _root;
        private readonly CanvasGroup _canvasGroup;
        private readonly Image _borderImg;
        private readonly Outline _outline;
        private readonly Image _fishIcon;
        private readonly Text _badgeText;
        private readonly Text _nameText;
        private readonly Text _statsText;

        private float _timer;
        private float _duration;
        private bool _active;

        public CatchPopupPresenter(Transform hudRoot, Font font)
        {
            _root = UIHelper.CreateHudBg("CatchTrophyPopup", hudRoot, 0.5f, 0.5f, new Vector2(0f, -155f), new Vector2(640f, 178f),
                new Color(0.03f, 0.08f, 0.16f, 0.94f), new Color(0.40f, 0.95f, 0.72f, 0.95f), raycast: false);
            _root.TryGetComponent(out _borderImg);
            _root.TryGetComponent(out _outline);
            _canvasGroup = _root.gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;

            RectTransform iconRect = UIHelper.CreateCenteredSprite("CatchIcon", _root, null, new Vector2(180f, 126f), new Vector2(0.5f, 0.5f));
            iconRect.anchoredPosition = new Vector2(-210f, 0f);
            iconRect.TryGetComponent(out _fishIcon);

            _badgeText = UIHelper.CreateText("CatchBadge", _root, "CAPTURA REGISTRADA", font, 19,
                new Vector2(95f, 54f), new Vector2(400f, 28f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _badgeText.color = new Color(1f, 0.88f, 0.35f);

            _nameText = UIHelper.CreateText("CatchName", _root, "", font, 30,
                new Vector2(95f, 12f), new Vector2(400f, 40f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _nameText.color = Color.white;
            UIHelper.AddOutline(_nameText, Color.black, 2f);

            _statsText = UIHelper.CreateText("CatchStats", _root, "", font, 21,
                new Vector2(95f, -40f), new Vector2(400f, 56f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _statsText.color = new Color(0.55f, 1f, 0.75f);

            _root.gameObject.SetActive(false);
        }

        public void Show(FishSpecies species, float weight, CaptureRewardResult reward, float streakMultiplier)
        {
            if (_fishIcon != null)
            {
                _fishIcon.sprite = UIHelper.LoadSprite(species.spriteName, true);
                _fishIcon.preserveAspect = true;
                _fishIcon.color = Color.white;
            }

            bool isBoss = species.esJefe;
            if (_outline != null)
            {
                _outline.effectColor = isBoss
                    ? new Color(1f, 0.82f, 0.25f)
                    : (reward.isNewSpecies ? new Color(0.40f, 0.95f, 1f) : new Color(0.35f, 0.95f, 0.65f));
            }
            if (_borderImg != null)
            {
                _borderImg.color = isBoss
                    ? new Color(0.14f, 0.09f, 0.03f, 0.95f)
                    : new Color(0.03f, 0.08f, 0.16f, 0.94f);
            }

            if (isBoss)
                _badgeText.text = "★ ¡REY DE LA NOCHE CAPTURADO! ★";
            else if (reward.isNewSpecies)
                _badgeText.text = "★ ¡NUEVA ESPECIE EN EL CUADERNO!";
            else if (reward.isNewRecord)
                _badgeText.text = "★ ¡NUEVO RÉCORD PERSONAL DE PESO!";
            else
                _badgeText.text = "CAPTURA COMPLETADA";

            _nameText.text = species.nombre.ToUpperInvariant();
            _statsText.text = $"Peso: {weight:F2} kg   •   +€{reward.moneyEarned}   (Racha x{streakMultiplier:F1})\nReputación: +{reward.reputationEarned} XP";

            _duration = isBoss ? 3.2f : 2.3f;
            _timer = 0f;
            _active = true;
            _canvasGroup.alpha = 1f;
            _root.localScale = Vector3.one * 1.12f;
            _root.gameObject.SetActive(true);
        }

        public void Hide()
        {
            _active = false;
            if (_root != null) _root.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (!_active) return;
            _timer += dt;
            if (_timer >= _duration)
            {
                Hide();
                return;
            }

            if (_timer < 0.16f)
            {
                float s = Mathf.Lerp(1.12f, 1.0f, _timer / 0.16f);
                _root.localScale = Vector3.one * s;
            }
            else
            {
                _root.localScale = Vector3.one;
            }

            float fadeStart = _duration * 0.72f;
            _canvasGroup.alpha = _timer > fadeStart
                ? Mathf.InverseLerp(_duration, fadeStart, _timer)
                : 1f;
        }
    }
}
