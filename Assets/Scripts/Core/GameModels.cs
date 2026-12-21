using System;
using System.Collections.Generic;

namespace NightCast.Core
{
    public enum FishingLocation
    {
        Playa = 0,
        Espigon = 1,
        Acantilados = 2,
        AltaMar = 3
    }

    public enum FishingModality
    {
        Surfcasting,
        Eging,
        Spinning,
        Kayak
    }

    public enum WeatherType
    {
        Despejado,
        LunaLlena,
        CambioMarea,
        Tormenta
    }

    public enum HookQuality
    {
        Poor,
        Good,
        Perfect
    }

    public enum LineType
    {
        Monofilamento,
        TrenzadoPE,
        Fluorocarbono
    }

    [Serializable]
    public struct RodData
    {
        public string id;
        public string nombre;
        public FishingModality modalidadOptima;
        public float accionPotencia;
        public float elasticidad;
        public float durabilidadMax;
        public float durabilidadActual;
        public float costeReparacion;
        public int precio;
        public string spriteName;
        public string descripcion;
    }

    [Serializable]
    public struct ReelData
    {
        public string id;
        public string nombre;
        public float frenoMaximoMult;
        public float suavidad;
        public float velocidadRecogida;
        public float capacidadHilo;
        public int precio;
        public string spriteName;
        public string descripcion;
    }

    [Serializable]
    public struct LineData
    {
        public string id;
        public string nombre;
        public LineType tipo;
        public float elasticidadBonus;
        public float resistenciaMult;
        public float resistenciaRoce;
        public float bonusPicada;
        public int precio;
        public string spriteName;
        public string descripcion;
    }

    [Serializable]
    public struct BaitData
    {
        public string id;
        public string nombre;
        public FishingModality modalidadCompatible;
        public int precio;
        public int cantidadPack;
        public bool esConsumible;
        public bool esArtificial;
        public string spriteName;
        public string descripcion;
    }

    [Serializable]
    public struct LicenseData
    {
        public string id;
        public string nombre;
        public FishingLocation location;
        public int precio;
        public string reyRequeridoId;
        public string reyRequeridoNombre;
        public string descripcion;
    }

    [Serializable]
    public struct FishSpecies
    {
        public string id;
        public string nombre;
        public FishingLocation location;
        public FishingModality modalidad;
        public float pesoMin;
        public float pesoMax;
        public float fuerzaBase;
        public int precioBase;
        public bool esJefe;
        public bool esCefalopodo;
        public bool esDesconfiado;
        public bool saltaAgua;
        public float agresividad;
        public string ceboPreferidoId;
        public string spriteName;
        public string lore;
    }

    [Serializable]
    public class RodDurabilityEntry
    {
        public string rodId;
        public float durability;
    }

    [Serializable]
    public class BaitStockEntry
    {
        public string baitId;
        public int count;
    }

    [Serializable]
    public class CatchRecord
    {
        public string speciesId;
        public int count;
        public float maxWeight;
        public bool discovered;
    }

    [Serializable]
    public class NightSessionStats
    {
        public int nightNumber;
        public string locationName;
        public int totalCaptures;
        public int newSpeciesCount;
        public int bossesDefeatedThisNight;
        public string bossDefeatedName;
        public int maxStreakReached;
        public int moneyEarned;
        public int reputationGained;
        public string biggestFishName;
        public float biggestFishWeight;
        public int linesBroken;
        public int rodsBroken;
        public bool capsized;
        public bool endedByDawn;
        public List<string> caughtSummary = new List<string>();
    }

    public readonly struct EquippedLoadout
    {
        public readonly RodData Rod;
        public readonly ReelData Reel;
        public readonly LineData Line;
        public readonly BaitData Bait;
        public readonly float EffectivePower;
        public readonly float TotalElasticity;
        public readonly float DurabilityRatio;

        public EquippedLoadout(RodData rod, ReelData reel, LineData line, BaitData bait)
        {
            Rod = rod;
            Reel = reel;
            Line = line;
            Bait = bait;
            EffectivePower = CoreMath.Max(1f, rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult);
            TotalElasticity = rod.elasticidad + line.elasticidadBonus + reel.suavidad;
            DurabilityRatio = CoreMath.Clamp01(rod.durabilidadActual / CoreMath.Max(1f, rod.durabilidadMax));
        }
    }

