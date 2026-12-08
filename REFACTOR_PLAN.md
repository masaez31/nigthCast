# Plan de Refactorización — Night Cast: El Camino del Pescador

> **Rama de trabajo:** `refactor/clean-up`  
> **Auditoría basada en:** `unity-code-reviewer` (5 Pilares + `DiagnosticScanner.py.txt`) y `Unity-Technologies/skills` (`project-auditor-fixes`, `optimize-audio`, `create-ui`, `unity-fsm`, `unity-strategy-pattern`, `unity-mvc-pattern`, `unity-event-bus`).  
> **Restricciones inviolables (`AGENTS.md`):** Unity 6 2D Built-in, C#, Zero-Inspector Wiring desde `GameBootstrapper.cs`, solo `UnityEngine.UI` (`LegacyRuntime.ttf`/`Arial.ttf`, sin `TMPro`), solo `UnityEngine.Input` (Legacy), sin editar manualmente `.unity`, `.prefab`, `.asset` ni `.meta`.

---

## 1. Diagnóstico Integral de Problemas Críticos

### A. Arquitectura y Acoplamiento
1. **God Object masivo (`GameBootstrapper` = 3,287 líneas en 3 archivos `partial`):**
   - `Assets/Scripts/Runtime/GameBootstrapper.cs` (783 L), `GameBootstrapper.MetaScreens.cs` (766 L) y `GameBootstrapper.Fishing.cs` (1,738 L) acumulan >120 campos privados en un único `MonoBehaviour`.
   - Mezcla bootstrap, navegación de 10 pantallas, construcción UI, polling de input, simulación de 4 modalidades de pesca, ciclo horario/clima/frenesí, sonar, guardado en disco y reproducción de audio.
2. **FSMs monolíticas y condicionales de ubicación dispersos:**
   - `GameBootstrapper.Fishing.cs` usa un `enum FishingState` con >15 ramas `if (_currentLocation == ...)` repartidas entre `StartFishingSession` (L470–530), `FinishCast` (L780–805), `PickSpeciesForCast` (L819), `UpdateWorkingLureState` (L866–921), `PerformRhythmicJerk` (L939–951), `UpdateFightingState` (L1096, L1186, L1213), `GetCastWaterTarget` (L1396–1413) y `UpdateFishingVisuals` (L1423–1545).
   - `Assets/Scripts/Core/FishAI.cs` (381 L) concentra 9 estados en un único `switch` (L121–195), acopla la selección de estados de combate en `ProcessFightingState` (L207–254) y hardcodea IDs de especies en `TryPredatorAmbush` (L351–353).
3. **`NightCast.Core` acoplado a `UnityEngine`:**
   - `GameModels.cs`, `FishingPhysics.cs`, `FishAI.cs`, `EconomyService.cs` y `SaveService.cs` dependen de `UnityEngine` (`Mathf`, `Random`, `JsonUtility`, `Debug`), impidiendo ejecutar pruebas unitarias deterministas sin motor y sin inyección de RNG.
4. **Acoplamiento punto a punto sin bus de eventos:**
   - El bucle de combate llama directamente a `_audioManager`, `_feedbackManager`, `_economyService`, `SaveService` y manipula textos/sliders directamente dentro de reglas de negocio (`UpdateFightingState`, `CompleteCapture`, `EndFight`).

### B. Bugs de Unity y de Lógica Detectados
1. **Temporizadores con `Invoke` / `CancelInvoke` y condiciones de carrera (`GameBootstrapper.Fishing.cs` L746, L1023, L1069, L1248, L1343):**
   - `Invoke(nameof(FinishCast), 0.85f)`, `Invoke(nameof(ResetFishingState), 2.3f)` e `Invoke(nameof(FinishAfterCapsize), 2.0f)` **no se pausan** cuando el modal de Mateo (`_mateoOverlay`) bloquea `Update()` (`GameBootstrapper.cs` L496–503). Además, un `CancelInvoke()` global en navegación puede cancelar callbacks cruzados o dejar estados (`_rodJerkAnim`, `_bossMusicPlaying`, `_frenzyBanner`) inconsistentes.
