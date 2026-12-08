using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using NightCast.Core;

namespace NightCast.Runtime
{
    /// <summary>
    /// Pantallas de Meta-juego y Progresion del Puerto Base:
    /// - Garaje de Aparejos (Canas, Carretes, Lineas, Cebos + Atributos del Protagonista)
    /// - Lonja y Tienda (Reparacion proporcional, Equipo, Cebos/Senuelos y Licencias)
    /// - Cuaderno de Capturas (Bestiario persistente con 14 especies y 4 Reyes de la Noche)
    /// - Mapa de la Costa (Seleccion de Niveles 1 a 4 con requisitos y Modo Exhibicion UPV)
    /// </summary>
    public partial class GameBootstrapper
    {
        // Garage UI
        private RectTransform _garageListContainer;
        private Text _garageSummaryText;
        private Text _garageStatsText;
        private int _garageTab = 0; // 0=Canas, 1=Carretes, 2=Lineas, 3=Cebos
        private readonly Button[] _garageTabBtns = new Button[4];

        // Shop UI
        private RectTransform _shopListContainer;
        private Text _shopMoneyText;
        private Text _shopStatusText;
        private Text _shopRepairInfoText;
        private Button _shopRepairBtn;
        private int _shopTab = 0; // 0=Cebos, 1=Canas, 2=Carretes, 3=Lineas, 4=Licencias
        private readonly Button[] _shopTabBtns = new Button[5];

        // Journal UI
        private RectTransform _journalGridContainer;
        private Text _journalProgressText;
        private Text _journalDetailTitle;
        private Text _journalDetailBody;
        private Image _journalDetailSprite;

        // Map UI
        private RectTransform _mapNodesContainer;
        private Text _mapStatusText;
        private Text _mapGearBannerText;
        private Button _mapDemoToggleBtn;

