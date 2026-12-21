namespace NightCast.Core.Config
{
    public readonly struct PrologueSlideData
    {
        public readonly string Title;
        public readonly string Body;
        public readonly string BackgroundSprite;
        public readonly string VoiceClip;

        public PrologueSlideData(string title, string body, string backgroundSprite, string voiceClip)
        {
            Title = title;
            Body = body;
            BackgroundSprite = backgroundSprite;
            VoiceClip = voiceClip;
        }
    }

    public readonly struct MateoDialogData
    {
        public readonly string DialogKey;
        public readonly string SpeakerTitle;
        public readonly string Message;
        public readonly string VoiceClip;

        public MateoDialogData(string dialogKey, string speakerTitle, string message, string voiceClip)
        {
            DialogKey = dialogKey;
            SpeakerTitle = speakerTitle;
            Message = message;
            VoiceClip = voiceClip;
        }
    }

    /// <summary>
    /// Catalogo centralizado de textos narrativos, prologo, dialogos de Mateo y descripciones del mapa.
    /// </summary>
    public static class NarrativeCatalog
    {
        public const string CreditsBody =
            "NIGHT CAST: EL CAMINO DEL PESCADOR (v1.1)\n\n" +
            "Autoría, Diseño y Dirección: Miguel Ángel Sáez Rodríguez\n" +
            "Asignatura: Diseño y Desarrollo de Videojuegos\n" +
            "Máster Universitario en Ingeniería Informática (MUIINF — UPV)\n\n" +
            "Contenido: 4 Zonas Costeras • 14 Especies • 4 Reyes de la Noche\n" +
            "Motor: Unity 6 (2D Built-in Render Pipeline, C#) — Arquitectura Core/Runtime/Juice\n" +
            "Audio: Lofi Nocturno, Tema de Jefe, Doblaje ES y Carraca Procedural\n" +
            "Clasificación: PEGI 3 — Apto para todas las edades";

        public static readonly PrologueSlideData[] PrologueSlides = new PrologueSlideData[]
        {
            new PrologueSlideData(
                "PRÓLOGO — EL REGRESO A LA COSTA",
                "Agotado por el ritmo frenético de la ciudad, regresas a la costa mediterránea donde veraneabas en tu infancia.\n\nEn el viejo garaje familiar encuentras una caña telescópica llena de polvo y una caja básica de aparejos. Al caer el sol bajas a la playa buscando calma...",
                "Art/bg_playa",
                "voice_prologue"),
            new PrologueSlideData(
                "LA LEYENDA DE LOS CUATRO REYES",
                "En la lonja del puerto, Mateo —el viejo patrón— y los pescadores locales hablan en voz baja de «Los Cuatro Reyes de la Noche»: ejemplares míticos que dominan la Playa, el Espigón, los Acantilados y Alta Mar, destrozando las cañas de todo imprudente.",
                "Art/bg_puerto",
                "voice_prologue_2"),
            new PrologueSlideData(
                "EL CAMINO DEL PESCADOR",
                "Encadena rachas de capturas para multiplicar tus ingresos, cuida el desgaste de tu equipo, elige qué caña llevar en cada salida y demuestra tu temple hasta colgar tu foto en el Muro de Honor de la lonja.",
                "Art/portada",
                "voice_prologue_3")
        };

        public static readonly MateoDialogData MateoIntro = new MateoDialogData(
            "mateo_intro",
            "MATEO, EL VIEJO LONJERO",
            "«El mar de noche engaña, muchacho. Empieza en la arena con algo de tita y gambón. Coge ritmo con las doradas, pero si notas que algo tira como un tren... no bloquees el carrete o volverás a casa con un palo roto.»",
            "voice_mateo_intro");

        public static readonly MateoDialogData MateoEpilogue = new MateoDialogData(
            "mateo_epilogue",
            "MATEO — MURO DE HONOR DE LA LONJA",
            "«¡Lo conseguiste, muchacho! ¡El Atún Rojo Gigante! Tu foto se cuelga hoy mismo en el muro de honor de la lonja. Eres el maestro indiscutible de esta costa y el Modo Libre de Caza de Récords es tuyo.»",
            "voice_mateo_epilogue");

        public static readonly MateoDialogData MateoBrokenRod = new MateoDialogData(
            "mateo_broken",
            "MATEO, EL VIEJO LONJERO",
            "«¿Te llevaste la caña de carbono para sacar morralla y te ha entrado un bicho? Te lo advertí. Reparar esas anillas te va a costar toda la racha de la noche.»",
            "voice_mateo_broken");

        public static bool TryGetFirstVisitDialog(FishingLocation loc, out MateoDialogData dialog)
        {
            switch (loc)
            {
                case FishingLocation.Espigon:
                    dialog = new MateoDialogData(
                        "mateo_l2",
                        "MATEO — CONSEJO DE EGING",
                        "«En el espigón el pajarito se hunde hacia las rocas. Pulsa [E] con ritmo para darle tirones de muñeca y atraer sepias y calamares. ¡Y vigila la línea morada de tensión o desgarrarás sus tentáculos!»",
                        "voice_mateo_level2");
                    return true;
                case FishingLocation.Acantilados:
                    dialog = new MateoDialogData(
                        "mateo_l3",
                        "MATEO — CONSEJO DE SPINNING",
                        "«En los acantilados los depredadores solo muerden señuelos en movimiento. Recoge sin parar con Clic Izquierdo y pulsa [E]. Cuidado con las rocas sumergidas... y con los saltos de La Llampuga Dorada.»",
                        "voice_mateo_level3");
                    return true;
                case FishingLocation.AltaMar:
                    dialog = new MateoDialogData(
                        "mateo_l4",
                        "MATEO — CONSEJO DE ALTA MAR",
                        "«Usa A y D para colocarte sobre las marcas de la sonda. Cuando clave un grande bajo la tormenta, contrapesa la escora del kayak con A/D o afloja el freno para no volcar. ¡Allá abajo acecha El Coloso del Abismo!»",
                        "voice_mateo_level4");
                    return true;
                default:
                    dialog = default;
                    return false;
            }
        }

        public static MateoDialogData GetMateoDockTip(PlayerState player)
        {
            int kings = player.defeatedBossIds.Count;
            if (player.freeModeUnlocked)
            {
                return new MateoDialogData("tip_free", "MATEO, EL VIEJO LONJERO",
                    "«¡Maestro! Tu foto brilla en la lonja. Ahora puedes recorrer cualquier zona del mapa cazando récords de peso y completando el Cuaderno de Capturas al 100%.»",
                    "voice_mateo_epilogue");
            }
            if (kings == 0)
            {
                return new MateoDialogData("tip_0", "MATEO, EL VIEJO LONJERO",
                    "«En la Playa de Arena encadena rachas con Doradas y Sargos usando Tita y Gambón. Cuando derrotes a El Gran Sargo Real y compres la Licencia del Espigón, te abriré el paso al Nivel 2.»",
                    "voice_mateo_intro");
            }
            if (kings == 1)
            {
                return new MateoDialogData("tip_1", "MATEO, EL VIEJO LONJERO",
                    "«¡Bien hecho con el Sargo Real! En el Espigón usa Pajaritos de Eging y la caña especialista: da tirones rítmicos con [E], no toques el fondo rocoso y no fuerces la tensión o desgarrarás al Calamar Fantasma.»",
                    "voice_mateo_level2");
            }
            if (kings == 2)
            {
                return new MateoDialogData("tip_2", "MATEO, EL VIEJO LONJERO",
                    "«Los Acantilados son palabras mayores. Equipa Fluorocarbono para que las piedras sumergidas no corten el sedal, recoge el Minnow sin parar y prepárate cuando salte La Llampuga Dorada.»",
                    "voice_mateo_level3");
            }
            return new MateoDialogData("tip_3", "MATEO, EL VIEJO LONJERO",
                "«Solo te falta Alta Mar en kayak. Sigue las marcas en la sonda, contrapesa el vuelco con A y D cuando tire de lado, y ten nervios de acero frente a El Coloso del Abismo.»",
                "voice_mateo_level4");
        }

        public static string GetMapSubtitle(FishingLocation loc)
        {
            switch (loc)
            {
                case FishingLocation.Playa: return "Surfcasting • Arena tranquila\nFarmeo seguro de Doradas y Sargos";
                case FishingLocation.Espigon: return "Eging • Tirones rítmicos [E]\nSepias y Calamares — ¡Evita el fondo!";
                case FishingLocation.Acantilados: return "Spinning • Recogida activa + Rocas\nLubinas, Anjovas, Palometones";
                default: return "Kayak + Sonda + Tormenta\nGrandes Pelágicos y Vuelco";
            }
        }
    }
}