2. **`Time.deltaTime` sin acotar (`GameBootstrapper.Fishing.cs` L576, `FeedbackManager.cs` L439):**
   - Con `runInBackground: 0` en `ProjectSettings.asset`, cualquier pérdida de foco o pico de frame produce un `dt` grande que dispara instantáneamente `_timeInCritical > 1.0f`, `_timeInTentacleDanger > 1.05f`, `_rockAbrasion >= 1.0f`, `_lureDepth >= 1.0f` o vuelco del kayak en un solo frame.
3. **Solapamiento de probabilidades en `FishAI.ProcessFightingState()` (`FishAI.cs` L224–251):**
   - Usa un único `roll = Random.value` encadenado: `saltaAgua && roll < 0.28f`, `esCefalopodo && roll < 0.42f`, `roll < 0.50f` (`Fighting_Run`). Esto reduce inadvertidamente la probabilidad real de `Fighting_Run` al 22% en especies saltarinas y a solo el 8% en cefalópodos.
4. **Entrada forzada a `HookingWindow` sin método `ForceBite()` (`GameBootstrapper.Fishing.cs` L926–928):**
   - Llama `_currentFish.AccelerateBite(10f); _currentFish.Tick(0.3f); EnterHookingWindow();`. Si una especie tiene `_nibblesRemaining > 0`, `Tick(0.3f)` la deja en `Nibbling` mientras la UI abre `HookingWindow` esperando `Bite`.
5. **Emboscada depredador-presa incompleta (`GameBootstrapper.Fishing.cs` L1101–1113):**
   - Al cambiar de especie en combate por emboscada no limpia el riesgo de escape por `HookQuality.Poor` heredado del pez anterior ni refresca indicadores específicos (`_egingTearMarker`) ni reinicia estado de peligro de `FishingPhysics`.
6. **Normalización inconsistente de tensión al colorear el sedal (`GameBootstrapper.Fishing.cs` L1570):**
   - Usa `rod.accionPotencia` en lugar de `potenciaEfectiva` (`rod.accionPotencia * reel.frenoMaximoMult * line.resistenciaMult`), pintando el sedal en rojo extremo cuando la tensión real está aún en zona segura.
7. **Condición de carrera en hilo de audio DSP y pitch destructivo (`AudioManager.cs` L21–23, L47, L135, L177–205):**
   - `TargetTension`, `IsFishRunning` e `IsMuted` se leen en `OnAudioFilterRead` (hilo de audio) y se escriben desde el hilo principal sin `volatile` ni sincronización.
   - `AudioClip.Create("ReelDummy", 44100, 1, 44100, false)` hardcodea 44.1 kHz ignorando `AudioSettings.outputSampleRate` (48 kHz) y mantiene el canal procedural activo en `Play()` incluso en menús.
   - `_sfxSource.pitch = ...; _sfxSource.PlayOneShot(...)` altera el pitch de **todos** los SFX ya en reproducción en ese único `AudioSource` (p. ej., un trueno de 3.2s cambia de tono si salta otro SFX).
8. **Caché estática insegura y fugas nativas en `UIHelper.cs` (L9–11, L27, L47, L71, L154, L208):**
   - `_spriteCache.TryGetValue` no comprueba `cached != null` (falla tras Domain Reload desactivado o `Resources.UnloadUnusedAssets()`).
   - `GetCircleSprite()` y `GetSonarConeSprite()` crean `Texture2D` nativas que nunca se destruyen ni limpian al reiniciar Play Mode.
   - `CreateHudBg` deja `raycastTarget = true` en paneles decorativos, provocando falsos positivos en `IsPointerOverUI()` al lanzar/recoger.
   - `CreateButton` usa `highlightedColor = Color(1.16f, 1.16f, 1.16f, 1f)`, que se recorta a blanco puro en uGUI (hover casi invisible).
9. **Guardado síncrono no atómico y doble escritura (`SaveService.cs` L28–29; `GameBootstrapper.Fishing.cs` L1289 + L1342):**
   - `File.WriteAllText` directo sobre `nightcast_save_v1.json` arriesga corrupción de datos ante cierres bruscos y tras cada captura se guarda dos veces seguidas en el mismo frame (`CompleteCapture` + `EndFight`).

### C. Rendimiento (CPU, GC, Canvas, Audio RAM y VRAM)
1. **5 llamadas `GetComponent<Image>()` cada frame en `Update()` (Alerta `U001` CRITICAL):**
   - `GameBootstrapper.Fishing.cs`: L871 (Eging), L910 (Spinning), L1229 (Kayak), L1705 (`_streakBadge`), L1713 (`_durabilityMiniBar`).