        // =====================================================================
        // GARAJE DE APAREJOS
        // =====================================================================
        private void BuildGarageScreen(Transform root)
        {
            _garageScreen = UIHelper.CreatePanel("GarageScreen", root);
            UIHelper.SetBackgroundImage(_garageScreen, "Art/bg_puerto", new Color(0.04f, 0.07f, 0.14f));
            UIHelper.CreateImagePanel("GDim", _garageScreen, new Color(0.02f, 0.04f, 0.09f, 0.86f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("GTitle", _garageScreen, "GARAJE DE APAREJOS", _font, 52, new Vector2(0, 470), new Vector2(900, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            // Left Card: Protagonist portrait + progressive attributes + equipped loadout summary
            RectTransform leftCard = UIHelper.CreateHudBg("GLeft", _garageScreen, 0.5f, 0.5f, new Vector2(-590, -10), new Vector2(560, 760),
                new Color(0.04f, 0.08f, 0.16f, 0.94f), new Color(0.35f, 0.78f, 1f, 0.75f));

            Sprite pescadorPortrait = UIHelper.LoadSprite("Art/pescador_portrait", true);
            if (pescadorPortrait == null) pescadorPortrait = UIHelper.LoadSprite("Art/pescador", true);
            RectTransform pImg = UIHelper.CreateCenteredSprite("PescadorArt", leftCard, pescadorPortrait, new Vector2(220, 220), new Vector2(0.5f, 0.5f));
            pImg.anchoredPosition = new Vector2(0, 240);

            _garageSummaryText = UIHelper.CreateText("GSummary", leftCard, "", _font, 22, new Vector2(0, -10), new Vector2(510, 250), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _garageSummaryText.color = new Color(0.90f, 0.96f, 1f);

            _garageStatsText = UIHelper.CreateText("GStats", leftCard, "", _font, 21, new Vector2(0, -255), new Vector2(510, 190), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _garageStatsText.color = new Color(0.55f, 0.95f, 0.78f);

            // Right Card: Category Tabs + Item Cards
            RectTransform rightCard = UIHelper.CreateHudBg("GRight", _garageScreen, 0.5f, 0.5f, new Vector2(310, -10), new Vector2(1180, 760),
                new Color(0.03f, 0.06f, 0.13f, 0.94f), new Color(0.35f, 0.78f, 1f, 0.65f));

            string[] tabs = { "CAÑAS", "CARRETES", "LÍNEAS / SEDALES", "CEBOS Y SEÑUELOS" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button tb = UIHelper.CreateButton("GTab_" + i, rightCard, tabs[i], _font, new Vector2(-425 + i * 283, 330), new Vector2(266, 56), new Vector2(0.5f, 0.5f), 20);
                tb.onClick.AddListener(() => { _garageTab = idx; RefreshGarageUI(); });
                _garageTabBtns[i] = tb;
            }

            _garageListContainer = UIHelper.CreatePanel("GList", rightCard);
            _garageListContainer.anchorMin = new Vector2(0.03f, 0.04f);
            _garageListContainer.anchorMax = new Vector2(0.97f, 0.85f);

            Button backBtn = UIHelper.CreateButton("GBack", _garageScreen, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 66), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(ShowPortScreen);
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        private void ShowGarageScreen()
        {
            ShowOnlyScreen(_garageScreen);
            RefreshGarageUI();
        }

        private void RefreshGarageUI()
        {
            for (int i = 0; i < _garageTabBtns.Length; i++)
            {
                bool active = (i == _garageTab);
                UIHelper.StyleButton(_garageTabBtns[i],
                    active ? new Color(0.14f, 0.42f, 0.60f) : new Color(0.08f, 0.14f, 0.24f),
                    active ? new Color(0.50f, 0.95f, 1f) : new Color(0.30f, 0.50f, 0.70f));
            }

            RodData rod = _playerState.GetEquippedRodWithDurability();
            ReelData reel = _playerState.GetEquippedReel();
            LineData line = _playerState.GetEquippedLine();
            BaitData bait = _playerState.GetEquippedBait();
            int durPct = Mathf.RoundToInt((rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax)) * 100f);

            _garageSummaryText.text =
                $"APAREJO EQUIPADO\n" +
                $"• Caña: {rod.nombre} ({durPct}%)\n" +
                $"• Carrete: {reel.nombre}\n" +
                $"• Sedal: {line.nombre}\n" +
                $"• Cebo: {bait.nombre} ({_playerState.GetBaitStock(bait.id)} uds)\n\n" +
                $"Potencia Efectiva: {Mathf.RoundToInt(rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult)}\n" +
                $"Elasticidad Total: {Mathf.RoundToInt(rod.elasticidad + line.elasticidadBonus + reel.suavidad)}\n" +
                $"Anti-roce Rocas: {Mathf.RoundToInt(line.resistenciaRoce * 100f)}%";

            int repLvl = _economyService.GetReputationLevel(_playerState);
            _garageStatsText.text =
                $"ATRIBUTOS DEL PESCADOR\n" +
                $"• Rango: {_economyService.GetReputationTitle(_playerState)} (Nv.{repLvl})\n" +
                $"• Experiencia: {_playerState.reputacionXP} XP\n" +
                $"• Reflejos de Clavado: +{_economyService.GetHookReflexBonus(_playerState) * 1000f:F0} ms\n" +
                $"• Estabilidad en Kayak: +{_economyService.GetKayakStabilityBonus(_playerState) * 100f:F0}%";

            UIHelper.ClearChildren(_garageListContainer);

            if (_garageTab == 0)
            {
                for (int i = 0; i < GameCatalog.Rods.Length; i++)
                {
                    var item = GameCatalog.Rods[i];
                    bool owned = _playerState.ownedRodIds.Contains(item.id);
                    bool equipped = _playerState.equippedRodId == item.id;
                    float dur = _playerState.GetRodDurability(item.id);
                    int pct = Mathf.RoundToInt((dur / Mathf.Max(1f, item.durabilidadMax)) * 100f);
                    string stats = $"Potencia: {item.accionPotencia} | Elast.: {item.elasticidad} | Dur.: {pct}% | Rep. comp.: €{item.costeReparacion} | Óptima: {item.modalidadOptima}";
                    CreateGarageCard(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, () =>
                    {
                        _playerState.equippedRodId = item.id;
                        _audioManager.PlaySfx("sfx_coin_shop", 0.5f, 1.15f);
                        SaveService.Save(_playerState);
                        RefreshGarageUI();
                    });
                }
            }
            else if (_garageTab == 1)
            {
                for (int i = 0; i < GameCatalog.Reels.Length; i++)
                {
                    var item = GameCatalog.Reels[i];
                    bool owned = _playerState.ownedReelIds.Contains(item.id);
                    bool equipped = _playerState.equippedReelId == item.id;
                    string stats = $"Freno: x{item.frenoMaximoMult:F2} | Suavidad: +{item.suavidad} | Vel. Recogida: {item.velocidadRecogida:F1} m/s | Capacidad: {item.capacidadHilo}m";
                    CreateGarageCard(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, () =>
                    {
                        _playerState.equippedReelId = item.id;
                        _audioManager.PlaySfx("sfx_coin_shop", 0.5f, 1.15f);
                        SaveService.Save(_playerState);
                        RefreshGarageUI();
                    });
                }
            }
            else if (_garageTab == 2)
            {
                for (int i = 0; i < GameCatalog.Lines.Length; i++)
                {
                    var item = GameCatalog.Lines[i];
                    bool owned = _playerState.ownedLineIds.Contains(item.id);
                    bool equipped = _playerState.equippedLineId == item.id;
                    string stats = $"Resistencia: x{item.resistenciaMult:F2} | Elast.: {(item.elasticidadBonus >= 0 ? "+" : "")}{item.elasticidadBonus} | Anti-roce: {Mathf.RoundToInt(item.resistenciaRoce * 100)}% | Picada: +{Mathf.RoundToInt(item.bonusPicada * 100)}%";
                    CreateGarageCard(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, () =>
                    {
                        _playerState.equippedLineId = item.id;
                        _audioManager.PlaySfx("sfx_coin_shop", 0.5f, 1.15f);
                        SaveService.Save(_playerState);
                        RefreshGarageUI();
                    });
                }
            }
            else
            {
                for (int i = 0; i < GameCatalog.Baits.Length; i++)
                {
                    var item = GameCatalog.Baits[i];
                    int stock = _playerState.GetBaitStock(item.id);
                    bool owned = stock > 0;
                    bool equipped = _playerState.equippedBaitId == item.id;
                    string stats = $"En caja: {stock} uds | Modalidad: {item.modalidadCompatible} | {(item.esArtificial ? "Señuelo artificial (se pierde al cortar/partir)" : "Cebo natural (consumible por lance)")}";
                    CreateGarageCard(i, item.nombre, stats, item.descripcion, item.spriteName, owned, equipped, () =>
                    {
                        _playerState.equippedBaitId = item.id;
                        _audioManager.PlaySfx("sfx_coin_shop", 0.5f, 1.15f);
                        SaveService.Save(_playerState);
                        RefreshGarageUI();
                    }, compact: true);
                }
            }
        }

        private void CreateGarageCard(int index, string title, string stats, string desc, string spritePath, bool owned, bool equipped, System.Action onEquip, bool compact = false)
        {
            float cardH = compact ? 112f : 138f;
            float spacing = compact ? 120f : 148f;
            float topY = 235f - index * spacing;

            Color bg = equipped
                ? new Color(0.08f, 0.24f, 0.34f, 0.96f)
                : (owned ? new Color(0.06f, 0.11f, 0.21f, 0.92f) : new Color(0.05f, 0.06f, 0.10f, 0.78f));
            Color border = equipped ? new Color(0.40f, 0.96f, 1f) : (owned ? new Color(0.30f, 0.55f, 0.78f) : new Color(0.25f, 0.28f, 0.36f));

            RectTransform card = UIHelper.CreateHudBg("GCard_" + index, _garageListContainer, 0.5f, 0.5f, new Vector2(0, topY), new Vector2(1090, cardH), bg, border);

            Sprite sp = UIHelper.LoadSprite(spritePath, true);
            RectTransform icon = UIHelper.CreateCenteredSprite("Icon", card, sp, new Vector2(128, cardH - 22), new Vector2(0.5f, 0.5f), new Color(0.25f, 0.35f, 0.48f));
            icon.anchoredPosition = new Vector2(-460, 0);
            if (!owned) icon.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.35f, 0.7f);

            Text tName = UIHelper.CreateText("Name", card, title, _font, 25, new Vector2(-35, cardH * 0.27f), new Vector2(690, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            tName.color = equipped ? new Color(0.55f, 1f, 0.88f) : Color.white;

            Text tStats = UIHelper.CreateText("Stats", card, stats, _font, 18, new Vector2(-35, 0f), new Vector2(690, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            tStats.color = new Color(1f, 0.88f, 0.45f);

            Text tDesc = UIHelper.CreateText("Desc", card, desc, _font, 17, new Vector2(-35, -cardH * 0.28f), new Vector2(690, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            tDesc.color = new Color(0.76f, 0.86f, 0.95f);

            string btnLabel = equipped ? "EQUIPADO" : (owned ? "EQUIPAR" : "EN TIENDA");
            Button btn = UIHelper.CreateButton("EquipBtn", card, btnLabel, _font, new Vector2(430, 0), new Vector2(190, 56), new Vector2(0.5f, 0.5f), 20);
            btn.interactable = owned && !equipped;
            if (owned && !equipped) btn.onClick.AddListener(() => onEquip?.Invoke());
            UIHelper.StyleButton(btn,
                equipped ? new Color(0.10f, 0.42f, 0.28f) : (owned ? new Color(0.14f, 0.34f, 0.54f) : new Color(0.18f, 0.18f, 0.22f)),
                equipped ? new Color(0.4f, 1f, 0.65f) : (owned ? new Color(0.45f, 0.88f, 1f) : new Color(0.4f, 0.4f, 0.45f)));
        }

        // =====================================================================
        // LONJA Y TIENDA DEL PUERTO
        // =====================================================================
        private void BuildShopScreen(Transform root)
        {
            _shopScreen = UIHelper.CreatePanel("ShopScreen", root);
            UIHelper.SetBackgroundImage(_shopScreen, "Art/bg_puerto", new Color(0.05f, 0.08f, 0.14f));
            UIHelper.CreateImagePanel("SDim", _shopScreen, new Color(0.02f, 0.04f, 0.09f, 0.86f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("STitle", _shopScreen, "LONJA Y TIENDA DE MATEO", _font, 52, new Vector2(0, 470), new Vector2(1000, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            // Top bar with Money + Repair station
            RectTransform topCard = UIHelper.CreateHudBg("STop", _shopScreen, 0.5f, 0.5f, new Vector2(0, 365), new Vector2(1740, 108),
                new Color(0.05f, 0.09f, 0.17f, 0.95f), new Color(1f, 0.78f, 0.32f, 0.85f));

            Sprite mateoSp = UIHelper.LoadSprite("Art/mateo", true);
            RectTransform mIcon = UIHelper.CreateCenteredSprite("MateoShop", topCard, mateoSp, new Vector2(88, 94), new Vector2(0.5f, 0.5f));
            mIcon.anchoredPosition = new Vector2(-805, 0);

            _shopMoneyText = UIHelper.CreateText("SMoney", topCard, "€65", _font, 38, new Vector2(-590, 16), new Vector2(280, 48), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            _shopMoneyText.color = new Color(1f, 0.88f, 0.30f);

            _shopStatusText = UIHelper.CreateText("SStatus", topCard, "Bienvenido a la lonja. Aquí puedes reparar cañas y comprar equipo.", _font, 20, new Vector2(-210, -24), new Vector2(1040, 36), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            _shopStatusText.color = new Color(0.58f, 0.94f, 1f);

            _shopRepairInfoText = UIHelper.CreateText("SRepInfo", topCard, "", _font, 21, new Vector2(215, 18), new Vector2(560, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleRight);
            _shopRepairInfoText.color = Color.white;

            _shopRepairBtn = UIHelper.CreateButton("SRepBtn", topCard, "REPARAR CAÑA", _font, new Vector2(690, 0), new Vector2(310, 74), new Vector2(0.5f, 0.5f), 21);
            _shopRepairBtn.onClick.AddListener(OnShopRepairClicked);
            UIHelper.StyleButton(_shopRepairBtn, new Color(0.34f, 0.18f, 0.06f), new Color(1f, 0.74f, 0.28f));

            // Main Catalog Panel
            RectTransform mainCard = UIHelper.CreateHudBg("SMain", _shopScreen, 0.5f, 0.5f, new Vector2(0, -65), new Vector2(1740, 710),
                new Color(0.03f, 0.06f, 0.13f, 0.94f), new Color(0.35f, 0.75f, 1f, 0.65f));

            string[] tabs = { "CEBOS Y SEÑUELOS", "CAÑAS", "CARRETES", "LÍNEAS / SEDALES", "LICENCIAS DE ZONA" };
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                Button tb = UIHelper.CreateButton("STab_" + i, mainCard, tabs[i], _font, new Vector2(-676 + i * 338, 310), new Vector2(322, 54), new Vector2(0.5f, 0.5f), 20);
                tb.onClick.AddListener(() => { _shopTab = idx; RefreshShopUI(); });
                _shopTabBtns[i] = tb;
            }

            _shopListContainer = UIHelper.CreatePanel("SList", mainCard);
            _shopListContainer.anchorMin = new Vector2(0.02f, 0.03f);
            _shopListContainer.anchorMax = new Vector2(0.98f, 0.85f);

            Button backBtn = UIHelper.CreateButton("SBack", _shopScreen, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -475), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(ShowPortScreen);
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        private void ShowShopScreen()
        {
            ShowOnlyScreen(_shopScreen);
            _shopStatusText.text = "Compra cebos, señuelos, equipo técnico o licencias para abrir nuevas zonas.";
            RefreshShopUI();
        }

        private void OnShopRepairClicked()
        {
            if (_economyService.RepairEquippedRod(_playerState, out int paid))
            {
                _audioManager.PlaySfx("sfx_coin_shop", 0.8f, 1.0f);
                _shopStatusText.text = $"¡Caña reparada al 100% por €{paid}! Lista para la noche.";
                SaveService.Save(_playerState);
                RefreshShopUI();
            }
            else
            {
                RodData rod = _playerState.GetEquippedRodWithDurability();
                int cost = _economyService.GetRepairCost(rod);
                _shopStatusText.text = cost <= 0
                    ? "Tu caña equipada ya está al 100% de durabilidad."
                    : $"Dinero insuficiente para reparar (necesitas €{cost}).";
            }
        }

        private void RefreshShopUI()
        {
            for (int i = 0; i < _shopTabBtns.Length; i++)
            {
                bool active = (i == _shopTab);
                UIHelper.StyleButton(_shopTabBtns[i],
                    active ? new Color(0.28f, 0.20f, 0.06f) : new Color(0.08f, 0.14f, 0.24f),
                    active ? new Color(1f, 0.82f, 0.34f) : new Color(0.30f, 0.50f, 0.70f));
            }

            RodData rod = _playerState.GetEquippedRodWithDurability();
            int durPct = Mathf.RoundToInt((rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax)) * 100f);
            int repCost = _economyService.GetRepairCost(rod);

            _shopMoneyText.text = $"€{_playerState.dinero}";
            _shopRepairInfoText.text = $"Equipada: {rod.nombre} ({durPct}%)";
            _shopRepairBtn.GetComponentInChildren<Text>().text = repCost > 0
                ? $"REPARAR CAÑA (€{repCost})"
                : "CAÑA AL 100%";

            UIHelper.ClearChildren(_shopListContainer);

            if (_shopTab == 0)
            {
                for (int i = 0; i < GameCatalog.Baits.Length; i++)
                {
                    var item = GameCatalog.Baits[i];
                    int stock = _playerState.GetBaitStock(item.id);
                    string stats = $"Modalidad: {item.modalidadCompatible}  |  Pack: +{item.cantidadPack} uds  |  Tienes: {stock} uds";
                    CreateShopCard(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, false,
                        $"COMPRAR +{item.cantidadPack}\n(€{item.precio})", () =>
                        {
                            if (_economyService.BuyBaitPack(_playerState, item))
                            {
                                _audioManager.PlaySfx("sfx_coin_shop", 0.8f, 1.1f);
                                _shopStatusText.text = $"Comprado y equipado: {item.nombre} (+{item.cantidadPack} uds) por €{item.precio}.";
                                SaveService.Save(_playerState);
                                RefreshShopUI();
                            }
                            else _shopStatusText.text = $"No tienes suficiente dinero (cuesta €{item.precio}).";
                        }, compact: true);
                }
            }
            else if (_shopTab == 1)
            {
                for (int i = 0; i < GameCatalog.Rods.Length; i++)
                {
                    var item = GameCatalog.Rods[i];
                    bool owned = _playerState.ownedRodIds.Contains(item.id);
                    string stats = $"Potencia: {item.accionPotencia} | Elast.: {item.elasticidad} | Dur.: {item.durabilidadMax} | Rep. completa: €{item.costeReparacion}";
                    CreateShopCard(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", () =>
                        {
                            if (_economyService.BuyRod(_playerState, item))
                            {
                                _audioManager.PlaySfx("sfx_coin_shop", 0.85f, 0.95f);
                                _shopStatusText.text = $"¡Nueva caña adquirida y equipada: {item.nombre}!";
                                SaveService.Save(_playerState);
                                RefreshShopUI();
                            }
                            else _shopStatusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else if (_shopTab == 2)
            {
                for (int i = 0; i < GameCatalog.Reels.Length; i++)
                {
                    var item = GameCatalog.Reels[i];
                    bool owned = _playerState.ownedReelIds.Contains(item.id);
                    string stats = $"Freno: x{item.frenoMaximoMult:F2} | Suavidad: +{item.suavidad} | Vel.: {item.velocidadRecogida:F1} m/s | Hilo: {item.capacidadHilo}m";
                    CreateShopCard(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", () =>
                        {
                            if (_economyService.BuyReel(_playerState, item))
                            {
                                _audioManager.PlaySfx("sfx_coin_shop", 0.85f, 0.95f);
                                _shopStatusText.text = $"¡Nuevo carrete adquirido y equipado: {item.nombre}!";
                                SaveService.Save(_playerState);
                                RefreshShopUI();
                            }
                            else _shopStatusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else if (_shopTab == 3)
            {
                for (int i = 0; i < GameCatalog.Lines.Length; i++)
                {
                    var item = GameCatalog.Lines[i];
                    bool owned = _playerState.ownedLineIds.Contains(item.id);
                    string stats = $"Resistencia: x{item.resistenciaMult:F2} | Anti-roce Rocas: {Mathf.RoundToInt(item.resistenciaRoce * 100)}% | Bonus Picada: +{Mathf.RoundToInt(item.bonusPicada * 100)}%";
                    CreateShopCard(i, item.nombre, stats, item.descripcion, item.spriteName, item.precio, owned,
                        owned ? "EN PROPIEDAD" : $"COMPRAR\n(€{item.precio})", () =>
                        {
                            if (_economyService.BuyLine(_playerState, item))
                            {
                                _audioManager.PlaySfx("sfx_coin_shop", 0.85f, 0.95f);
                                _shopStatusText.text = $"¡Nueva línea adquirida y equipada: {item.nombre}!";
                                SaveService.Save(_playerState);
                                RefreshShopUI();
                            }
                            else _shopStatusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
            else
            {
                for (int i = 0; i < GameCatalog.Licenses.Length; i++)
                {
                    var item = GameCatalog.Licenses[i];
                    bool owned = _playerState.ownedLicenseIds.Contains(item.id);
                    bool kingDone = _playerState.defeatedBossIds.Contains(item.reyRequeridoId);
                    string reqState = kingDone
                        ? $"✓ Rey previo derrotado ({item.reyRequeridoNombre})"
                        : $"✕ Aún debes derrotar a {item.reyRequeridoNombre} para acceder a la zona";
                    CreateShopCard(i, item.nombre, reqState, item.descripcion, "Art/bg_mapa", item.precio, owned,
                        owned ? "ADQUIRIDA" : $"COMPRAR\n(€{item.precio})", () =>
                        {
                            if (_economyService.BuyLicense(_playerState, item))
                            {
                                _audioManager.PlaySfx("sfx_catch_fanfare", 0.7f, 1.0f);
                                _shopStatusText.text = $"¡Licencia comprada: {item.nombre}! Revisa el Mapa de la Costa.";
                                SaveService.Save(_playerState);
                                RefreshShopUI();
                            }
                            else _shopStatusText.text = $"Dinero insuficiente (cuesta €{item.precio}).";
                        });
                }
            }
        }

        private void CreateShopCard(int index, string title, string stats, string desc, string spritePath, int price, bool alreadyOwned, string btnText, System.Action onBuy, bool compact = false)
        {
            float cardH = compact ? 102f : 132f;
            float spacing = compact ? 109f : 142f;
            float topY = compact ? (220f - index * spacing) : (210f - index * spacing);

            bool canAfford = _playerState.dinero >= price;
            Color bg = alreadyOwned ? new Color(0.07f, 0.18f, 0.14f, 0.90f) : new Color(0.06f, 0.10f, 0.19f, 0.94f);
            Color border = alreadyOwned ? new Color(0.35f, 0.90f, 0.55f) : new Color(0.35f, 0.65f, 0.90f);

            RectTransform card = UIHelper.CreateHudBg("SCard_" + index, _shopListContainer, 0.5f, 0.5f, new Vector2(0, topY), new Vector2(1630, cardH), bg, border);

            Sprite sp = UIHelper.LoadSprite(spritePath, true);
            RectTransform icon = UIHelper.CreateCenteredSprite("Icon", card, sp, new Vector2(138, cardH - 18), new Vector2(0.5f, 0.5f), new Color(0.20f, 0.30f, 0.42f));
            icon.anchoredPosition = new Vector2(-720, 0);

            Text tName = UIHelper.CreateText("Name", card, title, _font, 26, new Vector2(-115, cardH * 0.27f), new Vector2(1040, 34), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft, true);
            tName.color = alreadyOwned ? new Color(0.55f, 1f, 0.72f) : Color.white;

            Text tStats = UIHelper.CreateText("Stats", card, stats, _font, 19, new Vector2(-115, 0f), new Vector2(1040, 28), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            tStats.color = new Color(1f, 0.88f, 0.44f);

            Text tDesc = UIHelper.CreateText("Desc", card, desc, _font, 17, new Vector2(-115, -cardH * 0.28f), new Vector2(1040, 32), new Vector2(0.5f, 0.5f), TextAnchor.MiddleLeft);
            tDesc.color = new Color(0.76f, 0.86f, 0.95f);

            Button btn = UIHelper.CreateButton("BuyBtn", card, btnText, _font, new Vector2(670, 0), new Vector2(240, cardH - 28), new Vector2(0.5f, 0.5f), 20);
            btn.interactable = !alreadyOwned;
            if (!alreadyOwned) btn.onClick.AddListener(() => onBuy?.Invoke());
            UIHelper.StyleButton(btn,
                alreadyOwned ? new Color(0.10f, 0.34f, 0.22f) : (canAfford ? new Color(0.14f, 0.38f, 0.54f) : new Color(0.28f, 0.14f, 0.16f)),
                alreadyOwned ? new Color(0.4f, 1f, 0.65f) : (canAfford ? new Color(0.45f, 0.95f, 1f) : new Color(0.85f, 0.4f, 0.4f)));
        }

        // =====================================================================
        // CUADERNO DE CAPTURAS (BESTIARIO PERSISTENTE)
        // =====================================================================
        private void BuildJournalScreen(Transform root)
        {
            _journalScreen = UIHelper.CreatePanel("JournalScreen", root);
            UIHelper.SetBackgroundImage(_journalScreen, "Art/bg_puerto", new Color(0.04f, 0.08f, 0.12f));
            UIHelper.CreateImagePanel("JDim", _journalScreen, new Color(0.02f, 0.04f, 0.08f, 0.88f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("JTitle", _journalScreen, "CUADERNO DE CAPTURAS — BESTIARIO COSTERO", _font, 48, new Vector2(0, 470), new Vector2(1300, 68), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            _journalProgressText = UIHelper.CreateText("JProg", _journalScreen, "", _font, 24, new Vector2(0, 412), new Vector2(1200, 38), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _journalProgressText.color = new Color(0.48f, 0.96f, 0.78f);

            // Left Grid (14 species in 2 rows x 7 cols or 3 rows x 5 cols)
            RectTransform gridCard = UIHelper.CreateHudBg("JGridCard", _journalScreen, 0.5f, 0.5f, new Vector2(-280, -25), new Vector2(1180, 740),
                new Color(0.03f, 0.06f, 0.12f, 0.94f), new Color(0.35f, 0.85f, 0.70f, 0.75f));
            _journalGridContainer = UIHelper.CreatePanel("JGrid", gridCard);

            // Right Detail Inspector
            RectTransform detailCard = UIHelper.CreateHudBg("JDetail", _journalScreen, 0.5f, 0.5f, new Vector2(615, -25), new Vector2(560, 740),
                new Color(0.04f, 0.08f, 0.16f, 0.96f), new Color(1f, 0.82f, 0.34f, 0.85f));

            RectTransform spObj = UIHelper.CreateCenteredSprite("JDetailArt", detailCard, null, new Vector2(360, 240), new Vector2(0.5f, 0.5f), Color.clear);
            spObj.anchoredPosition = new Vector2(0, 210);
            _journalDetailSprite = spObj.GetComponent<Image>();

            _journalDetailTitle = UIHelper.CreateText("JDTitle", detailCard, "Selecciona una especie", _font, 30, new Vector2(0, 48), new Vector2(510, 66), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _journalDetailTitle.color = new Color(1f, 0.88f, 0.42f);

            _journalDetailBody = UIHelper.CreateText("JDBody", detailCard, "", _font, 21, new Vector2(0, -165), new Vector2(500, 340), new Vector2(0.5f, 0.5f), TextAnchor.UpperLeft);
            _journalDetailBody.color = new Color(0.88f, 0.95f, 1f);

            Button backBtn = UIHelper.CreateButton("JBack", _journalScreen, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(ShowPortScreen);
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));
        }

        private void ShowJournalScreen()
        {
            ShowOnlyScreen(_journalScreen);
            RefreshJournalUI();
        }

        private void RefreshJournalUI()
        {
            UIHelper.ClearChildren(_journalGridContainer);

            int discoveredCount = 0;
            int kingsDefeated = _playerState.defeatedBossIds.Count;
            for (int i = 0; i < GameCatalog.Species.Length; i++)
            {
                if (_playerState.GetOrCreateRecord(GameCatalog.Species[i].id).discovered) discoveredCount++;
            }

            _journalProgressText.text = $"Especies descubiertas: {discoveredCount} / {GameCatalog.Species.Length}   •   Reyes de la Noche derrotados: {kingsDefeated} / 4";

            // Layout 3 rows x 5 columns (14 species)
            const int cols = 5;
            const float cellW = 216f;
            const float cellH = 216f;
            const float startX = -456f;
            const float startY = 230f;

            for (int i = 0; i < GameCatalog.Species.Length; i++)
            {
                var sp = GameCatalog.Species[i];
                var rec = _playerState.GetOrCreateRecord(sp.id);
                int r = i / cols;
                int c = i % cols;
                Vector2 pos = new Vector2(startX + c * 228f, startY - r * 232f);

                Color bg = sp.esJefe
                    ? (rec.discovered ? new Color(0.24f, 0.16f, 0.06f, 0.96f) : new Color(0.14f, 0.08f, 0.08f, 0.90f))
                    : (rec.discovered ? new Color(0.06f, 0.14f, 0.24f, 0.94f) : new Color(0.05f, 0.07f, 0.11f, 0.86f));
                Color border = sp.esJefe ? new Color(1f, 0.78f, 0.25f) : (rec.discovered ? new Color(0.35f, 0.85f, 0.95f) : new Color(0.22f, 0.28f, 0.36f));

                Button cellBtn = UIHelper.CreateButton("JCell_" + i, _journalGridContainer, "", _font, pos, new Vector2(cellW, cellH), new Vector2(0.5f, 0.5f), 16);
                UIHelper.StyleButton(cellBtn, bg, border);
                int capturedIdx = i;
                cellBtn.onClick.AddListener(() => SelectJournalSpecies(capturedIdx));

                Sprite art = UIHelper.LoadSprite(sp.spriteName, true);
                RectTransform icon = UIHelper.CreateCenteredSprite("SpIcon", cellBtn.transform, art, new Vector2(150, 112), new Vector2(0.5f, 0.5f), new Color(0.2f, 0.3f, 0.4f));
                icon.anchoredPosition = new Vector2(0, 26);
                icon.GetComponent<Image>().color = rec.discovered ? Color.white : new Color(0.06f, 0.08f, 0.12f, 0.92f);

                string label = rec.discovered ? sp.nombre : (sp.esJefe ? "★ REY DESCONOCIDO" : "???");
                Text tLabel = UIHelper.CreateText("Name", cellBtn.transform, label, _font, 17, new Vector2(0, -56), new Vector2(204, 42), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, sp.esJefe);
                tLabel.color = sp.esJefe ? new Color(1f, 0.86f, 0.35f) : Color.white;

                string sub = rec.discovered ? $"Capturas: {rec.count} • {rec.maxWeight:F1}kg" : GameCatalog.GetLocationShortName(sp.location);
                Text tSub = UIHelper.CreateText("Sub", cellBtn.transform, sub, _font, 14, new Vector2(0, -88), new Vector2(204, 24), new Vector2(0.5f, 0.5f));
                tSub.color = new Color(0.68f, 0.85f, 0.95f);
            }

            SelectJournalSpecies(0);
        }

        private void SelectJournalSpecies(int idx)
        {
            var sp = GameCatalog.Species[idx];
            var rec = _playerState.GetOrCreateRecord(sp.id);
            Sprite art = UIHelper.LoadSprite(sp.spriteName, true);
            _journalDetailSprite.sprite = art;
            _journalDetailSprite.preserveAspect = true;
            _journalDetailSprite.color = rec.discovered ? Color.white : new Color(0.05f, 0.07f, 0.10f, 0.92f);

            BaitData prefBait = GameCatalog.GetBait(sp.ceboPreferidoId);
            if (rec.discovered)
            {
                _journalDetailTitle.text = (sp.esJefe ? "★ " : "") + sp.nombre.ToUpperInvariant();
                _journalDetailBody.text =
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
                _journalDetailTitle.text = sp.esJefe ? "★ REY DE LA NOCHE SIN DESCUBRIR" : "ESPECIE SIN DESCUBRIR";
                _journalDetailBody.text =
                    $"Hábitat: {GameCatalog.GetLocationTitle(sp.location)}\n" +
                    $"Modalidad recomendada: {sp.modalidad}\n" +
                    $"Pista de cebo: {prefBait.nombre}\n\n" +
                    "Sal a pescar en esta zona para descubrir y registrar este ejemplar en tu cuaderno.";
            }
        }

        // =====================================================================
        // MAPA DE LA COSTA (SELECCIÓN DE NIVELES 1 A 4)
        // =====================================================================
        private void BuildMapScreen(Transform root)
        {
            _mapScreen = UIHelper.CreatePanel("MapScreen", root);
            UIHelper.SetBackgroundImage(_mapScreen, "Art/bg_mapa", new Color(0.03f, 0.08f, 0.16f));
            UIHelper.CreateImagePanel("MDim", _mapScreen, new Color(0.01f, 0.03f, 0.08f, 0.42f), 0, 0, 1, 1, false);

            Text title = UIHelper.CreateText("MTitle", _mapScreen, "MAPA DE LA COSTA MEDITERRÁNEA", _font, 54, new Vector2(0, 470), new Vector2(1200, 72), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            UIHelper.AddOutline(title, Color.black, 3f);

            _mapGearBannerText = UIHelper.CreateText("MGear", _mapScreen, "", _font, 23, new Vector2(0, 412), new Vector2(1600, 42), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _mapGearBannerText.color = new Color(0.75f, 0.95f, 1f);
            UIHelper.AddOutline(_mapGearBannerText, Color.black, 2f);

            _mapNodesContainer = UIHelper.CreatePanel("MNodes", _mapScreen);

            _mapStatusText = UIHelper.CreateText("MStatus", _mapScreen, "", _font, 26, new Vector2(0, -395), new Vector2(1500, 50), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
            _mapStatusText.color = new Color(1f, 0.55f, 0.45f);
            UIHelper.AddOutline(_mapStatusText, Color.black, 2f);

            Button backBtn = UIHelper.CreateButton("MBack", _mapScreen, "VOLVER AL PUERTO BASE", _font, new Vector2(0, -470), new Vector2(380, 64), new Vector2(0.5f, 0.5f), 24);
            backBtn.onClick.AddListener(ShowPortScreen);
            UIHelper.StyleButton(backBtn, new Color(0.12f, 0.24f, 0.38f), new Color(0.45f, 0.88f, 1f));

            // Discreet UPV Exhibition/Demo Toggle so evaluators can jump straight to any of the 4 levels
            _mapDemoToggleBtn = UIHelper.CreateButton("MDemoToggle", _mapScreen, "Modo Exhibición: OFF", _font, new Vector2(-42, 42), new Vector2(310, 54), new Vector2(1f, 0f), 19);
            _mapDemoToggleBtn.onClick.AddListener(ToggleDemoUnlockMode);
            UIHelper.StyleButton(_mapDemoToggleBtn, new Color(0.18f, 0.14f, 0.06f, 0.92f), new Color(0.95f, 0.78f, 0.32f));
        }

        private void ShowMapScreen()
        {
            ShowOnlyScreen(_mapScreen);
            _mapStatusText.text = "";
            RefreshMapUI();
        }

        private void ToggleDemoUnlockMode()
        {
            _playerState.demoUnlockAll = !_playerState.demoUnlockAll;
            // En modo exhibicion regala 3 senuelos de cada tipo si estan a 0 para poder probar todos los niveles al instante
            if (_playerState.demoUnlockAll)
            {
                if (_playerState.GetBaitStock("bait_pajarito") == 0) _playerState.SetBaitStock("bait_pajarito", 3);
                if (_playerState.GetBaitStock("bait_minnow") == 0) _playerState.SetBaitStock("bait_minnow", 3);
                if (_playerState.GetBaitStock("bait_jig") == 0) _playerState.SetBaitStock("bait_jig", 3);
            }
            SaveService.Save(_playerState);
            _audioManager.PlaySfx("sfx_coin_shop", 0.6f, 1.2f);
            RefreshMapUI();
        }

        private void RefreshMapUI()
        {
            RodData rod = _playerState.GetEquippedRodWithDurability();
            BaitData bait = _playerState.GetEquippedBait();
            int durPct = Mathf.RoundToInt((rod.durabilidadActual / Mathf.Max(1f, rod.durabilidadMax)) * 100f);
            _mapGearBannerText.text = $"Equipo actual: {rod.nombre} ({durPct}%)  •  {_playerState.GetEquippedLine().nombre}  •  {bait.nombre} ({_playerState.GetBaitStock(bait.id)} uds)";

            _mapDemoToggleBtn.GetComponentInChildren<Text>().text = _playerState.demoUnlockAll
                ? "Modo Exhibición: ON (Todo libre)"
                : "Modo Exhibición UPV: OFF";

            UIHelper.ClearChildren(_mapNodesContainer);

            FishingLocation[] locs = { FishingLocation.Playa, FishingLocation.Espigon, FishingLocation.Acantilados, FishingLocation.AltaMar };
            Vector2[] positions = {
                new Vector2(-650, 95),
                new Vector2(-220, -25),
                new Vector2(220, 95),
                new Vector2(650, -25)
            };
            string[] subtitles = {
                "Surfcasting • Arena tranquila\nFarmeo seguro de Doradas y Sargos",
                "Eging • Tirones rítmicos [E]\nSepias y Calamares — ¡Evita el fondo!",
                "Spinning • Recogida activa + Rocas\nLubinas, Anjovas, Palometones",
                "Kayak + Sonda + Tormenta\nGrandes Pelágicos y Vuelco"
            };

            for (int i = 0; i < 4; i++)
            {
                var loc = locs[i];
                bool unlocked = _economyService.IsLocationUnlocked(_playerState, loc, out string lockReason);
                FishSpecies boss = GameCatalog.GetBossForLocation(loc);
                bool bossDefeated = _playerState.defeatedBossIds.Contains(boss.id);

                Color cardBg = unlocked
                    ? new Color(0.04f, 0.11f, 0.22f, 0.92f)
                    : new Color(0.08f, 0.07f, 0.10f, 0.90f);
                Color border = bossDefeated
                    ? new Color(1f, 0.84f, 0.28f)
                    : (unlocked ? new Color(0.42f, 0.92f, 1f) : new Color(0.50f, 0.35f, 0.35f));

                RectTransform card = UIHelper.CreateHudBg("ZoneCard_" + i, _mapNodesContainer, 0.5f, 0.5f, positions[i], new Vector2(400, 440), cardBg, border);

                Text numTxt = UIHelper.CreateText("ZNum", card, $"NIVEL {i + 1}", _font, 22, new Vector2(0, 188), new Vector2(360, 32), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                numTxt.color = new Color(0.55f, 0.92f, 1f);

                Text nameTxt = UIHelper.CreateText("ZName", card, GameCatalog.GetLocationShortName(loc).ToUpperInvariant(), _font, 30, new Vector2(0, 150), new Vector2(370, 40), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                nameTxt.color = Color.white;

                Sprite bossArt = UIHelper.LoadSprite(boss.spriteName, true);
                RectTransform bossIcon = UIHelper.CreateCenteredSprite("BossArt", card, bossArt, new Vector2(180, 120), new Vector2(0.5f, 0.5f));
                bossIcon.anchoredPosition = new Vector2(0, 62);
                bossIcon.GetComponent<Image>().color = bossDefeated ? Color.white : (unlocked ? new Color(0.85f, 0.90f, 1f, 0.85f) : new Color(0.12f, 0.14f, 0.18f, 0.9f));

                Text bossLbl = UIHelper.CreateText("BossLbl", card,
                    bossDefeated ? $"★ REY DERROTADO: {boss.nombre}" : $"REY: {boss.nombre}",
                    _font, 17, new Vector2(0, -14), new Vector2(376, 30), new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, true);
                bossLbl.color = bossDefeated ? new Color(1f, 0.86f, 0.30f) : new Color(1f, 0.65f, 0.52f);

                Text descTxt = UIHelper.CreateText("ZDesc", card, subtitles[i], _font, 17, new Vector2(0, -64), new Vector2(368, 60), new Vector2(0.5f, 0.5f));
                descTxt.color = new Color(0.82f, 0.90f, 0.98f);

                if (!unlocked)
                {
                    Text lockTxt = UIHelper.CreateText("ZLock", card, lockReason, _font, 16, new Vector2(0, -126), new Vector2(368, 48), new Vector2(0.5f, 0.5f));
                    lockTxt.color = new Color(1f, 0.50f, 0.45f);
                }
                else
                {
                    BaitData recBait = GameCatalog.GetBait(GameCatalog.GetRecommendedBaitForLocation(loc));
                    Text baitTxt = UIHelper.CreateText("ZBait", card, $"Recomendado: {recBait.nombre}", _font, 17, new Vector2(0, -122), new Vector2(368, 30), new Vector2(0.5f, 0.5f));
                    baitTxt.color = new Color(0.55f, 1f, 0.72f);
                }

                Button goBtn = UIHelper.CreateButton("GoZone_" + i, card, unlocked ? "PESCAR AQUÍ ▶" : "BLOQUEADO", _font, new Vector2(0, -176), new Vector2(320, 56), new Vector2(0.5f, 0.5f), 22);
                goBtn.interactable = unlocked;
                if (unlocked)
                {
                    FishingLocation targetLoc = loc;
                    goBtn.onClick.AddListener(() => TryStartFishingSession(targetLoc));
                }
                UIHelper.StyleButton(goBtn,
                    unlocked ? new Color(0.12f, 0.40f, 0.58f) : new Color(0.20f, 0.16f, 0.18f),
                    unlocked ? new Color(0.45f, 0.95f, 1f) : new Color(0.45f, 0.35f, 0.35f));
            }
        }
    }
}