    [Serializable]
    public class PlayerState
    {
        public int dinero = 60;
        public int reputacionXP = 0;
        public int nochesJugadas = 1;
        public int rachaActual = 0;
        public float multiplicadorRacha = 1.0f;

        public string equippedRodId = "rod_basica";
        public string equippedReelId = "reel_basico";
        public string equippedLineId = "line_mono";
        public string equippedBaitId = "bait_tita";

        public List<string> ownedRodIds = new List<string>();
        public List<string> ownedReelIds = new List<string>();
        public List<string> ownedLineIds = new List<string>();
        public List<string> ownedLicenseIds = new List<string>();
        public List<string> defeatedBossIds = new List<string>();
        public List<string> seenDialogs = new List<string>();

        public List<RodDurabilityEntry> rodDurabilities = new List<RodDurabilityEntry>();
        public List<BaitStockEntry> baitStocks = new List<BaitStockEntry>();
        public List<CatchRecord> catchRecords = new List<CatchRecord>();

        public bool prologueSeen = false;
        public bool freeModeUnlocked = false;
        public bool demoUnlockAll = false;
        public bool audioMuted = false;
        public float musicVolume = 1.0f;
        public float sfxVolume = 1.0f;
        public bool volumesInitialized = true;

        // Indices O(1) en memoria (no serializados; se sincronizan automaticamente tras JsonUtility.FromJson)
        [NonSerialized] private Dictionary<string, RodDurabilityEntry> _rodDurabilityIndex;
        [NonSerialized] private Dictionary<string, BaitStockEntry> _baitStockIndex;
        [NonSerialized] private Dictionary<string, CatchRecord> _catchRecordIndex;

        public void RebuildIndices()
        {
            _rodDurabilityIndex = new Dictionary<string, RodDurabilityEntry>(rodDurabilities.Count);
            for (int i = 0; i < rodDurabilities.Count; i++)
            {
                var e = rodDurabilities[i];
                if (e != null && !string.IsNullOrEmpty(e.rodId)) _rodDurabilityIndex[e.rodId] = e;
            }

            _baitStockIndex = new Dictionary<string, BaitStockEntry>(baitStocks.Count);
            for (int i = 0; i < baitStocks.Count; i++)
            {
                var e = baitStocks[i];
                if (e != null && !string.IsNullOrEmpty(e.baitId)) _baitStockIndex[e.baitId] = e;
            }

            _catchRecordIndex = new Dictionary<string, CatchRecord>(catchRecords.Count);
            for (int i = 0; i < catchRecords.Count; i++)
            {
                var e = catchRecords[i];
                if (e != null && !string.IsNullOrEmpty(e.speciesId)) _catchRecordIndex[e.speciesId] = e;
            }
        }

        private void EnsureIndices()
        {
            if (_rodDurabilityIndex == null || _rodDurabilityIndex.Count != rodDurabilities.Count)
            {
                RebuildIndices();
                return;
            }
            if (_baitStockIndex == null || _baitStockIndex.Count != baitStocks.Count)
            {
                RebuildIndices();
                return;
            }
            if (_catchRecordIndex == null || _catchRecordIndex.Count != catchRecords.Count)
            {
                RebuildIndices();
            }
        }

        public static PlayerState CreateDefault()
        {
            var s = new PlayerState
            {
                dinero = 65,
                reputacionXP = 0,
                nochesJugadas = 1,
                rachaActual = 0,
                multiplicadorRacha = 1.0f,
                equippedRodId = "rod_basica",
                equippedReelId = "reel_basico",
                equippedLineId = "line_mono",
                equippedBaitId = "bait_tita",
                prologueSeen = false,
                freeModeUnlocked = false,
                demoUnlockAll = false,
                audioMuted = false,
                musicVolume = 1.0f,
                sfxVolume = 1.0f,
                volumesInitialized = true
            };
            s.ownedRodIds.Add("rod_basica");
            s.ownedReelIds.Add("reel_basico");
            s.ownedLineIds.Add("line_mono");

            s.SetRodDurability("rod_basica", 100f);
            s.SetBaitStock("bait_tita", 12);
            s.SetBaitStock("bait_gambon", 4);
            return s;
        }

