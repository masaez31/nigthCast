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
        public CaptureRewardResult SellCapture(PlayerState player, FishSpecies fish, float weight, NightSessionStats stats = null)
        {
            var result = new CaptureRewardResult();

            float effectiveWeight = weight <= FishingBalanceConfig.WeightDiminishingThreshold
                ? weight
                : FishingBalanceConfig.WeightDiminishingThreshold +
                  CoreMath.Pow(weight - FishingBalanceConfig.WeightDiminishingThreshold, FishingBalanceConfig.WeightDiminishingExponent);

            float finalPrice = fish.precioBase * effectiveWeight * player.multiplicadorRacha;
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
    }
}
