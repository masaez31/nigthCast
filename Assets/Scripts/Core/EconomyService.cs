namespace NightCast.Core
{
    public struct CaptureRewardResult
    {
        public int moneyEarned;
        public int reputationEarned;
        public bool isNewSpecies;
        public bool isNewRecord;
        public bool isFirstBossKill;
    }

    public class EconomyService
    {
        public CaptureRewardResult SellCapture(PlayerState player, FishSpecies fish, float weight, NightSessionStats stats = null, float hookMoneyMultiplier = 1.0f)
        {
            var result = new CaptureRewardResult();

            float effectiveWeight = weight <= FishingBalanceConfig.WeightDiminishingThreshold
                ? weight
                : FishingBalanceConfig.WeightDiminishingThreshold +
                  CoreMath.Pow(weight - FishingBalanceConfig.WeightDiminishingThreshold, FishingBalanceConfig.WeightDiminishingExponent);

            float finalPrice = fish.precioBase * effectiveWeight * player.multiplicadorRacha * CoreMath.Max(0.5f, hookMoneyMultiplier);
            int earned = CoreMath.Max(5, CoreMath.RoundToInt(finalPrice));
            player.dinero += earned;

            int repGain = CoreMath.RoundToInt((fish.esJefe ? 120f : 18f) + weight * 6f);
            player.reputacionXP += repGain;

            player.rachaActual++;
            player.multiplicadorRacha = CoreMath.Clamp(
                1.0f + (player.rachaActual * FishingBalanceConfig.StreakStep),
                1.0f,
                FishingBalanceConfig.StreakCap);

            var rec = player.GetOrCreateRecord(fish.id);
            result.isNewSpecies = !rec.discovered;
            result.isNewRecord = rec.discovered && weight > rec.maxWeight;
            rec.discovered = true;
            rec.count++;
            if (weight > rec.maxWeight) rec.maxWeight = weight;

            if (fish.esJefe && !player.defeatedBossIds.Contains(fish.id))
            {
                player.defeatedBossIds.Add(fish.id);
                result.isFirstBossKill = true;
                if (fish.id == "boss_atun")
                {
                    player.freeModeUnlocked = true;
                }
            }

            result.moneyEarned = earned;
            result.reputationEarned = repGain;

            if (stats != null)
            {
                stats.totalCaptures++;
                if (result.isNewSpecies) stats.newSpeciesCount++;
                if (fish.esJefe)
                {
                    stats.bossesDefeatedThisNight++;
                    stats.bossDefeatedName = fish.nombre;
                }
                if (player.rachaActual > stats.maxStreakReached) stats.maxStreakReached = player.rachaActual;
                stats.moneyEarned += earned;
                stats.reputationGained += repGain;
                if (weight > stats.biggestFishWeight)
                {
                    stats.biggestFishWeight = weight;
                    stats.biggestFishName = fish.nombre;
                }
                stats.caughtSummary.Add($"{fish.nombre} ({weight:F2} kg) -> +{earned}€");
            }

            return result;
        }

        public void HandleEscapeOrBreak(PlayerState player)
        {
            player.rachaActual = 0;
            player.multiplicadorRacha = 1.0f;
        }

        public void ResetNightStreak(PlayerState player)
        {
            if (player == null) return;
            player.rachaActual = 0;
            player.multiplicadorRacha = 1.0f;
        }

        public int GetRepairCost(RodData rod)
        {
            float lost = rod.durabilidadMax - rod.durabilidadActual;
            if (lost <= 0.05f) return 0;
            float ratio = lost / CoreMath.Max(1f, rod.durabilidadMax);
            int cost = CoreMath.RoundToInt(rod.costeReparacion * ratio);
            return CoreMath.Max(1, cost);
        }

        public bool RepairEquippedRod(PlayerState player, out int paidCost)
        {
            RodData rod = player.GetEquippedRodWithDurability();
            paidCost = GetRepairCost(rod);
            if (paidCost <= 0 || player.dinero < paidCost) return false;

            player.dinero -= paidCost;
            player.SetRodDurability(rod.id, rod.durabilidadMax);
            return true;
        }

        public bool BuyRod(PlayerState player, RodData rod)
        {
            if (player.ownedRodIds.Contains(rod.id)) return false;
            if (player.dinero < rod.precio) return false;
            player.dinero -= rod.precio;
            player.ownedRodIds.Add(rod.id);
            player.SetRodDurability(rod.id, rod.durabilidadMax);
            player.equippedRodId = rod.id;
            return true;
        }

        public bool BuyReel(PlayerState player, ReelData reel)
        {
            if (player.ownedReelIds.Contains(reel.id)) return false;
            if (player.dinero < reel.precio) return false;
            player.dinero -= reel.precio;
            player.ownedReelIds.Add(reel.id);
            player.equippedReelId = reel.id;
            return true;
        }

        public bool BuyLine(PlayerState player, LineData line)
        {
            if (player.ownedLineIds.Contains(line.id)) return false;
            if (player.dinero < line.precio) return false;
            player.dinero -= line.precio;
            player.ownedLineIds.Add(line.id);
            player.equippedLineId = line.id;
            return true;
        }

        public bool BuyBaitPack(PlayerState player, BaitData bait)
        {
            if (player.dinero < bait.precio) return false;
            player.dinero -= bait.precio;
            player.AddBaitStock(bait.id, bait.cantidadPack);
            player.equippedBaitId = bait.id;
            return true;
        }

        public bool BuyLicense(PlayerState player, LicenseData lic)
        {
            if (player.ownedLicenseIds.Contains(lic.id)) return false;
            if (player.dinero < lic.precio) return false;
            player.dinero -= lic.precio;
            player.ownedLicenseIds.Add(lic.id);
            return true;
        }

        public bool IsLocationUnlocked(PlayerState player, FishingLocation loc, out string lockReason)
        {
            lockReason = "";
            if (loc == FishingLocation.Playa || player.demoUnlockAll || player.freeModeUnlocked)
            {
                return true;
            }

            LicenseData requiredLic = default;
            bool found = false;
            for (int i = 0; i < GameCatalog.Licenses.Length; i++)
            {
                if (GameCatalog.Licenses[i].location == loc)
                {
                    requiredLic = GameCatalog.Licenses[i];
                    found = true;
                    break;
                }
            }
            if (!found) return true;

            bool hasLic = player.ownedLicenseIds.Contains(requiredLic.id);
            bool hasKing = player.defeatedBossIds.Contains(requiredLic.reyRequeridoId);

            if (!hasLic && !hasKing)
            {
                lockReason = $"Requiere: {requiredLic.nombre} + Capturar a {requiredLic.reyRequeridoNombre}";
                return false;
            }
            if (!hasLic)
            {
                lockReason = $"Requiere comprar: {requiredLic.nombre} en la Lonja";
                return false;
            }
            if (!hasKing)
            {
                lockReason = $"Requiere derrotar a: {requiredLic.reyRequeridoNombre}";
                return false;
            }
            return true;
        }

        public int GetReputationLevel(PlayerState player)
        {
            return CoreMath.Clamp(1 + (player.reputacionXP / 150), 1, 10);
        }

        public string GetReputationTitle(PlayerState player)
        {
            if (player.freeModeUnlocked) return "Maestro de la Costa";
            int lvl = GetReputationLevel(player);
            if (lvl >= 7) return "Patrón de Alta Mar";
            if (lvl >= 5) return "Lobo de Acantilado";
            if (lvl >= 3) return "Socio de la Cofradía";
            if (lvl >= 2) return "Pescador Nocturno";
            return "Aprendiz de Orilla";
        }

        /// <summary>
        /// Atributo progresivo: Reflejos de Clavado (amplia la ventana de hooking hasta +0.315s).
        /// </summary>
        public float GetHookReflexBonus(PlayerState player)
        {
            return (GetReputationLevel(player) - 1) * FishingBalanceConfig.HookReflexBonusPerLevel;
        }

        /// <summary>
        /// Atributo progresivo: Estabilidad en Kayak (reduce inclinacion lateral hasta -36%).
        /// </summary>
        public float GetKayakStabilityBonus(PlayerState player)
        {
            return (GetReputationLevel(player) - 1) * 0.04f;
        }

        /// <summary>
        /// Anti-softlock economico: detecta si el jugador no puede pescar ni comprar cebo/reparar
        /// su cana basica por falta total de fondos.
        /// </summary>
        public bool NeedsEmergencyAid(PlayerState player, out string aidDescription)
        {
            aidDescription = "";
            if (player == null) return false;

            bool hasUsableRod = false;
            for (int i = 0; i < player.ownedRodIds.Count; i++)
            {
                if (player.GetRodDurability(player.ownedRodIds[i]) > 0.1f)
                {
                    hasUsableRod = true;
                    break;
                }
            }

            RodData basicRod = GameCatalog.GetRod("rod_basica");
            basicRod.durabilidadActual = player.GetRodDurability("rod_basica");
            int basicRepairCost = GetRepairCost(basicRod);
            bool rodSoftlocked = !hasUsableRod && player.dinero < basicRepairCost;

            bool hasPlayaBait = player.GetBaitStock("bait_tita") > 0 || player.GetBaitStock("bait_gambon") > 0;
            int minBaitPrice = GameCatalog.GetBait("bait_tita").precio;
            bool baitSoftlocked = !hasPlayaBait && player.dinero < minBaitPrice;

            if (!rodSoftlocked && !baitSoftlocked) return false;

            if (rodSoftlocked && baitSoftlocked)
                aidDescription = "Mateo te repara la caña básica y te fía 5 Titas gratis (Ayuda de la Cofradía).";
            else if (rodSoftlocked)
                aidDescription = "Mateo te repara la Caña Telescópica Básica gratis para que puedas volver al mar.";
            else
                aidDescription = "Mateo te fía 5 Titas gratis para que puedas volver a pescar en la Playa.";

            return true;
        }

        /// <summary>
        /// Aplica el rescate de la Cofradia sin regalar dinero (imposible de explotar).
        /// </summary>
        public bool ApplyEmergencyAid(PlayerState player, out string resultMessage)
        {
            resultMessage = "";
            if (!NeedsEmergencyAid(player, out _)) return false;

            bool repaired = false;
            bool giftedBait = false;

            bool hasUsableRod = false;
            for (int i = 0; i < player.ownedRodIds.Count; i++)
            {
                if (player.GetRodDurability(player.ownedRodIds[i]) > 0.1f)
                {
                    hasUsableRod = true;
                    break;
                }
            }

            if (!hasUsableRod)
            {
                RodData basicRod = GameCatalog.GetRod("rod_basica");
                player.SetRodDurability("rod_basica", basicRod.durabilidadMax);
                player.equippedRodId = "rod_basica";
                repaired = true;
            }

            if (player.GetBaitStock("bait_tita") <= 0 && player.GetBaitStock("bait_gambon") <= 0)
            {
                player.SetBaitStock("bait_tita", 5);
                player.equippedBaitId = "bait_tita";
                giftedBait = true;
            }

            if (repaired && giftedBait)
                resultMessage = "«Toma, muchacho: caña básica apañada y 5 Titas de la Cofradía. ¡A la playa a remontar!»";
            else if (repaired)
                resultMessage = "«Te he apañado la caña telescópica básica por esta vez. ¡No bloquees el freno!»";
            else
                resultMessage = "«Toma 5 Titas de la Cofradía para que vuelvas a la Playa y recuperes la racha.»";

            return true;
        }

        /// <summary>
        /// Objetivo claro y dinamico para guiar al jugador en el Puerto Base y Mapa.
        /// </summary>
        public string GetNextObjectiveText(PlayerState player)
        {
            if (player == null) return "";
            if (player.freeModeUnlocked)
            {
                return "★ OBJETIVO COMPLETADO — MODO LIBRE: Caza récords de peso y completa las 14 especies del Cuaderno.";
            }

            if (!player.defeatedBossIds.Contains("boss_sargo"))
                return "OBJETIVO ACTUAL: Pesca en Playa de Arena (N1), encadena rachas y derrota a El Gran Sargo Real.";
            if (!player.ownedLicenseIds.Contains("lic_espigon"))
                return "OBJETIVO ACTUAL: Compra la Licencia del Espigón (€140) y Pajaritos Eging en la Lonja para abrir Nivel 2.";
            if (!player.defeatedBossIds.Contains("boss_calamar"))
                return "OBJETIVO ACTUAL: Pesca a Eging en El Espigón (N2) y derrota a El Calamar Fantasma.";
            if (!player.ownedLicenseIds.Contains("lic_acantilados"))
                return "OBJETIVO ACTUAL: Compra la Licencia Acantilados (€360), Minnows y equipo técnico para abrir Nivel 3.";
            if (!player.defeatedBossIds.Contains("boss_llampuga"))
                return "OBJETIVO ACTUAL: Pesca a Spinning en Acantilados (N3) y derrota a La Llampuga Dorada.";
            if (!player.ownedLicenseIds.Contains("lic_altamar"))
                return "OBJETIVO ACTUAL: Compra la Licencia Alta Mar (€720), Metal Jigs y equipo pesado para abrir Nivel 4.";

            return "OBJETIVO FINAL: Navega con la sonda en Alta Mar (N4) y captura a El Coloso del Abismo (Atún Rojo Gigante).";
        }

        /// <summary>
        /// Desbloquea todo el contenido del juego para el Modo Exhibicion (4 zonas, todo el equipo
        /// al 100%, 10 uds de cada cebo/senuelo, licencias, bestiario completo y 1500 EUR de fondos).
        /// </summary>
        public void UnlockAllForExhibition(PlayerState player)
        {
            if (player == null) return;

            player.demoUnlockAll = true;
            if (player.dinero < 1500) player.dinero = 1500;
            if (player.reputacionXP < 600) player.reputacionXP = 600;

            for (int i = 0; i < GameCatalog.Rods.Length; i++)
            {
                var r = GameCatalog.Rods[i];
                if (!player.ownedRodIds.Contains(r.id)) player.ownedRodIds.Add(r.id);
                player.SetRodDurability(r.id, r.durabilidadMax);
            }

            for (int i = 0; i < GameCatalog.Reels.Length; i++)
            {
                var r = GameCatalog.Reels[i];
                if (!player.ownedReelIds.Contains(r.id)) player.ownedReelIds.Add(r.id);
            }

            for (int i = 0; i < GameCatalog.Lines.Length; i++)
            {
                var l = GameCatalog.Lines[i];
                if (!player.ownedLineIds.Contains(l.id)) player.ownedLineIds.Add(l.id);
            }

            for (int i = 0; i < GameCatalog.Baits.Length; i++)
            {
                var b = GameCatalog.Baits[i];
                if (player.GetBaitStock(b.id) < 10) player.SetBaitStock(b.id, 10);
            }

            for (int i = 0; i < GameCatalog.Licenses.Length; i++)
            {
                var lic = GameCatalog.Licenses[i];
                if (!player.ownedLicenseIds.Contains(lic.id)) player.ownedLicenseIds.Add(lic.id);
            }

            for (int i = 0; i < GameCatalog.Species.Length; i++)
            {
                var sp = GameCatalog.Species[i];
                var rec = player.GetOrCreateRecord(sp.id);
                if (!rec.discovered)
                {
                    rec.discovered = true;
                    rec.count = 1;
                    rec.maxWeight = CoreMath.Lerp(sp.pesoMin, sp.pesoMax, 0.65f);
                }
            }
        }

        /// <summary>
        /// Equipa automaticamente el aparejo optimo para la zona seleccionada cuando esta activo el Modo Exhibicion.
        /// </summary>
        public void EquipOptimalLoadoutForLocation(PlayerState player, FishingLocation location)
        {
            if (player == null) return;
            switch (location)
            {
                case FishingLocation.Playa:
                    player.equippedRodId = "rod_basica";
                    player.equippedReelId = "reel_surf";
                    player.equippedLineId = "line_mono";
                    player.equippedBaitId = "bait_gambon";
                    break;
                case FishingLocation.Espigon:
                    player.equippedRodId = "rod_eging";
                    player.equippedReelId = "reel_spinning";
                    player.equippedLineId = "line_fluoro";
                    player.equippedBaitId = "bait_pajarito";
                    break;
                case FishingLocation.Acantilados:
                    player.equippedRodId = "rod_carbono";
                    player.equippedReelId = "reel_spinning";
                    player.equippedLineId = "line_fluoro";
                    player.equippedBaitId = "bait_minnow";
                    break;
                default:
                    player.equippedRodId = "rod_kayak";
                    player.equippedReelId = "reel_heavy";
                    player.equippedLineId = "line_pe";
                    player.equippedBaitId = "bait_jig";
                    break;
            }
            RodData rod = GameCatalog.GetRod(player.equippedRodId);
            if (player.GetRodDurability(rod.id) <= 10f)
            {
                player.SetRodDurability(rod.id, rod.durabilidadMax);
            }
            if (player.GetBaitStock(player.equippedBaitId) <= 0)
            {
                player.SetBaitStock(player.equippedBaitId, 10);
            }
        }
    }
}