        public float GetRodDurability(string rodId)
        {
            EnsureIndices();
            if (!string.IsNullOrEmpty(rodId) && _rodDurabilityIndex.TryGetValue(rodId, out RodDurabilityEntry entry))
            {
                return entry.durability;
            }
            RodData rod = GameCatalog.GetRod(rodId);
            return rod.durabilidadMax > 0f ? rod.durabilidadMax : 100f;
        }

        public void SetRodDurability(string rodId, float value)
        {
            EnsureIndices();
            RodData rod = GameCatalog.GetRod(rodId);
            float maxD = rod.durabilidadMax > 0f ? rod.durabilidadMax : 100f;
            float clamped = CoreMath.Clamp(value, 0f, maxD);
            if (_rodDurabilityIndex.TryGetValue(rodId, out RodDurabilityEntry existing))
            {
                existing.durability = clamped;
                return;
            }
            var created = new RodDurabilityEntry { rodId = rodId, durability = clamped };
            rodDurabilities.Add(created);
            _rodDurabilityIndex[rodId] = created;
        }

        public int GetBaitStock(string baitId)
        {
            EnsureIndices();
            if (!string.IsNullOrEmpty(baitId) && _baitStockIndex.TryGetValue(baitId, out BaitStockEntry entry))
            {
                return entry.count;
            }
            return 0;
        }

        public void SetBaitStock(string baitId, int count)
        {
            EnsureIndices();
            int clamped = CoreMath.Max(0, count);
            if (_baitStockIndex.TryGetValue(baitId, out BaitStockEntry existing))
            {
                existing.count = clamped;
                return;
            }
            var created = new BaitStockEntry { baitId = baitId, count = clamped };
            baitStocks.Add(created);
            _baitStockIndex[baitId] = created;
        }

        public void AddBaitStock(string baitId, int delta)
        {
            SetBaitStock(baitId, GetBaitStock(baitId) + delta);
        }

        public CatchRecord GetOrCreateRecord(string speciesId)
        {
            EnsureIndices();
            if (_catchRecordIndex.TryGetValue(speciesId, out CatchRecord existing))
            {
                return existing;
            }
            var rec = new CatchRecord { speciesId = speciesId, count = 0, maxWeight = 0f, discovered = false };
            catchRecords.Add(rec);
            _catchRecordIndex[speciesId] = rec;
            return rec;
        }

        public bool HasSeenDialog(string key) => seenDialogs.Contains(key);

        public void MarkDialogSeen(string key)
        {
            if (!seenDialogs.Contains(key)) seenDialogs.Add(key);
        }

        public RodData GetEquippedRodWithDurability()
        {
            RodData r = GameCatalog.GetRod(equippedRodId);
            r.durabilidadActual = GetRodDurability(r.id);
            return r;
        }

        public ReelData GetEquippedReel() => GameCatalog.GetReel(equippedReelId);
        public LineData GetEquippedLine() => GameCatalog.GetLine(equippedLineId);
        public BaitData GetEquippedBait() => GameCatalog.GetBait(equippedBaitId);

        public EquippedLoadout GetEquippedLoadout()
        {
            return new EquippedLoadout(
                GetEquippedRodWithDurability(),
                GetEquippedReel(),
                GetEquippedLine(),
                GetEquippedBait());
        }
    }

    public static class GameCatalog
    {
        public static readonly RodData[] Rods = new RodData[]
        {
            new RodData
            {
                id = "rod_basica",
                nombre = "Caña Telescópica Básica",
                modalidadOptima = FishingModality.Surfcasting,
                accionPotencia = 56f,
                elasticidad = 12f,
                durabilidadMax = 100f,
                durabilidadActual = 100f,
                costeReparacion = 19f,
                precio = 0,
                spriteName = "Art/rod_basica",
                descripcion = "Caña familiar de iniciación. Reparación muy barata, ideal para farmear en la playa."
            },
            new RodData
            {
                id = "rod_eging",
                nombre = "Caña Eging Especialista",
                modalidadOptima = FishingModality.Eging,
                accionPotencia = 72f,
                elasticidad = 16f,
                durabilidadMax = 110f,
                durabilidadActual = 110f,
                costeReparacion = 45f,
                precio = 180,
                spriteName = "Art/rod_eging",
                descripcion = "Puntera ultrasensible y gran elasticidad para evitar desgarrar los tentáculos en el espigón."
            },
            new RodData
            {
                id = "rod_carbono",
                nombre = "Daiwa Caldia Seabass (Carbono)",
                modalidadOptima = FishingModality.Spinning,
                accionPotencia = 108f,
                elasticidad = 8f,
                durabilidadMax = 100f,
                durabilidadActual = 100f,
                costeReparacion = 112f,
                precio = 400,
                spriteName = "Art/rod_carbono",
                descripcion = "Alto módulo de carbono para depredadores en acantilados. ¡Reparación muy costosa!"
            },
            new RodData
            {
                id = "rod_kayak",
                nombre = "Caña Jigging / Kayak Heavy",
                modalidadOptima = FishingModality.Kayak,
                accionPotencia = 160f,
                elasticidad = 11f,
                durabilidadMax = 140f,
                durabilidadActual = 140f,
                costeReparacion = 168f,
                precio = 850,
                spriteName = "Art/rod_kayak",
                descripcion = "Diseñada para aguantar las embestidas brutales de los grandes pelágicos en alta mar."
            }
        };