2. **Alocaciones masivas de `string` y escaneos O(N) por frame:**
   - `UpdateFishingHUD()` (L1683–1736) asigna >10 strings interpolados por frame + `ToUpperInvariant()` sin comprobar si el valor cambió (dirty-checking).
   - `GetEquippedRodWithDurability()` / `GetEquippedReel()` / `GetEquippedLine()` / `GetEquippedBait()` se llaman hasta 4 veces por frame, recorriendo arrays y listas linealmente (`GameModels.cs` L239–320, L687–715).
3. **Un único `MainCanvas` para todo el juego (rebuilds completos cada frame):**
   - Las 10 pantallas, el HUD estático, los 8 segmentos de caña (cada uno con `Outline` = 5x vértices), las 42 gotas de lluvia, la sonda giratoria y las partículas comparten el mismo `Canvas`, forzando reconstrucción de malla de toda la UI a 60 FPS.
4. **Instanciación y `Destroy()` continuos sin Object Pooling:**
   - `FeedbackManager.SpawnSplashBurst()` (L372) y `SpawnFloatingText()` (L402) instancian y destruyen GameObjects continuamente.
   - `UpdateSonar()` (L1598–1659) instancia y destruye blips dinámicamente.
   - `GameBootstrapper.MetaScreens.cs` (`RefreshGarageUI`, `RefreshShopUI`, `RefreshJournalUI`, `RefreshMapUI`) destruye y recrea toda la lista con `UIHelper.ClearChildren()` en cada clic.
5. **Audio sin compresión/streaming optimizado (`optimize-audio`):**
   - Los 26 `.wav` en `Assets/Resources/Audio/` tienen `loadType=0` (`DecompressOnLoad`), expandiendo **14.13 MB de PCM en RAM** (`11.04 MB` solo en 9 pistas de voz de 10–20s a 44.1 kHz y `2.58 MB` en 4 pistas de música/ambiente), y `AudioManager._clipCache` nunca descarga voces ya reproducidas.
6. **Recursos muertos y texturas sin comprimir en `Assets/Resources/Art/` (`project-auditor-fixes`):**
   - Hay **7 archivos `Gemini_Generated_Image_*.jpeg` (~16.02 MB en disco) sin ninguna referencia en código** dentro de `Assets/Resources/Art/`, por lo que Unity los empaqueta obligatoriamente en cada build.
   - `ArtImportPostprocessor.cs` (L21) fuerza `TextureImporterCompression.Uncompressed` incluso en fondos 2048px (`bg_*`, `portada`), disparando el consumo de VRAM por encima de 110 MB innecesariamente.

---

## 2. Plan de Refactorización en 3 Fases

### Fase 1: Jugador, Enemigos y Mecánicas Principales
**Objetivo:** Desmontar el núcleo monolítico de pesca (`GameBootstrapper.Fishing.cs`, `FishAI.cs`, `FishingPhysics.cs`) en componentes modulares, deterministas y libres de bugs de timing o probabilidad.

1. **Pureza y determinismo en `Assets/Scripts/Core/`:**
   - Introducir interfaz `IRandomProvider` (con implementación `SystemRandomProvider` en `Core` y soporte para semillas fijas en pruebas) y eliminar `using UnityEngine;` de `FishingPhysics.cs`, `FishAI.cs`, `EconomyService.cs` y `GameModels.cs` (usando `System.Math` / helpers `CoreMath` propios).
   - Extraer `FishingBalanceConfig` (constantes y parámetros de balanceo tipados en `Core/`, eliminando números mágicos `U004`).
   - Añadir caché/diccionarios O(1) en `GameCatalog` y `PlayerState` (reconstruidos al cargar) para eliminar escaneos lineales por frame.
