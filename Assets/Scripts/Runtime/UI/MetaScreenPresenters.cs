using System;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;
using NightCast.Core.Config;
using NightCast.Core.Events;

namespace NightCast.Runtime.UI
{
    /// <summary>
    /// Tarjeta reutilizable in-place para listas del Garaje y la Lonja.
    /// Elimina por completo UIHelper.ClearChildren() y Destroy/Instantiate en cada clic.
    /// </summary>
    internal sealed class ReusableItemCard
    {
        public readonly RectTransform Root;
        private readonly Image _bgImage;
        private readonly Outline _borderOutline;
        private readonly RectTransform _iconRect;
        private readonly Image _iconImage;
        private readonly Text _nameText;
        private readonly Text _statsText;
        private readonly Text _descText;
        private readonly Button _actionBtn;
        private readonly RectTransform _actionBtnRect;
        private readonly Image _actionBtnImage;
        private readonly Outline _actionBtnOutline;
        private readonly Text _actionBtnText;
        private readonly float _cardWidth;
        private readonly float _iconX;
        private readonly float _textX;
        private readonly float _textW;
        private readonly float _btnX;
        private readonly float _btnW;
        private Action _currentClick;

        public ReusableItemCard(
            string name,
            Transform parent,
            Font font,
            float cardWidth,
            float iconX,
            float textX,
            float textW,
            float btnX,
            float btnW)
        {
            _cardWidth = cardWidth;
            _iconX = iconX;
            _textX = textX;
            _textW = textW;
            _btnX = btnX;
            _btnW = btnW;

            Root = UIHelper.CreateHudBg(name, parent, 0.5f, 0.5f, Vector2.zero, new Vector2(cardWidth, 132f),
                new Color(0.06f, 0.10f, 0.19f, 0.94f), new Color(0.35f, 0.65f, 0.90f));
            _bgImage = Root.GetComponent<Image>();
            _borderOutline = Root.GetComponent<Outline>();

            _iconRect = UIHelper.CreateCenteredSprite("Icon", Root, null, new Vector2(130f, 108f), new Vector2(0.5f, 0.5f), new Color(0.22f, 0.32f, 0.44f));
            _iconRect.anchoredPosition = new Vector2(iconX, 0f);
            _iconImage = _iconRect.GetComponent<Image>();

            _nameText = UIHelper.CreateText("Name", Root, "", font, 25, new Vector2(textX, 34f), new Vector2(textW, 34f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _statsText = UIHelper.CreateText("Stats", Root, "", font, 18, new Vector2(textX, 0f), new Vector2(textW, 28f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _statsText.color = new Color(1f, 0.88f, 0.45f);
            _descText = UIHelper.CreateText("Desc", Root, "", font, 17, new Vector2(textX, -34f), new Vector2(textW, 34f), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _descText.color = new Color(0.76f, 0.86f, 0.95f);

            _actionBtn = UIHelper.CreateButton("ActionBtn", Root, "", font, new Vector2(btnX, 0f), new Vector2(btnW, 60f), new Vector2(0.5f, 0.5f), 20);
            _actionBtn.TryGetComponent(out _actionBtnRect);
            _actionBtn.TryGetComponent(out _actionBtnImage);
            _actionBtnText = _actionBtn.GetComponentInChildren<Text>();
            UIHelper.StyleButton(_actionBtn, new Color(0.14f, 0.34f, 0.54f), new Color(0.45f, 0.88f, 1f));
            _actionBtn.TryGetComponent(out _actionBtnOutline);
            _actionBtn.onClick.AddListener(HandleClick);

            Root.gameObject.SetActive(false);
        }

        private void HandleClick()
        {
            _currentClick?.Invoke();
        }

        public void SetVisible(bool visible)
        {
            Root.gameObject.SetActive(visible);
        }

        public void Bind(
            float posY,
            float cardHeight,
            string title,
            string stats,
            string desc,
            Sprite sprite,
            Color iconTint,
            Color bgColor,
            Color borderColor,
            Color titleColor,
            string buttonLabel,
            bool buttonInteractable,
            Color buttonBg,
            Color buttonBorder,
            float buttonHeight,
            Action onClick)
        {
            Root.gameObject.SetActive(true);
            Root.anchoredPosition = new Vector2(0f, posY);
            Root.sizeDelta = new Vector2(_cardWidth, cardHeight);

            _bgImage.color = bgColor;
            if (_borderOutline != null) _borderOutline.effectColor = borderColor;

            _iconRect.anchoredPosition = new Vector2(_iconX, 0f);
            _iconRect.sizeDelta = new Vector2(130f, cardHeight - 20f);
            _iconImage.sprite = sprite;
            _iconImage.preserveAspect = true;
            _iconImage.color = sprite != null ? iconTint : new Color(0.22f, 0.32f, 0.44f, 0.85f);

            _nameText.rectTransform.anchoredPosition = new Vector2(_textX, cardHeight * 0.27f);
            _nameText.text = title;
            _nameText.color = titleColor;

            _statsText.rectTransform.anchoredPosition = new Vector2(_textX, 0f);
            _statsText.text = stats;

            _descText.rectTransform.anchoredPosition = new Vector2(_textX, -cardHeight * 0.28f);
            _descText.text = desc;

            if (_actionBtnRect != null)
            {
                _actionBtnRect.anchoredPosition = new Vector2(_btnX, 0f);
                _actionBtnRect.sizeDelta = new Vector2(_btnW, buttonHeight);
            }
            _actionBtn.interactable = buttonInteractable;
            if (_actionBtnText != null) _actionBtnText.text = buttonLabel;
            if (_actionBtnImage != null) _actionBtnImage.color = buttonBg;
            if (_actionBtnOutline != null) _actionBtnOutline.effectColor = buttonBorder;
            _currentClick = buttonInteractable ? onClick : null;
        }
    }

    /// <summary>
    /// Presenter del Garaje de Aparejos con pool fijo de 5 tarjetas reutilizables (0 Destroy en clics).
    /// </summary>
    public sealed class GaragePresenter
    {
        private const int MaxCardSlots = 5;

        private readonly Font _font;
        private readonly EconomyService _economyService;
        private readonly ReusableItemCard[] _cards = new ReusableItemCard[MaxCardSlots];
        private readonly Button[] _tabBtns = new Button[4];

        public RectTransform Root { get; private set; }

        private Text _summaryText;
        private Text _statsText;
        private PlayerState _player;
        private int _activeTab;

        public GaragePresenter(Transform staticRoot, Font font, EconomyService economyService, Action onBackToPort)
        {
            _font = font;
            _economyService = economyService;
            Build(staticRoot, onBackToPort);
        }

        private void Build(Transform root, Action onBackToPort)
        {
            Root = UIHelper.CreatePanel("GarageScreen", root);
            UIHelper.SetBackgroundImage(Root, "Art/bg_puerto", new Color(0.04f, 0.07f, 0.14f));
            UIHelper.CreateImagePanel("GDim", Root, new Color(0.02f, 0.04f, 0.09f, 0.86f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("GTitle", Root, "GARAJE DE APAREJOS", _font, 52, new Vector2(0, 470), new Vector2(900, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            RectTransform leftCard = UIHelper.CreateHudBg("GLeft", Root, 0.5f, 0.5f, new Vector2(-590, -10), new Vector2(560, 760),
                new Color(0.04f, 0.08f, 0.16f, 0.94f), new Color(0.35f, 0.78f, 1f, 0.75f));

            Sprite pescadorPortrait = UIHelper.LoadSprite("Art/pescador_portrait", true) ?? UIHelper.LoadSprite("Art/pescador", true);
            RectTransform pImg = UIHelper.CreateCenteredSprite("PescadorArt", leftCard, pescadorPortrait, new Vector2(220, 220), new Vector2(0.5f, 0.5f));
            pImg.anchoredPosition = new Vector2(0, 240);

            _summaryText = UIHelper.CreateText("GSummary", leftCard, "", _font, 22, new Vector2(0, -10), new Vector2(510, 250), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _summaryText.color = new Color(0.90f, 0.96f, 1f);

            _statsText = UIHelper.CreateText("GStats", leftCard, "", _font, 21, new Vector2(0, -255), new Vector2(510, 190), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _statsText.color = new Color(0.55f, 0.95f, 0.78f);

            RectTransform rightCard = UIHelper.CreateHudBg("GRight", Root, 0.5f, 0.5f, new Vector2(310, -10), new Vector2(1180, 760),
                new Color(0.03f, 0.06f, 0.13f, 0.94f), new Color(0.35f, 0.78f, 1f, 0.65f));

            string[] tabs = { "CAÑAS", "CARRETES", "LÍNEAS / SEDALES", "CEBOS Y SEÑUELOS" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button tb = UIHelper.CreateButton("GTab_" + i, rightCard, tabs[i], _font, new Vector2(-425 + i * 283, 330), new Vector2(266, 56), new Vector2(0.5f, 0.5f), 20);
                tb.onClick.AddListener(() => { _activeTab = idx; Refresh(_player); });
                _tabBtns[i] = tb;
            }

            RectTransform listContainer = UIHelper.CreatePanel("GList", rightCard);
            listContainer.anchorMin = new Vector2(0.03f, 0.04f);
            listContainer.anchorMax = new Vector2(0.97f, 0.85f);

            for (int i = 0; i < MaxCardSlots; i++)
            {
                _cards[i] = new ReusableItemCard("GCard_" + i, listContainer, _font, 1090f, -460f, -35f, 690f, 430f, 190f);
            }

            Button backBtn = UIHelper.CreateButton("GBack", Root, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 66), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(() => onBackToPort?.Invoke());
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        public void Refresh(PlayerState player)
        {
            if (player == null) return;
            _player = player;

            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool active = (i == _activeTab);
                UIHelper.StyleButton(_tabBtns[i],
                    active ? new Color(0.14f, 0.42f, 0.60f) : new Color(0.08f, 0.14f, 0.24f),
                    active ? new Color(0.50f, 0.95f, 1f) : new Color(0.30f, 0.50f, 0.70f));
            }

            EquippedLoadout loadout = player.GetEquippedLoadout();
            int durPct = Mathf.RoundToInt(loadout.DurabilityRatio * 100f);

            _summaryText.text =
                $"APAREJO EQUIPADO\n" +
                $"• Caña: {loadout.Rod.nombre} ({durPct}%)\n" +
                $"• Carrete: {loadout.Reel.nombre}\n" +
                $"• Sedal: {loadout.Line.nombre}\n" +
                $"• Cebo: {loadout.Bait.nombre} ({player.GetBaitStock(loadout.Bait.id)} uds)\n\n" +
                $"Potencia Efectiva: {Mathf.RoundToInt(loadout.EffectivePower)}\n" +
                $"Elasticidad Total: {Mathf.RoundToInt(loadout.TotalElasticity)}\n" +
                $"Anti-roce Rocas: {Mathf.RoundToInt(loadout.Line.resistenciaRoce * 100f)}%";

            int repLvl = _economyService.GetReputationLevel(player);
            _statsText.text =
                $"ATRIBUTOS DEL PESCADOR\n" +
                $"• Rango: {_economyService.GetReputationTitle(player)} (Nv.{repLvl})\n" +
                $"• Experiencia: {player.reputacionXP} XP\n" +
                $"• Reflejos de Clavado: +{_economyService.GetHookReflexBonus(player) * 1000f:F0} ms\n" +
                $"• Estabilidad en Kayak: +{_economyService.GetKayakStabilityBonus(player) * 100f:F0}%";

            int used = 0;
            if (_activeTab == 0)
            {
                used = GameCatalog.Rods.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Rods[i];
                    bool owned = player.ownedRodIds.Contains(item.id);
                    bool equipped = player.equippedRodId == item.id;
                    float dur = player.GetRodDurability(item.id);
                    int pct = Mathf.RoundToInt((dur / Mathf.Max(1f, item.durabilidadMax)) * 100f);
                    string stats = $"Potencia: {item.accionPotencia} | Elast.: {item.elasticidad} | Dur.: {pct}% | Rep. comp.: €{item.costeReparacion} | Óptima: {item.modalidadOptima}";
                    BindGarageSlot(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, compact: false, () =>
                    {
                        player.equippedRodId = item.id;
                        OnEquippedChanged();
                    });
                }
            }
            else if (_activeTab == 1)
            {
                used = GameCatalog.Reels.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Reels[i];
                    bool owned = player.ownedReelIds.Contains(item.id);
                    bool equipped = player.equippedReelId == item.id;
                    string stats = $"Freno: x{item.frenoMaximoMult:F2} | Suavidad: +{item.suavidad} | Vel. Recogida: {item.velocidadRecogida:F1} m/s | Capacidad: {item.capacidadHilo}m";
                    BindGarageSlot(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, compact: false, () =>
                    {
                        player.equippedReelId = item.id;
                        OnEquippedChanged();
                    });
                }
            }
            else if (_activeTab == 2)
            {
                used = GameCatalog.Lines.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Lines[i];
                    bool owned = player.ownedLineIds.Contains(item.id);
                    bool equipped = player.equippedLineId == item.id;
                    string stats = $"Resistencia: x{item.resistenciaMult:F2} | Elast.: {(item.elasticidadBonus >= 0 ? "+" : "")}{item.elasticidadBonus} | Anti-roce: {Mathf.RoundToInt(item.resistenciaRoce * 100)}% | Picada: +{Mathf.RoundToInt(item.bonusPicada * 100)}%";
                    BindGarageSlot(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, compact: false, () =>
                    {
                        player.equippedLineId = item.id;
                        OnEquippedChanged();
                    });
                }
            }
            else
            {
                used = GameCatalog.Baits.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Baits[i];
                    int stock = player.GetBaitStock(item.id);
                    bool owned = stock > 0;
                    bool equipped = player.equippedBaitId == item.id;
                    string stats = $"En caja: {stock} uds | Modalidad: {item.modalidadCompatible} | {(item.esArtificial ? "Señuelo artificial (se pierde al cortar/partir)" : "Cebo natural (consumible por lance)")}";
                    BindGarageSlot(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, compact: true, () =>
                    {
                        player.equippedBaitId = item.id;
                        OnEquippedChanged();
                    });
                }
            }

            for (int i = used; i < MaxCardSlots; i++)
            {
                _cards[i].SetVisible(false);
            }
        }

        private void OnEquippedChanged()
        {
            EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.5f, 1.15f));
            EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
            Refresh(_player);
        }

        private void BindGarageSlot(int index, string title, string stats, string desc, string spritePath, bool owned, bool equipped, bool compact, Action onEquip)
        {
            float cardH = compact ? 112f : 138f;
            float spacing = compact ? 120f : 148f;
            float topY = 235f - index * spacing;

            Color bg = equipped
                ? new Color(0.08f, 0.24f, 0.34f, 0.96f)
                : (owned ? new Color(0.06f, 0.11f, 0.21f, 0.92f) : new Color(0.05f, 0.06f, 0.10f, 0.78f));
            Color border = equipped ? new Color(0.40f, 0.96f, 1f) : (owned ? new Color(0.30f, 0.55f, 0.78f) : new Color(0.25f, 0.28f, 0.36f));
            Color titleCol = equipped ? new Color(0.55f, 1f, 0.88f) : Color.white;
            Color iconTint = owned ? Color.white : new Color(0.35f, 0.35f, 0.35f, 0.7f);
            string btnLabel = equipped ? "EQUIPADO" : (owned ? "EQUIPAR" : "EN TIENDA");
            Color btnBg = equipped ? new Color(0.10f, 0.42f, 0.28f) : (owned ? new Color(0.14f, 0.34f, 0.54f) : new Color(0.18f, 0.18f, 0.22f));
            Color btnBorder = equipped ? new Color(0.4f, 1f, 0.65f) : (owned ? new Color(0.45f, 0.88f, 1f) : new Color(0.4f, 0.4f, 0.45f));

            _cards[index].Bind(topY, cardH, title, stats, desc, UIHelper.LoadSprite(spritePath, true), iconTint,
                bg, border, titleCol, btnLabel, owned && !equipped, btnBg, btnBorder, 56f, onEquip);
        }
    }

    /// <summary>
    /// Presenter de la Lonja y Tienda con pool fijo de 5 tarjetas reutilizables.
    /// </summary>
    public sealed class ShopPresenter
    {
        private const int MaxCardSlots = 5;

        private readonly Font _font;
        private readonly EconomyService _economyService;
        private readonly ReusableItemCard[] _cards = new ReusableItemCard[MaxCardSlots];
        private readonly Button[] _tabBtns = new Button[5];

        public RectTransform Root { get; private set; }

        private Text _moneyText;
        private Text _statusText;
        private Text _repairInfoText;
        private Text _repairBtnText;
        private Button _shopAidBtn;
        private PlayerState _player;
        private int _activeTab;

        public ShopPresenter(Transform staticRoot, Font font, EconomyService economyService, Action onBackToPort)
        {
            _font = font;
            _economyService = economyService;
            Build(staticRoot, onBackToPort);
        }

        private void Build(Transform root, Action onBackToPort)
        {
            Root = UIHelper.CreatePanel("ShopScreen", root);
            UIHelper.SetBackgroundImage(Root, "Art/bg_puerto", new Color(0.05f, 0.08f, 0.14f));
            UIHelper.CreateImagePanel("SDim", Root, new Color(0.02f, 0.04f, 0.09f, 0.86f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("STitle", Root, "LONJA Y TIENDA DE MATEO", _font, 52, new Vector2(0, 470), new Vector2(1000, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            RectTransform topCard = UIHelper.CreateHudBg("STop", Root, 0.5f, 0.5f, new Vector2(0, 365), new Vector2(1740, 108),
                new Color(0.05f, 0.09f, 0.17f, 0.95f), new Color(1f, 0.78f, 0.32f, 0.85f));

            Sprite mateoSp = UIHelper.LoadSprite("Art/mateo", true);
            RectTransform mIcon = UIHelper.CreateCenteredSprite("MateoShop", topCard, mateoSp, new Vector2(88, 94), new Vector2(0.5f, 0.5f));
            mIcon.anchoredPosition = new Vector2(-805, 0);

            _moneyText = UIHelper.CreateText("SMoney", topCard, "€65", _font, 38, new Vector2(-590, 16), new Vector2(280, 48), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _moneyText.color = new Color(1f, 0.88f, 0.30f);

            _statusText = UIHelper.CreateText("SStatus", topCard, "Bienvenido a la lonja. Aquí puedes reparar cañas y comprar equipo.", _font, 20, new Vector2(-210, -24), new Vector2(1040, 36), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _statusText.color = new Color(0.58f, 0.94f, 1f);

            _repairInfoText = UIHelper.CreateText("SRepInfo", topCard, "", _font, 21, new Vector2(215, 18), new Vector2(560, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight);
            _repairInfoText.color = Color.white;

            Button repairBtn = UIHelper.CreateButton("SRepBtn", topCard, "REPARAR CAÑA", _font, new Vector2(690, 0), new Vector2(310, 74), new Vector2(0.5f, 0.5f), 21);
            _repairBtnText = repairBtn.GetComponentInChildren<Text>();
            repairBtn.onClick.AddListener(OnRepairClicked);
            UIHelper.StyleButton(repairBtn, new Color(0.34f, 0.18f, 0.06f), new Color(1f, 0.74f, 0.28f));

            _shopAidBtn = UIHelper.CreateButton("SAidBtn", topCard, "AYUDA COFRADÍA\n(GRATIS)", _font, new Vector2(390, -18), new Vector2(235, 56), new Vector2(0.5f, 0.5f), 17);
            _shopAidBtn.onClick.AddListener(OnEmergencyAidClicked);
            UIHelper.StyleButton(_shopAidBtn, new Color(0.14f, 0.42f, 0.24f), new Color(0.45f, 1f, 0.65f));
            _shopAidBtn.gameObject.SetActive(false);

            RectTransform mainCard = UIHelper.CreateHudBg("SMain", Root, 0.5f, 0.5f, new Vector2(0, -65), new Vector2(1740, 710),
                new Color(0.03f, 0.06f, 0.13f, 0.94f), new Color(0.35f, 0.75f, 1f, 0.65f));

            string[] tabs = { "CEBOS Y SEÑUELOS", "CAÑAS", "CARRETES", "LÍNEAS / SEDALES", "LICENCIAS DE ZONA" };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                Button tb = UIHelper.CreateButton("STab_" + i, mainCard, tabs[i], _font, new Vector2(-676 + i * 338, 310), new Vector2(322, 54), new Vector2(0.5f, 0.5f), 20);
                tb.onClick.AddListener(() => { _activeTab = idx; Refresh(_player); });
                _tabBtns[i] = tb;
            }

            RectTransform listContainer = UIHelper.CreatePanel("SList", mainCard);
            listContainer.anchorMin = new Vector2(0.02f, 0.03f);
            listContainer.anchorMax = new Vector2(0.98f, 0.85f);

            for (int i = 0; i < MaxCardSlots; i++)
            {
                _cards[i] = new ReusableItemCard("SCard_" + i, listContainer, _font, 1630f, -720f, -115f, 1040f, 670f, 240f);
            }

            Button backBtn = UIHelper.CreateButton("SBack", Root, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -475), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(() => onBackToPort?.Invoke());
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        public void Open(PlayerState player)
        {
            _statusText.text = "Compra cebos, señuelos, equipo técnico o licencias para abrir nuevas zonas.";
            Refresh(player);
        }

        private void OnEmergencyAidClicked()
        {
            if (_player == null) return;
            if (_economyService.ApplyEmergencyAid(_player, out string msg))
            {
                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_catch_fanfare", 0.65f, 1.05f));
                _statusText.text = msg;
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                Refresh(_player);
            }
        }

        private void OnRepairClicked()
        {
            if (_player == null) return;
            if (_economyService.RepairEquippedRod(_player, out int paid))
            {
                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.8f, 1.0f));
                _statusText.text = $"¡Caña reparada al 100% por €{paid}! Lista para la noche.";
                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                Refresh(_player);
            }
            else
            {
                RodData rod = _player.GetEquippedRodWithDurability();
                int cost = _economyService.GetRepairCost(rod);
                _statusText.text = cost <= 0
                    ? "Tu caña equipada ya está al 100% de durabilidad."
                    : $"Dinero insuficiente para reparar (necesitas €{cost}).";
            }
        }

        public void Refresh(PlayerState player)
        {
            if (player == null) return;
            _player = player;

            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool active = (i == _activeTab);
                UIHelper.StyleButton(_tabBtns[i],
                    active ? new Color(0.28f, 0.20f, 0.06f) : new Color(0.08f, 0.14f, 0.24f),
                    active ? new Color(1f, 0.82f, 0.34f) : new Color(0.30f, 0.50f, 0.70f));
            }

            RodData rod = player.GetEquippedRodWithDurability();
            int durPct = Mathf.RoundToInt((rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax)) * 100f);
            int repCost = _economyService.GetRepairCost(rod);

            _moneyText.text = $"€{player.dinero}";
            _repairInfoText.text = $"Equipada: {rod.nombre} ({durPct}%)";
            _repairBtnText.text = repCost > 0 ? $"REPARAR CAÑA (€{repCost})" : "CAÑA AL 100%";

            if (_shopAidBtn != null)
            {
                bool needsAid = _economyService.NeedsEmergencyAid(player, out _);
                _shopAidBtn.gameObject.SetActive(needsAid);
            }

            int used = 0;
            if (_activeTab == 0)
            {
                used = GameCatalog.Baits.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Baits[i];
                    int stock = player.GetBaitStock(item.id);
                    string stats = $"Modalidad: {item.modalidadCompatible}  |  Pack: +{item.cantidadPack} uds  |  Tienes: {stock} uds";
                    BindShopSlot(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, false,
                        $"COMPRAR +{item.cantidadPack}\n(€{item.precio})", compact: true, () =>
                        {
                            if (_economyService.BuyBaitPack(player, item))
                            {
                                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.8f, 1.1f));
                                _statusText.text = $"Comprado y equipado: {item.nombre} (+{item.cantidadPack} uds) por €{item.precio}.";
                                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                                Refresh(player);
                            }
                            else _statusText.text = $"No tienes suficiente dinero (cuesta €{item.precio}).";
                        });
                }
            }
            else if (_activeTab == 1)
            {
                used = GameCatalog.Rods.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Rods[i];
                    bool owned = player.ownedRodIds.Contains(item.id);
                    string stats = $"Potencia: {item.accionPotencia} | Elast.: {item.elasticidad} | Dur.: {item.durabilidadMax} | Rep. completa: €{item.costeReparacion}";
                    BindShopSlot(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", compact: false, () =>
                        {
                            if (_economyService.BuyRod(player, item))
                            {
                                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.85f, 0.95f));
                                _statusText.text = $"¡Nueva caña adquirida y equipada: {item.nombre}!";
                                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                                Refresh(player);
                            }
                            else _statusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else if (_activeTab == 2)
            {
                used = GameCatalog.Reels.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Reels[i];
                    bool owned = player.ownedReelIds.Contains(item.id);
                    string stats = $"Freno: x{item.frenoMaximoMult:F2} | Suavidad: +{item.suavidad} | Vel.: {item.velocidadRecogida:F1} m/s | Hilo: {item.capacidadHilo}m";
                    BindShopSlot(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", compact: false, () =>
                        {
                            if (_economyService.BuyReel(player, item))
                            {
                                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.85f, 0.95f));
                                _statusText.text = $"¡Nuevo carrete adquirido y equipado: {item.nombre}!";
                                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                                Refresh(player);
                            }
                            else _statusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else if (_activeTab == 3)
            {
                used = GameCatalog.Lines.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Lines[i];
                    bool owned = player.ownedLineIds.Contains(item.id);
                    string stats = $"Resistencia: x{item.resistenciaMult:F2} | Anti-roce Rocas: {Mathf.RoundToInt(item.resistenciaRoce * 100)}% | Bonus Picada: +{Mathf.RoundToInt(item.bonusPicada * 100)}%";
                    BindShopSlot(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", compact: false, () =>
                        {
                            if (_economyService.BuyLine(player, item))
                            {
                                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_coin_shop", 0.85f, 0.95f));
                                _statusText.text = $"¡Nueva línea adquirida y equipada: {item.nombre}!";
                                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                                Refresh(player);
                            }
                            else _statusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else
            {
                used = GameCatalog.Licenses.Length;
                for (int i = 0; i < used; i++)
                {
                    var item = GameCatalog.Licenses[i];
                    bool owned = player.ownedLicenseIds.Contains(item.id);
                    bool kingDone = player.defeatedBossIds.Contains(item.reyRequeridoId);
                    string reqState = kingDone
                        ? $"✓ Rey previo derrotado ({item.reyRequeridoNombre})"
                        : $"✕ Aún debes derrotar a {item.reyRequeridoNombre} para acceder a la zona";
                    BindShopSlot(i, item.nombre, reqState, item.descripcion, "Art/bg_mapa", item.precio, owned,
                        owned ? "ADQUIRIDA" : $"COMPRAR\n(€{item.precio})", compact: false, () =>
                        {
                            if (_economyService.BuyLicense(player, item))
                            {
                                EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_catch_fanfare", 0.7f, 1.0f));
                                _statusText.text = $"¡Licencia comprada: {item.nombre}! Revisa el Mapa de la Costa.";
                                EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
                                Refresh(player);
                            }
                            else _statusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }

            for (int i = used; i < MaxCardSlots; i++)
            {
                _cards[i].SetVisible(false);
            }
        }

        private void BindShopSlot(int index, string title, string stats, string desc, string spritePath, int price, bool alreadyOwned, string btnText, bool compact, Action onBuy)
        {
            float cardH = compact ? 102f : 132f;
            float spacing = compact ? 109f : 142f;
            float topY = compact ? (220f - index * spacing) : (210f - index * spacing);

            bool canAfford = _player.dinero >= price;
            Color bg = alreadyOwned ? new Color(0.07f, 0.18f, 0.14f, 0.90f) : new Color(0.06f, 0.10f, 0.19f, 0.94f);
            Color border = alreadyOwned ? new Color(0.35f, 0.90f, 0.55f) : new Color(0.35f, 0.65f, 0.90f);
            Color titleCol = alreadyOwned ? new Color(0.55f, 1f, 0.72f) : Color.white;
            Color btnBg = alreadyOwned ? new Color(0.10f, 0.34f, 0.22f) : (canAfford ? new Color(0.14f, 0.38f, 0.54f) : new Color(0.28f, 0.14f, 0.16f));
            Color btnBorder = alreadyOwned ? new Color(0.4f, 1f, 0.65f) : (canAfford ? new Color(0.45f, 0.95f, 1f) : new Color(0.85f, 0.4f, 0.4f));

            _cards[index].Bind(topY, cardH, title, stats, desc, UIHelper.LoadSprite(spritePath, true), Color.white,
                bg, border, titleCol, btnText, !alreadyOwned, btnBg, btnBorder, cardH - 28f, onBuy);
        }
    }

    /// <summary>
    /// Presenter del Cuaderno de Capturas con rejilla fija de 14 celdas reutilizables.
    /// </summary>
    public sealed class JournalPresenter
    {
        private sealed class CellView
        {
            public Image BgImage;
            public Outline BorderOutline;
            public Image IconImage;
            public Text NameText;
            public Text SubText;
        }

        private readonly Font _font;
        private readonly CellView[] _cells;

        public RectTransform Root { get; private set; }

        private Text _progressText;
        private Text _detailTitle;
        private Text _detailBody;
        private Image _detailSprite;
        private PlayerState _player;

        public JournalPresenter(Transform staticRoot, Font font, Action onBackToPort)
        {
            _font = font;
            _cells = new CellView[GameCatalog.Species.Length];
            Build(staticRoot, onBackToPort);
        }

        private void Build(Transform root, Action onBackToPort)
        {
            Root = UIHelper.CreatePanel("JournalScreen", root);
            UIHelper.SetBackgroundImage(Root, "Art/bg_puerto", new Color(0.04f, 0.08f, 0.12f));
            UIHelper.CreateImagePanel("JDim", Root, new Color(0.02f, 0.04f, 0.08f, 0.88f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("JTitle", Root, "CUADERNO DE CAPTURAS — BESTIARIO COSTERO", _font, 48, new Vector2(0, 470), new Vector2(1300, 68), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            _progressText = UIHelper.CreateText("JProg", Root, "", _font, 24, new Vector2(0, 412), new Vector2(1200, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _progressText.color = new Color(0.48f, 0.96f, 0.78f);

            RectTransform gridCard = UIHelper.CreateHudBg("JGridCard", Root, 0.5f, 0.5f, new Vector2(-280, -25), new Vector2(1180, 740),
                new Color(0.03f, 0.06f, 0.12f, 0.94f), new Color(0.35f, 0.85f, 0.70f, 0.75f));
            RectTransform gridContainer = UIHelper.CreatePanel("JGrid", gridCard);

            const int cols = 5;
            const float cellW = 216f;
            const float cellH = 216f;
            const float startX = -456f;
            const float startY = 230f;

            for (int i = 0; i < GameCatalog.Species.Length; i++)
            {
                var sp = GameCatalog.Species[i];
                int r = i / cols;
                int c = i % cols;
                Vector2 pos = new Vector2(startX + c * 228f, startY - r * 232f);

                Button cellBtn = UIHelper.CreateButton("JCell_" + i, gridContainer, "", _font, pos, new Vector2(cellW, cellH), new Vector2(0.5f, 0.5f), 16);
                UIHelper.StyleButton(cellBtn, new Color(0.05f, 0.07f, 0.11f, 0.86f), new Color(0.22f, 0.28f, 0.36f));
                int capturedIdx = i;
                cellBtn.onClick.AddListener(() => SelectSpecies(capturedIdx));

                Sprite art = UIHelper.LoadSprite(sp.spriteName, true);
                RectTransform icon = UIHelper.CreateCenteredSprite("SpIcon", cellBtn.transform, art, new Vector2(150, 112), new Vector2(0.5f, 0.5f), new Color(0.2f, 0.3f, 0.4f));
                icon.anchoredPosition = new Vector2(0, 26);

                Text tLabel = UIHelper.CreateText("Name", cellBtn.transform, "???", _font, 17, new Vector2(0, -56), new Vector2(204, 42), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, sp.esJefe);
                tLabel.color = sp.esJefe ? new Color(1f, 0.86f, 0.35f) : Color.white;

                Text tSub = UIHelper.CreateText("Sub", cellBtn.transform, "", _font, 14, new Vector2(0, -88), new Vector2(204, 24), new Vector2(0.5f, 0.5f));
                tSub.color = new Color(0.68f, 0.85f, 0.95f);

                _cells[i] = new CellView
                {
                    BgImage = cellBtn.GetComponent<Image>(),
                    BorderOutline = cellBtn.GetComponent<Outline>(),
                    IconImage = icon.GetComponent<Image>(),
                    NameText = tLabel,
                    SubText = tSub
                };
            }

            RectTransform detailCard = UIHelper.CreateHudBg("JDetail", Root, 0.5f, 0.5f, new Vector2(615, -25), new Vector2(560, 740),
                new Color(0.04f, 0.08f, 0.16f, 0.96f), new Color(1f, 0.82f, 0.34f, 0.85f));

            RectTransform spObj = UIHelper.CreateCenteredSprite("JDetailArt", detailCard, null, new Vector2(360, 240), new Vector2(0.5f, 0.5f), Color.clear);
            spObj.anchoredPosition = new Vector2(0, 210);
            _detailSprite = spObj.GetComponent<Image>();

            _detailTitle = UIHelper.CreateText("JDTitle", detailCard, "Selecciona una especie", _font, 30, new Vector2(0, 48), new Vector2(510, 66), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _detailTitle.color = new Color(1f, 0.88f, 0.42f);

            _detailBody = UIHelper.CreateText("JDBody", detailCard, "", _font, 21, new Vector2(0, -165), new Vector2(500, 340), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _detailBody.color = new Color(0.88f, 0.95f, 1f);

            Button backBtn = UIHelper.CreateButton("JBack", Root, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(() => onBackToPort?.Invoke());
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        public void Refresh(PlayerState player)
        {
            if (player == null) return;
            _player = player;

            int discoveredCount = 0;
            int kingsDefeated = player.defeatedBossIds.Count;
            for (int i = 0; i < GameCatalog.Species.Length; i++)
            {
                var sp = GameCatalog.Species[i];
                var rec = player.GetOrCreateRecord(sp.id);
                if (rec.discovered) discoveredCount++;

                var cell = _cells[i];
                cell.BgImage.color = sp.esJefe
                    ? (rec.discovered ? new Color(0.24f, 0.16f, 0.06f, 0.96f) : new Color(0.14f, 0.08f, 0.08f, 0.90f))
                    : (rec.discovered ? new Color(0.06f, 0.14f, 0.24f, 0.94f) : new Color(0.05f, 0.07f, 0.11f, 0.86f));
                if (cell.BorderOutline != null)
                {
                    cell.BorderOutline.effectColor = sp.esJefe
                        ? new Color(1f, 0.78f, 0.25f)
                        : (rec.discovered ? new Color(0.35f, 0.85f, 0.95f) : new Color(0.22f, 0.28f, 0.36f));
                }
                cell.IconImage.color = rec.discovered ? Color.white : new Color(0.06f, 0.08f, 0.12f, 0.92f);
                cell.NameText.text = rec.discovered ? sp.nombre : (sp.esJefe ? "★ REY DESCONOCIDO" : "???");
                cell.SubText.text = rec.discovered ? $"Capturas: {rec.count} • {rec.maxWeight:F1}kg" : GameCatalog.GetLocationShortName(sp.location);
            }

            _progressText.text = $"Especies descubiertas: {discoveredCount} / {GameCatalog.Species.Length}   •   Reyes de la Noche derrotados: {kingsDefeated} / 4";
            SelectSpecies(0);
        }

        private void SelectSpecies(int idx)
        {
            if (_player == null) return;
            var sp = GameCatalog.Species[idx];
            var rec = _player.GetOrCreateRecord(sp.id);
            Sprite art = UIHelper.LoadSprite(sp.spriteName, true);
            _detailSprite.sprite = art;
            _detailSprite.preserveAspect = true;
            _detailSprite.color = rec.discovered ? Color.white : new Color(0.05f, 0.07f, 0.10f, 0.92f);

            BaitData prefBait = GameCatalog.GetBait(sp.ceboPreferidoId);
            if (rec.discovered)
            {
                _detailTitle.text = (sp.esJefe ? "★ " : "") + sp.nombre.ToUpperInvariant();
                _detailBody.text =
                    $"Hábitat: {GameCatalog.GetLocationTitle(sp.location)}\n" +
                    $"Cebo / Señuelo preferido: {prefBait.nombre}\n" +
                    $"Peso típico: {sp.pesoMin:F1} kg – {sp.pesoMax:F1} kg\n" +
                    $"Tu récord personal: {rec.maxWeight:F2} kg\n" +
                    $"Veces capturado: {rec.count}\n" +
                    $"Valor base: €{sp.precioBase}/kg\n\n" +
                    $"NOTAS DE LONJA:\n{sp.lore}";
            }
            else
            {
                _detailTitle.text = sp.esJefe ? "★ REY DE LA NOCHE SIN DESCUBRIR" : "ESPECIE SIN DESCUBRIR";
                _detailBody.text =
                    $"Hábitat: {GameCatalog.GetLocationTitle(sp.location)}\n" +
                    $"Modalidad recomendada: {sp.modalidad}\n" +
                    $"Pista de cebo: {prefBait.nombre}\n\n" +
                    "Sal a pescar en esta zona para descubrir y registrar este ejemplar en tu cuaderno.";
            }
        }
    }

    /// <summary>
    /// Presenter del Mapa de la Costa con 4 tarjetas fijas reutilizables.
    /// </summary>
    public sealed class CoastalMapPresenter
    {
        private sealed class ZoneCardView
        {
            public Image CardBg;
            public Outline CardBorder;
            public Image BossIcon;
            public Text BossLabel;
            public Text InfoText;
            public Button GoBtn;
            public Image GoBtnBg;
            public Outline GoBtnBorder;
            public Text GoBtnText;
        }

        private static readonly FishingLocation[] Locations =
        {
            FishingLocation.Playa,
            FishingLocation.Espigon,
            FishingLocation.Acantilados,
            FishingLocation.AltaMar
        };

        private static readonly Vector2[] CardPositions =
        {
            new Vector2(-650, 95),
            new Vector2(-220, -25),
            new Vector2(220, 95),
            new Vector2(650, -25)
        };

        private readonly Font _font;
        private readonly EconomyService _economyService;
        private readonly Action<FishingLocation> _onSelectLocation;
        private readonly ZoneCardView[] _zones = new ZoneCardView[4];

        public RectTransform Root { get; private set; }

        private Text _statusText;
        private Text _gearBannerText;
        private Text _demoToggleBtnText;
        private PlayerState _player;

        public CoastalMapPresenter(
            Transform staticRoot,
            Font font,
            EconomyService economyService,
            Action<FishingLocation> onSelectLocation,
            Action onBackToPort)
        {
            _font = font;
            _economyService = economyService;
            _onSelectLocation = onSelectLocation;
            Build(staticRoot, onBackToPort);
        }

        private void Build(Transform root, Action onBackToPort)
        {
            Root = UIHelper.CreatePanel("MapScreen", root);
            UIHelper.SetBackgroundImage(Root, "Art/bg_mapa", new Color(0.03f, 0.08f, 0.16f));
            UIHelper.CreateImagePanel("MDim", Root, new Color(0.01f, 0.03f, 0.08f, 0.42f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("MTitle", Root, "MAPA DE LA COSTA MEDITERRÁNEA", _font, 54, new Vector2(0, 470), new Vector2(1200, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            _gearBannerText = UIHelper.CreateText("MGear", Root, "", _font, 23, new Vector2(0, 412), new Vector2(1600, 42), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _gearBannerText.color = new Color(0.75f, 0.95f, 1f);
            UIHelper.AddOutline(_gearBannerText, Color.black, 2f);

            RectTransform nodesContainer = UIHelper.CreatePanel("MNodes", Root);

            for (int i = 0; i < 4; i++)
            {
                FishingLocation loc = Locations[i];
                FishSpecies boss = GameCatalog.GetBossForLocation(loc);

                RectTransform card = UIHelper.CreateHudBg("ZoneCard_" + i, nodesContainer, 0.5f, 0.5f, CardPositions[i], new Vector2(400, 440),
                    new Color(0.04f, 0.11f, 0.22f, 0.92f), new Color(0.42f, 0.92f, 1f));

                Text numTxt = UIHelper.CreateText("ZNum", card, $"NIVEL {i + 1}", _font, 22, new Vector2(0, 188), new Vector2(360, 32), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                numTxt.color = new Color(0.55f, 0.92f, 1f);

                Text nameTxt = UIHelper.CreateText("ZName", card, GameCatalog.GetLocationShortName(loc).ToUpperInvariant(), _font, 30, new Vector2(0, 150), new Vector2(370, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                nameTxt.color = Color.white;

                Sprite bossArt = UIHelper.LoadSprite(boss.spriteName, true);
                RectTransform bossIcon = UIHelper.CreateCenteredSprite("BossArt", card, bossArt, new Vector2(180, 120), new Vector2(0.5f, 0.5f));
                bossIcon.anchoredPosition = new Vector2(0, 62);

                Text bossLbl = UIHelper.CreateText("BossLbl", card, "", _font, 17, new Vector2(0, -14), new Vector2(376, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                Text descTxt = UIHelper.CreateText("ZDesc", card, NarrativeCatalog.GetMapSubtitle(loc), _font, 17, new Vector2(0, -64), new Vector2(368, 60), new Vector2(0.5f, 0.5f));
                descTxt.color = new Color(0.82f, 0.90f, 0.98f);

                Text infoTxt = UIHelper.CreateText("ZInfo", card, "", _font, 16, new Vector2(0, -124), new Vector2(368, 48), new Vector2(0.5f, 0.5f));

                Button goBtn = UIHelper.CreateButton("GoZone_" + i, card, "PESCAR AQUÍ ▶", _font, new Vector2(0, -176), new Vector2(320, 56), new Vector2(0.5f, 0.5f), 22);
                UIHelper.StyleButton(goBtn, new Color(0.12f, 0.40f, 0.58f), new Color(0.45f, 0.95f, 1f));
                FishingLocation capturedLoc = loc;
                goBtn.onClick.AddListener(() => _onSelectLocation?.Invoke(capturedLoc));

                _zones[i] = new ZoneCardView
                {
                    CardBg = card.GetComponent<Image>(),
                    CardBorder = card.GetComponent<Outline>(),
                    BossIcon = bossIcon.GetComponent<Image>(),
                    BossLabel = bossLbl,
                    InfoText = infoTxt,
                    GoBtn = goBtn,
                    GoBtnBg = goBtn.GetComponent<Image>(),
                    GoBtnBorder = goBtn.GetComponent<Outline>(),
                    GoBtnText = goBtn.GetComponentInChildren<Text>()
                };
            }

            _statusText = UIHelper.CreateText("MStatus", Root, "", _font, 26, new Vector2(0, -395), new Vector2(1500, 50), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _statusText.color = new Color(1f, 0.55f, 0.45f);
            UIHelper.AddOutline(_statusText, Color.black, 2f);

            Button backBtn = UIHelper.CreateButton("MBack", Root, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(() => onBackToPort?.Invoke());
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));

            Button demoToggleBtn = UIHelper.CreateButton("MDemoToggle", Root, "Modo Exhibición: OFF", _font, new Vector2(-42, 42), new Vector2(310, 54), new Vector2(1f, 0f), 19);
            _demoToggleBtnText = demoToggleBtn.GetComponentInChildren<Text>();
            demoToggleBtn.onClick.AddListener(ToggleDemoUnlockMode);
            UIHelper.StyleButton(demoToggleBtn, new Color(0.18f, 0.14f, 0.06f, 0.92f), new Color(0.95f, 0.78f, 0.32f));
        }

        public void Open(PlayerState player)
        {
            _statusText.text = "";
            Refresh(player);
            if (_statusText != null && string.IsNullOrEmpty(_statusText.text) && player != null)
            {
                _statusText.color = player.demoUnlockAll ? new Color(1f, 0.86f, 0.35f) : new Color(0.68f, 0.92f, 1f);
                _statusText.text = player.demoUnlockAll
                    ? "MODO EXHIBICIÓN ACTIVO — Todas las zonas desbloqueadas libremente para demostración."
                    : _economyService.GetNextObjectiveText(player);
            }
        }

        public void SetStatusError(string message)
        {
            if (_statusText != null)
            {
                _statusText.color = new Color(1f, 0.55f, 0.45f);
                _statusText.text = message;
            }
        }

        private void ToggleDemoUnlockMode()
        {
            if (_player == null) return;
            _player.demoUnlockAll = !_player.demoUnlockAll;
            if (_player.demoUnlockAll)
            {
                _economyService.UnlockAllForExhibition(_player);
                if (_statusText != null)
                {
                    _statusText.color = new Color(1f, 0.88f, 0.35f);
                    _statusText.text = "★ MODO EXHIBICIÓN ON — ¡Todo desbloqueado! (4 zonas, equipo completo, bestiario y €1500)";
                }
            }
            else if (_statusText != null)
            {
                _statusText.color = new Color(0.68f, 0.92f, 1f);
                _statusText.text = _economyService.GetNextObjectiveText(_player);
            }
            EventBus<SaveRequestedEvent>.Raise(new SaveRequestedEvent(false));
            EventBus<PlaySfxEvent>.Raise(new PlaySfxEvent("sfx_catch_fanfare", 0.65f, 1.1f));
            Refresh(_player);
        }

        public void Refresh(PlayerState player)
        {
            if (player == null) return;
            _player = player;

            EquippedLoadout loadout = player.GetEquippedLoadout();
            int durPct = Mathf.RoundToInt(loadout.DurabilityRatio * 100f);
            _gearBannerText.text = $"Equipo actual: {loadout.Rod.nombre} ({durPct}%)  •  {loadout.Line.nombre}  •  {loadout.Bait.nombre} ({player.GetBaitStock(loadout.Bait.id)} uds)";

            _demoToggleBtnText.text = player.demoUnlockAll
                ? "Modo Exhibición: ON (Todo libre)"
                : "Modo Exhibición UPV: OFF";

            for (int i = 0; i < 4; i++)
            {
                var loc = Locations[i];
                var view = _zones[i];
                bool unlocked = _economyService.IsLocationUnlocked(player, loc, out string lockReason);
                FishSpecies boss = GameCatalog.GetBossForLocation(loc);
                bool bossDefeated = player.defeatedBossIds.Contains(boss.id);

                view.CardBg.color = unlocked
                    ? new Color(0.04f, 0.11f, 0.22f, 0.92f)
                    : new Color(0.08f, 0.07f, 0.10f, 0.90f);
                if (view.CardBorder != null)
                {
                    view.CardBorder.effectColor = bossDefeated
                        ? new Color(1f, 0.84f, 0.28f)
                        : (unlocked ? new Color(0.42f, 0.92f, 1f) : new Color(0.50f, 0.35f, 0.35f));
                }

                view.BossIcon.color = bossDefeated
                    ? Color.white
                    : (unlocked ? new Color(0.85f, 0.90f, 1f, 0.85f) : new Color(0.12f, 0.14f, 0.18f, 0.9f));
                view.BossLabel.text = bossDefeated ? $"★ REY DERROTADO: {boss.nombre}" : $"REY: {boss.nombre}";
                view.BossLabel.color = bossDefeated ? new Color(1f, 0.86f, 0.30f) : new Color(1f, 0.65f, 0.52f);

                if (!unlocked)
                {
                    view.InfoText.text = lockReason;
                    view.InfoText.color = new Color(1f, 0.50f, 0.45f);
                }
                else
                {
                    BaitData recBait = GameCatalog.GetBait(GameCatalog.GetRecommendedBaitForLocation(loc));
                    view.InfoText.text = $"Recomendado: {recBait.nombre}";
                    view.InfoText.color = new Color(0.55f, 1f, 0.72f);
                }

                view.GoBtn.interactable = unlocked;
                view.GoBtnText.text = unlocked ? "PESCAR AQUÍ ▶" : "BLOQUEADO";
                view.GoBtnBg.color = unlocked ? new Color(0.12f, 0.40f, 0.58f) : new Color(0.20f, 0.16f, 0.18f);
                if (view.GoBtnBorder != null)
                {
                    view.GoBtnBorder.effectColor = unlocked ? new Color(0.45f, 0.95f, 1f) : new Color(0.45f, 0.35f, 0.35f);
                }
            }
        }
    }
}