        public static readonly ReelData[] Reels = new ReelData[]
        {
            new ReelData
            {
                id = "reel_basico",
                nombre = "Carrete Grafito Inicial",
                frenoMaximoMult = 1.0f,
                suavidad = 0f,
                velocidadRecogida = 8.8f,
                capacidadHilo = 140f,
                precio = 0,
                spriteName = "Art/reel_basico",
                descripcion = "Carrete sencillo de grafito. Cumple en la orilla pero sufre con bestias."
            },
            new ReelData
            {
                id = "reel_surf",
                nombre = "Carrete Surfcasting Gran Bobina",
                frenoMaximoMult = 1.15f,
                suavidad = 2f,
                velocidadRecogida = 10.8f,
                capacidadHilo = 175f,
                precio = 140,
                spriteName = "Art/reel_surf",
                descripcion = "Bobina ancha de gran capacidad y freno progresivo para lances largos."
            },
            new ReelData
            {
                id = "reel_spinning",
                nombre = "Daiwa Fuego LT (Spinning)",
                frenoMaximoMult = 1.28f,
                suavidad = 4f,
                velocidadRecogida = 13.5f,
                capacidadHilo = 190f,
                precio = 330,
                spriteName = "Art/reel_spinning",
                descripcion = "Recogida veloz y freno de precisión para depredadores de acantilado."
            },
            new ReelData
            {
                id = "reel_heavy",
                nombre = "Carrete Multiplicador Alta Mar",
                frenoMaximoMult = 1.50f,
                suavidad = 7f,
                velocidadRecogida = 16.0f,
                capacidadHilo = 260f,
                precio = 680,
                spriteName = "Art/reel_heavy",
                descripcion = "Multiplicador de tambor giratorio capaz de frenar al mismísimo Atún Rojo Gigante."
            }
        };

        public static readonly LineData[] Lines = new LineData[]
        {
            new LineData
            {
                id = "line_mono",
                nombre = "Monofilamento",
                tipo = LineType.Monofilamento,
                elasticidadBonus = 4f,
                resistenciaMult = 1.0f,
                resistenciaRoce = 0.05f,
                bonusPicada = 0f,
                precio = 0,
                spriteName = "Art/line_mono",
                descripcion = "Elástico y económico, amortigua tirones pero se corta fácil contra las rocas."
            },
            new LineData
            {
                id = "line_pe",
                nombre = "Trenzado PE",
                tipo = LineType.TrenzadoPE,
                elasticidadBonus = -2f,
                resistenciaMult = 1.35f,
                resistenciaRoce = 0.25f,
                bonusPicada = 0.05f,
                precio = 190,
                spriteName = "Art/line_pe",
                descripcion = "Alta resistencia sin elasticidad: aguanta tensiones extremas y transmite cada toque."
            },
            new LineData
            {
                id = "line_fluoro",
                nombre = "Bajo de Fluorocarbono",
                tipo = LineType.Fluorocarbono,
                elasticidadBonus = 2f,
                resistenciaMult = 1.22f,
                resistenciaRoce = 0.82f,
                bonusPicada = 0.22f,
                precio = 300,
                spriteName = "Art/line_fluoro",
                descripcion = "Invisible bajo el agua y altamente resistente al roce con rocas afiladas."
            }
        };