2. **Refactorización modular de `FishAI` (`unity-fsm` + `unity-strategy-pattern`):**
   - Sustituir el `switch` monolítico de `FishAI.cs` por una máquina de estados modular (`IFishState` + `FishStateMachine`: `IdleState`, `NibblingState`, `BiteState`, `RunState`, `HeadshakeState`, `JumpState`, `JetState`, `TiredState`, `ResolvedState`).
   - Extraer la selección de patrones de combate a estrategias ponderadas (`IFishBehaviorStrategy`: `StandardFishStrategy`, `CephalopodStrategy`, `AcrobaticPredatorStrategy`) corrigiendo el bug de solapamiento de probabilidades de `ProcessFightingState()`.
   - Añadir método explícito `ForceBite()` para transiciones seguras desde `WorkingLure` (evitando el hack `Tick(0.3f)`).
   - Desacoplar la emboscada depredador-presa mediante tabla configurable por zona (sin IDs hardcodeados en `FishAI`), reseteando `HookQuality` a `Good` y limpiando estados incompatibles en `FishingPhysics`.
3. **Estrategias por modalidad de pesca (`unity-strategy-pattern`):**
   - Extraer `IFishingModalityStrategy` con 4 implementaciones limpias:
     - `SurfcastingModality` (Nivel 1: espera de picada pasiva + starlite).
     - `EgingModality` (Nivel 2: hundimiento del pajarito, tirones rítmicos `[E]`, enganche en fondo, alerta de desgarro de tentáculos).
     - `SpinningModality` (Nivel 3: recogida activa en movimiento, tirones `[E]`, rocas sumergidas y emboscada).
     - `KayakModality` (Nivel 4: movimiento lateral `[A/D]`, sonar de bancos, arrastre, contrapeso y vuelco).
   - Encapsular la simulación del sonar en `SonarController` (lógica separada de la vista).
4. **Controlador de sesión de pesca (`FishingSessionController`) sin `Invoke`:**
   - Extraer toda la lógica de bucle jugable desde `GameBootstrapper.Fishing.cs` a `Assets/Scripts/Runtime/Fishing/FishingSessionController.cs`.
   - Reemplazar **todos** los `Invoke` / `CancelInvoke` por temporizadores explícitos gestionados en el `Tick(clampedDt)` del controlador (que se pausan automáticamente cuando un modal como Mateo está abierto y se resetean de forma determinista al salir de la pantalla).
   - Aplicar `float dt = Mathf.Min(Time.deltaTime, 0.05f)` en toda simulación física, de señuelo y de combate.
   - Corregir el cálculo de coloración del sedal usando `potenciaEfectiva` en vez de `rod.accionPotencia` sola, y extraer lectura de controles a `FishingInputReader` (siempre con `UnityEngine.Input` legacy).

**Criterio de validación Fase 1:** Los 4 niveles funcionan idénticos o mejor que v1.0, cero `Invoke`/`CancelInvoke`, `NightCast.Core` compila sin `using UnityEngine;`, y la compilación Roslyn con `-warnaserror` pasa con 0 errores y 0 warnings.

---

### Fase 2: UI, Audio, Eventos y Datos/Configuración
**Objetivo:** Romper el acoplamiento de `GameBootstrapper` con las pantallas, el HUD y el audio mediante `EventBus`, MVP/MVC, separación de Canvas y gestión profesional de audio/persistencia.

1. **Bus de eventos tipado Zero-Alloc (`unity-event-bus`):**
   - Crear `Assets/Scripts/Core/Events/EventBus.cs` (eventos `readonly struct : IGameEvent` como `CaptureCompletedEvent`, `FightEndedEvent`, `FishStateChangedEvent`, `FishAmbushEvent`, `WeatherLightningEvent`, `FrenzyStateChangedEvent`, `AudioMuteChangedEvent`, `PlayerStateChangedEvent`) con limpieza automática al reiniciar Play Mode (`[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`).
   - Desacoplar `AudioManager` y `FeedbackManager` para que reaccionen a eventos del juego en lugar de ser invocados desde reglas de negocio.