        public static readonly BaitData[] Baits = new BaitData[]
        {
            new BaitData
            {
                id = "bait_tita",
                nombre = "Tita",
                modalidadCompatible = FishingModality.Surfcasting,
                precio = 9,
                cantidadPack = 5,
                esConsumible = true,
                esArtificial = false,
                spriteName = "Art/bait_tita",
                descripcion = "Cebo natural irresistible para Doradas y Mabres en Nivel 1 (Surfcasting)."
            },
            new BaitData
            {
                id = "bait_gambon",
                nombre = "Gambón con Licra",
                modalidadCompatible = FishingModality.Surfcasting,
                precio = 20,
                cantidadPack = 5,
                esConsumible = true,
                esArtificial = false,
                spriteName = "Art/bait_gambon",
                descripcion = "Cebo selecto para grandes Sargos y El Gran Sargo Real en Nivel 1."
            },
            new BaitData
            {
                id = "bait_pajarito",
                nombre = "Pajarito Eging",
                modalidadCompatible = FishingModality.Eging,
                precio = 34,
                cantidadPack = 2,
                esConsumible = false,
                esArtificial = true,
                spriteName = "Art/bait_pajarito",
                descripcion = "Señuelo luminiscente exclusivo para cefalópodos (Nivel 2). Se pierde si engancha o parte."
            },
            new BaitData
            {
                id = "bait_minnow",
                nombre = "Minnow / Paseante",
                modalidadCompatible = FishingModality.Spinning,
                precio = 56,
                cantidadPack = 2,
                esConsumible = false,
                esArtificial = true,
                spriteName = "Art/bait_minnow",
                descripcion = "Señuelo artificial de acción viva para depredadores de acantilado (Nivel 3)."
            },
            new BaitData
            {
                id = "bait_jig",
                nombre = "Metal Jig",
                modalidadCompatible = FishingModality.Kayak,
                precio = 88,
                cantidadPack = 2,
                esConsumible = false,
                esArtificial = true,
                spriteName = "Art/bait_jig",
                descripcion = "Señuelo metálico de profundidad para grandes pelágicos desde kayak (Nivel 4)."
            }
        };

        public static readonly LicenseData[] Licenses = new LicenseData[]
        {
            new LicenseData
            {
                id = "lic_espigon",
                nombre = "Licencia del Espigón (N2)",
                location = FishingLocation.Espigon,
                precio = 140,
                reyRequeridoId = "boss_sargo",
                reyRequeridoNombre = "El Gran Sargo Real",
                descripcion = "Permiso nocturno para pescar cefalópodos a Eging desde los bloques del puerto."
            },
            new LicenseData
            {
                id = "lic_acantilados",
                nombre = "Licencia Acantilados (N3)",
                location = FishingLocation.Acantilados,
                precio = 360,
                reyRequeridoId = "boss_calamar",
                reyRequeridoNombre = "El Calamar Fantasma",
                descripcion = "Acceso a la costa escarpada de Spinning donde acechan grandes depredadores."
            },
            new LicenseData
            {
                id = "lic_altamar",
                nombre = "Licencia Alta Mar y Kayak (N4)",
                location = FishingLocation.AltaMar,
                precio = 720,
                reyRequeridoId = "boss_llampuga",
                reyRequeridoNombre = "La Llampuga Dorada",
                descripcion = "Permiso de embarcación en mar abierto con sonda electrónica y kayak equipado."
            }
        };

        public static readonly FishSpecies[] Species = new FishSpecies[]
        {
            // --- NIVEL 1: PLAYA DE ARENA (SURFCASTING) ---
            new FishSpecies
            {
                id = "fish_mabre", nombre = "Mabre (Herrera)", location = FishingLocation.Playa, modalidad = FishingModality.Surfcasting,
                pesoMin = 0.35f, pesoMax = 1.15f, fuerzaBase = 25f, precioBase = 14, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 0.8f, ceboPreferidoId = "bait_tita", spriteName = "Art/fish_mabre",
                lore = "Habitual en playas de arena fina al anochecer. Ideal para encadenar rachas rápidas."
            },
            new FishSpecies
            {
                id = "fish_dorada", nombre = "Dorada", location = FishingLocation.Playa, modalidad = FishingModality.Surfcasting,
                pesoMin = 0.7f, pesoMax = 2.5f, fuerzaBase = 36f, precioBase = 20, esJefe = false, esCefalopodo = false, esDesconfiado = true, saltaAgua = false,
                agresividad = 1.0f, ceboPreferidoId = "bait_tita", spriteName = "Art/fish_dorada",
                lore = "Reina plateada de la orilla mediterránea. Desconfiada: tantea la tita antes de clavar."
            },
            new FishSpecies
            {
                id = "fish_sargo", nombre = "Sargo", location = FishingLocation.Playa, modalidad = FishingModality.Surfcasting,
                pesoMin = 0.8f, pesoMax = 2.3f, fuerzaBase = 43f, precioBase = 22, esJefe = false, esCefalopodo = false, esDesconfiado = true, saltaAgua = false,
                agresividad = 1.15f, ceboPreferidoId = "bait_gambon", spriteName = "Art/fish_sargo",
                lore = "Luchador tenaz de lomo plateado que adora el gambón con licra."
            },
            new FishSpecies
            {
                id = "boss_sargo", nombre = "El Gran Sargo Real", location = FishingLocation.Playa, modalidad = FishingModality.Surfcasting,
                pesoMin = 3.2f, pesoMax = 5.8f, fuerzaBase = 76f, precioBase = 34, esJefe = true, esCefalopodo = false, esDesconfiado = true, saltaAgua = false,
                agresividad = 1.45f, ceboPreferidoId = "bait_gambon", spriteName = "Art/boss_sargo",
                lore = "REY DE LA PLAYA. Viejo sargo lleno de cicatrices y anzuelos rotos. Sus tirones secos al fondo parten líneas finas."
            },

            // --- NIVEL 2: EL ESPIGÓN DEL PUERTO (EGING) ---
            new FishSpecies
            {
                id = "fish_sepia", nombre = "Sepia", location = FishingLocation.Espigon, modalidad = FishingModality.Eging,
                pesoMin = 0.6f, pesoMax = 1.9f, fuerzaBase = 44f, precioBase = 21, esJefe = false, esCefalopodo = true, esDesconfiado = false, saltaAgua = false,
                agresividad = 0.9f, ceboPreferidoId = "bait_pajarito", spriteName = "Art/fish_sepia",
                lore = "Se pega al fondo cerca de los bloques. Peso muerto constante y chorros de tinta."
            },
            new FishSpecies
            {
                id = "fish_calamar", nombre = "Calamar Común", location = FishingLocation.Espigon, modalidad = FishingModality.Eging,
                pesoMin = 0.7f, pesoMax = 2.4f, fuerzaBase = 54f, precioBase = 25, esJefe = false, esCefalopodo = true, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.15f, ceboPreferidoId = "bait_pajarito", spriteName = "Art/fish_calamar",
                lore = "Cazador nocturno atraído por las farolas. ¡Si tiras demasiado fuerte desgarras sus tentáculos!"
            },
            new FishSpecies
            {
                id = "boss_calamar", nombre = "El Calamar Fantasma", location = FishingLocation.Espigon, modalidad = FishingModality.Eging,
                pesoMin = 3.0f, pesoMax = 6.2f, fuerzaBase = 95f, precioBase = 40, esJefe = true, esCefalopodo = true, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.5f, ceboPreferidoId = "bait_pajarito", spriteName = "Art/boss_calamar",
                lore = "REY DEL ESPIGÓN. Cefalópodo bioluminiscente gigante. Exige tensión milimétrica ante sus chorros propulsivos."
            },

            // --- NIVEL 3: ACANTILADOS Y ROCAS (SPINNING) ---
            new FishSpecies
            {
                id = "fish_lubina", nombre = "Lubina", location = FishingLocation.Acantilados, modalidad = FishingModality.Spinning,
                pesoMin = 1.4f, pesoMax = 4.6f, fuerzaBase = 80f, precioBase = 15, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.25f, ceboPreferidoId = "bait_minnow", spriteName = "Art/fish_lubina",
                lore = "Acecha en la espuma blanca de las rocas. Ataque eléctrico sobre paseantes en movimiento."
            },
            new FishSpecies
            {
                id = "fish_anjova", nombre = "Anjova", location = FishingLocation.Acantilados, modalidad = FishingModality.Spinning,
                pesoMin = 2.2f, pesoMax = 6.4f, fuerzaBase = 102f, precioBase = 16, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = true,
                agresividad = 1.45f, ceboPreferidoId = "bait_minnow", spriteName = "Art/fish_anjova",
                lore = "Depredador feroz de mandíbula afilada que da cabeceos salvajes buscando rozar la roca."
            },
            new FishSpecies
            {
                id = "fish_palometon", nombre = "Palometón", location = FishingLocation.Acantilados, modalidad = FishingModality.Spinning,
                pesoMin = 3.8f, pesoMax = 10.5f, fuerzaBase = 127f, precioBase = 16, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.55f, ceboPreferidoId = "bait_minnow", spriteName = "Art/fish_palometon",
                lore = "Coloso costero de carreras interminables. Puede emboscar a presas menores durante el combate."
            },
            new FishSpecies
            {
                id = "boss_llampuga", nombre = "La Llampuga Dorada", location = FishingLocation.Acantilados, modalidad = FishingModality.Spinning,
                pesoMin = 5.5f, pesoMax = 12.5f, fuerzaBase = 155f, precioBase = 25, esJefe = true, esCefalopodo = false, esDesconfiado = false, saltaAgua = true,
                agresividad = 1.75f, ceboPreferidoId = "bait_minnow", spriteName = "Art/boss_llampuga",
                lore = "REINA DE LOS ACANTILADOS. Hiperactiva y acrobática: salta fuera del agua provocando caídas y picos brutales de tensión."
            },

            // --- NIVEL 4: ALTA MAR (KAYAK) ---
            new FishSpecies
            {
                id = "fish_bacoreta", nombre = "Bacoreta", location = FishingLocation.AltaMar, modalidad = FishingModality.Kayak,
                pesoMin = 3.5f, pesoMax = 8.5f, fuerzaBase = 145f, precioBase = 16, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.45f, ceboPreferidoId = "bait_jig", spriteName = "Art/fish_bacoreta",
                lore = "Torpedo pelágico que patrulla en bancos detectables por la sonda del kayak."
            },
            new FishSpecies
            {
                id = "fish_serviola", nombre = "Serviola (Pez Limón)", location = FishingLocation.AltaMar, modalidad = FishingModality.Kayak,
                pesoMin = 6.5f, pesoMax = 18.0f, fuerzaBase = 190f, precioBase = 13, esJefe = false, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 1.65f, ceboPreferidoId = "bait_jig", spriteName = "Art/fish_serviola",
                lore = "Potente cazador de profundidades capaz de escorar el kayak con sus arrancadas laterales."
            },
            new FishSpecies
            {
                id = "boss_atun", nombre = "El Coloso del Abismo", location = FishingLocation.AltaMar, modalidad = FishingModality.Kayak,
                pesoMin = 48.0f, pesoMax = 96.0f, fuerzaBase = 248f, precioBase = 11, esJefe = true, esCefalopodo = false, esDesconfiado = false, saltaAgua = false,
                agresividad = 2.0f, ceboPreferidoId = "bait_jig", spriteName = "Art/boss_atun",
                lore = "REY DE ALTA MAR — ATÚN ROJO GIGANTE. Bestia legendaria de las noches de tormenta. Arrastra el kayak y lleva cualquier equipo al límite."
            }
        };