2. **Separación de Pantallas y HUD en MVP/Views (`unity-mvc-pattern` + `create-ui`):**
   - Reducir `GameBootstrapper.cs` a un verdadero **Composition Root** (~150–250 líneas): inicializa servicios, construye los Canvas, instancia controladores/presenters y arranca en `Splash`.
   - Extraer `ScreenRouter` y vistas/presenters independientes en `Assets/Scripts/Runtime/UI/`:
     - `SplashTitlePresenter` (Splash, Título, Créditos, Prólogo).
     - `PortHubPresenter` (Puerto Base + `MateoDialogController`).
     - `GaragePresenter` (Garaje de Aparejos — reutilizando tarjetas pre-construidas en lugar de `ClearChildren()` en cada clic).
     - `ShopPresenter` (Lonja y Tienda — tarjetas reutilizables + reparación).
     - `JournalPresenter` (Cuaderno de Capturas — rejilla fija de 14 celdas actualizada in-place).
     - `CoastalMapPresenter` (Mapa de la Costa — 4 tarjetas reutilizables).
     - `FishingHudView` + `FishingStageView` (HUD y escenario visual separados de `FishingSessionController`).
     - `DawnSummaryPresenter` (Resumen del Amanecer).
   - **Separación de Canvas (sub-Canvas dedicados bajo `MainCanvas`):**
     - `StaticMenusCanvas`: pantallas de menús que no cambian frame a frame.
     - `FishingStageCanvas`: fondo, pescador/kayak, pez, caña, sedal y clima.
     - `FishingHudCanvas`: HUD reactivo con dirty-checking (solo se actualiza cuando cambia un valor).
     - `FishingVfxCanvas`: partículas de salpicadura, textos flotantes y barrido de sonda, aislando los rebuilds a un Canvas pequeño.
     - `ModalOverlayCanvas`: diálogos de Mateo y modales por encima de todo.
   - Corregir `UIHelper.CreateHudBg` (`raycastTarget = false` por defecto) y `CreateButton` (`highlightedColor` visible sin clamp HDR).
3. **Refactorización de Audio (`AudioManager.cs` + `optimize-audio`):**
   - Hacer thread-safe la comunicación con `OnAudioFilterRead` mediante campos `volatile` (`_volatileTensionBits` o snapshot seguro) y ajustar `AudioClip.Create` al `AudioSettings.outputSampleRate` real.
   - Pausar `_reelProceduralSource` automáticamente cuando no hay combate activo (0% CPU DSP en menús y en espera).
   - Añadir un pequeño pool de 3–4 `AudioSource` para SFX (evitando que el `pitch` de un efecto altere otros SFX activos como truenos o fanfarrias).
   - Liberar o evitar retener indefinidamente los 9 clips de voz largos tras reproducirse.
   - Crear `Assets/Scripts/Editor/AudioImportPostprocessor.cs` (siguiendo `optimize-audio`):
     - `music_*` y `amb_*` (>10s): `AudioClipLoadType.Streaming`, Vorbis calidad `0.70`, `forceToMono = true`.
     - `voice_*` (10–20s): `AudioClipLoadType.CompressedInMemory`, Vorbis calidad `0.65`, `loadInBackground = true`, sample rate optimizado (`22050 Hz` -> recorta ~50% del tamaño PCM).
     - `sfx_*` (<3.5s): `AudioClipLoadType.DecompressOnLoad`, `ADPCM`/`PCM` ligero según duración, `preloadAudioData = true`.
4. **Datos, Configuración y Persistencia Atómica (`SaveService.cs` + `ISaveRepository`):**
   - Centralizar textos narrativos (Prólogo, diálogos de Mateo, subtítulos del mapa) en `NarrativeCatalog.cs` fuera de `GameBootstrapper`.
   - Introducir `ISaveRepository` con `JsonFileSaveRepository`: escritura atómica mediante archivo temporal (`.tmp` -> `File.Replace` / `File.Move` + copia `.bak` de respaldo) y **dirty-flag con debounce** para evitar escrituras duplicadas en el mismo frame (`CompleteCapture` + `EndFight`).

**Criterio de validación Fase 2:** `GameBootstrapper.cs` es un Composition Root limpio, cero `ClearChildren()` en cambios de pestaña/compra, audio thread-safe sin pitch bleed ni 14 MB PCM permanentes, y guardado atómico sin escrituras duplicadas.

---

### Fase 3: Optimización, Limpieza y Robustez
**Objetivo:** Alcanzar 0 alocaciones en `Update()`, eliminar fugas de memoria/Domain Reload, limpiar recursos muertos en `Assets/` y blindar el proyecto con tests automatizados.

1. **Cero `GetComponent` y cero alocaciones GC en `Update()`:**
   - Cachear todas las referencias `Image` de barras (`_lureSliderFill`, `_kayakSliderFill`, `_streakBadgeImage`, `_durabilityFillImage`) al construir la UI.
   - Implementar **dirty-checking** en `FishingHudView`: solo formatear strings cuando cambia el minuto del reloj, el dinero, la racha, el entero de durabilidad %, el stock de cebo, el entero de tensión %, distancia entera o freno entero (eliminando ~600 alocaciones de string por segundo).
   - Cachear el `EquippedLoadoutSnapshot` (caña, carrete, línea, cebo, potencia efectiva, elasticidad) y recalcularlo únicamente cuando cambia el equipo o la durabilidad.