        private static readonly Dictionary<string, RodData> _rodById;
        private static readonly Dictionary<string, ReelData> _reelById;
        private static readonly Dictionary<string, LineData> _lineById;
        private static readonly Dictionary<string, BaitData> _baitById;
        private static readonly Dictionary<string, FishSpecies> _speciesById;
        private static readonly Dictionary<FishingLocation, FishSpecies> _bossByLocation;
        private static readonly Dictionary<FishingLocation, FishSpecies[]> _commonByLocation;

        static GameCatalog()
        {
            _rodById = new Dictionary<string, RodData>(Rods.Length);
            for (int i = 0; i < Rods.Length; i++) _rodById[Rods[i].id] = Rods[i];

            _reelById = new Dictionary<string, ReelData>(Reels.Length);
            for (int i = 0; i < Reels.Length; i++) _reelById[Reels[i].id] = Reels[i];

            _lineById = new Dictionary<string, LineData>(Lines.Length);
            for (int i = 0; i < Lines.Length; i++) _lineById[Lines[i].id] = Lines[i];

            _baitById = new Dictionary<string, BaitData>(Baits.Length);
            for (int i = 0; i < Baits.Length; i++) _baitById[Baits[i].id] = Baits[i];

            _speciesById = new Dictionary<string, FishSpecies>(Species.Length);
            _bossByLocation = new Dictionary<FishingLocation, FishSpecies>(4);
            var tempCommon = new Dictionary<FishingLocation, List<FishSpecies>>(4);

            for (int i = 0; i < Species.Length; i++)
            {
                var sp = Species[i];
                _speciesById[sp.id] = sp;
                if (sp.esJefe)
                {
                    _bossByLocation[sp.location] = sp;
                }
                else
                {
                    if (!tempCommon.TryGetValue(sp.location, out var list))
                    {
                        list = new List<FishSpecies>(4);
                        tempCommon[sp.location] = list;
                    }
                    list.Add(sp);
                }
            }

            _commonByLocation = new Dictionary<FishingLocation, FishSpecies[]>(tempCommon.Count);
            foreach (var kv in tempCommon)
            {
                _commonByLocation[kv.Key] = kv.Value.ToArray();
            }
        }

        public static RodData GetRod(string id)
        {
            if (!string.IsNullOrEmpty(id) && _rodById.TryGetValue(id, out RodData r)) return r;
            return Rods[0];
        }

        public static ReelData GetReel(string id)
        {
            if (!string.IsNullOrEmpty(id) && _reelById.TryGetValue(id, out ReelData r)) return r;
            return Reels[0];
        }

        public static LineData GetLine(string id)
        {
            if (!string.IsNullOrEmpty(id) && _lineById.TryGetValue(id, out LineData l)) return l;
            return Lines[0];
        }

        public static BaitData GetBait(string id)
        {
            if (!string.IsNullOrEmpty(id) && _baitById.TryGetValue(id, out BaitData b)) return b;
            return Baits[0];
        }

        public static FishSpecies GetSpecies(string id)
        {
            if (!string.IsNullOrEmpty(id) && _speciesById.TryGetValue(id, out FishSpecies s)) return s;
            return Species[0];
        }

        public static FishSpecies GetBossForLocation(FishingLocation loc)
        {
            if (_bossByLocation.TryGetValue(loc, out FishSpecies boss)) return boss;
            return Species[3];
        }

        public static FishSpecies[] GetCommonSpeciesArrayForLocation(FishingLocation loc)
        {
            if (_commonByLocation.TryGetValue(loc, out FishSpecies[] arr)) return arr;
            return Array.Empty<FishSpecies>();
        }

        public static List<FishSpecies> GetCommonSpeciesForLocation(FishingLocation loc)
        {
            var arr = GetCommonSpeciesArrayForLocation(loc);
            return new List<FishSpecies>(arr);
        }

        public static FishingModality GetModalityForLocation(FishingLocation loc)
        {
            switch (loc)
            {
                case FishingLocation.Playa: return FishingModality.Surfcasting;
                case FishingLocation.Espigon: return FishingModality.Eging;
                case FishingLocation.Acantilados: return FishingModality.Spinning;
                default: return FishingModality.Kayak;
            }
        }

        public static string GetLocationTitle(FishingLocation loc)
        {
            switch (loc)
            {
                case FishingLocation.Playa: return "Nivel 1: Playa de Arena (Surfcasting)";
                case FishingLocation.Espigon: return "Nivel 2: El Espigón del Puerto (Eging)";
                case FishingLocation.Acantilados: return "Nivel 3: Acantilados y Rocas (Spinning)";
                default: return "Nivel 4: Alta Mar (Kayak y Sonda)";
            }
        }

        public static string GetLocationShortName(FishingLocation loc)
        {
            switch (loc)
            {
                case FishingLocation.Playa: return "Playa de Arena";
                case FishingLocation.Espigon: return "El Espigón";
                case FishingLocation.Acantilados: return "Acantilados";
                default: return "Alta Mar (Kayak)";
            }
        }

        public static string GetRecommendedBaitForLocation(FishingLocation loc)
        {
            switch (loc)
            {
                case FishingLocation.Playa: return "bait_tita";
                case FishingLocation.Espigon: return "bait_pajarito";
                case FishingLocation.Acantilados: return "bait_minnow";
                default: return "bait_jig";
            }
        }
    }
}