2. **Object Pooling para VFX y Sonda (`FeedbackManager` + `SonarView`):**
   - Pool pre-calentado de `FloatingText` (p. ej. 10 instancias reutilizables) y `SplashParticle` (p. ej. 48 instancias) en `FeedbackManager`, eliminando por completo `new GameObject` y `Destroy()` durante la partida.
   - Pool fijo de 8 blips de sonda en `SonarView` (activar/desactivar en lugar de `Instantiate`/`Destroy`).
   - Reducir el overhead de vértices de `Outline` en los 8 segmentos de la caña (usar borde ligero o capa base única en vez de 8 `Outline` reconstruidos cada frame).
3. **Higiene de Memoria, Domain Reload y Assets (`project-auditor-fixes`):**
   - Corregir `UIHelper`: validar `cached != null` en `_spriteCache`, limpiar cachés estáticas y destruir texturas procedurales (`_circleSprite`, `_sonarConeSprite`) con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` y `OnApplicationQuit`.
   - Optimizar `ArtImportPostprocessor.cs`: usar `TextureImporterCompression.CompressedHQ` (en vez de `Uncompressed`) para fondos (`bg_*`, `portada`), reduciendo el uso de VRAM de fondos en ~75%, manteniendo nitidez pixel-art (`FilterMode.Point`) en sprites pequeños.
   - Retirar de `Assets/Resources/Art/` los **7 archivos no referenciados `Gemini_Generated_Image_*.jpeg` (~16 MB)** que actualmente inflan la build sin usarse en ningún sitio.
   - Garantizar que toda suscripción a eventos (`EventBus` / `Button.onClick`) se desuscriba en `OnDisable`/`OnDestroy` (eliminando alertas `U002`).
4. **Robustez, Validación Automática y Suite de Tests:**
   - Actualizar `SetupHelper.VerifyProjectAndSetup` para incluir smoke tests de la nueva FSM de `FishAI`, las 4 modalidades (`Surfcasting`, `Eging`, `Spinning`, `Kayak`), `FishingPhysics` con `dt` extremos, `EconomyService` y guardado/carga atómico.
   - Ejecutar `DiagnosticScanner.py.txt` sobre todo `Assets/Scripts/` verificando 0 hallazgos `CRITICAL` (`U001`) y `HIGH` (`U002`), más compilación estricta con Roslyn (`-warnaserror`) y verificación de cumplimiento total de `AGENTS.md` (0 `TMPro`, 0 `.meta`/`.unity` tocados a mano).

---

## 3. Mapa de Estructura Destino (`Assets/Scripts/`)

```text
Assets/Scripts/
├── Core/                         # C# 100% puro (sin using UnityEngine)
│   ├── Config/                   # FishingBalanceConfig, GameCatalog, NarrativeCatalog
│   ├── Events/                   # IGameEvent, EventBus<T>, GameEvents
│   ├── Models/                   # PlayerState, EquipmentData, FishSpecies, NightSessionStats
│   ├── Physics/                  # FishingPhysics (tensión, rocas, kayak, desgarro)
│   ├── AI/                       # FishAI, IFishState, estados concretos, estrategias
│   ├── Services/                 # EconomyService, IRandomProvider, ISaveRepository
├── Juice/
│   ├── AudioManager.cs           # Thread-safe DSP, SFX pool, voice lifecycle
│   └── FeedbackManager.cs        # Rod, starlite, weather, pooled VFX
├── Runtime/
│   ├── GameBootstrapper.cs       # Composition Root ligero (Zero-Inspector Wiring)
│   ├── Persistence/              # JsonFileSaveRepository (atómico + backup)
│   ├── Fishing/                  # FishingSessionController, FishingInputReader, 4 Modalities, SonarController
│   └── UI/                       # UIHelper, ScreenRouter, CanvasHierarchy, Presenters & Views
└── Editor/
    ├── ArtImportPostprocessor.cs
    ├── AudioImportPostprocessor.cs
    └── SetupHelper.cs
```
