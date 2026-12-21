# Night Cast: El Camino del Pescador

**Videojuego arcade 2D de pesca nocturna, gestión de tensión y progresión económica** desarrollado en **Unity 6 (`6000.6.10f1`, Built-in Render Pipeline)** y **C#**.

- **Autor:** Miguel Ángel Sáez Rodríguez *(entrega individual — régimen de dispensa académica)*
- **Asignatura:** Diseño y Desarrollo de Videojuegos — Máster Universitario en Ingeniería Informática (MUIINF, ETSINF · UPV)
- **Clasificación:** PEGI 3 (apto para todas las edades)
- **Código de proyecto (XII Feria A&G 2026):** `GAME-17`

---

## Cómo ejecutar el proyecto en Unity

1. Abrir esta carpeta con **Unity 6 (`6000.6.10f1`)**.
2. Abrir la escena `Assets/scene1.unity`.
3. Pulsar **Play**.
   - El proyecto sigue una arquitectura **Zero-Inspector Wiring**: `GameBootstrapper.cs` construye e interconecta automáticamente todo el árbol de sub-Canvas, EventSystem, presenters MVP, audio multicanal y servicios Core al arrancar (incluso si se pulsa Play desde una escena vacía).
   - Para evaluar rápidamente las 4 zonas durante una demostración, en el **Mapa de la Costa** existe el botón **`Modo Exhibición UPV`** (esquina inferior derecha), que desbloquea temporalmente las 4 ubicaciones y añade 3 unidades de cada señuelo avanzado.

---

## Características implementadas (Versión Final)

### 4 Niveles progresivos y 4 "Reyes de la Noche"
| Nivel | Zona | Modalidad | Mecánica diferencial | Rey de la Noche |
|---|---|---|---|---|
| **1** | Playa de Arena | **Surfcasting** | Lanzamiento por potencia, tanteo de especies desconfiadas, starlite y clavado con zona dorada perfecta | **El Gran Sargo Real** |
| **2** | El Espigón del Puerto | **Eging** | Tirones rítmicos (`[E]` / `Clic Izq.`), profundidad del pajarito (enganche en fondo) y límite de desgarro de tentáculos | **El Calamar Fantasma** |
| **3** | Acantilados y Rocas | **Spinning** | Recogida activa continua, roce con rocas sumergidas (mitigado por Fluorocarbono), saltos acrobáticos y emboscadas depredador-presa | **La Llampuga Dorada** |
| **4** | Alta Mar | **Kayak + Sonda** | Navegación horizontal (`A`/`D`), radar/sonda circular + cono subacuático, tormenta eléctrica y equilibrio/vuelco lateral del kayak | **El Coloso del Abismo (Atún Rojo Gigante)** |

### Sistemas clave
- **Motor físico de tensión (ley de Hooke adaptada):** `Tensión = max(0, FuerzaPez · Freno + FuerzaRecogida - ElasticidadTotal)` con umbrales diferenciados (0–75% zona óptima que drena stamina del pez, 76–99% desgaste acelerado, ≥100% sostenido → rotura de sedal, freno bloqueado + sobrecarga → rotura de caña) y protección frente a picos de `deltaTime`.
- **IA de peces mediante FSM + Strategy (`14 especies`):** estados `Idle`, `Nibbling`, `Bite`, `Fighting_Run`, `Fighting_Headshake`, `Fighting_Jump`, `Fighting_Jet`, `Fighting_Tired` y `Resolved`, con eventos dinámicos de *Frenesí de Actividad*, *Picada Monstruosa*, clima nocturno (+25% agresividad) y *Emboscadas Depredador-Presa*.
- **Meta-juego y economía balanceada:** Puerto Base con indicador de *Próximo Objetivo*, Garaje de Aparejos (4 cañas, 4 carretes, 3 líneas, 5 cebos/señuelos), Lonja y Tienda con reparaciones proporcionales al desgaste, Cuaderno de Capturas/Bestiario de 14 especies, Prólogo narrado, diálogos contextuales doblados de Mateo, Resumen del Amanecer, Modo Libre al colgar la foto en el Muro de Honor y rescate anti-softlock (*Ayuda de la Cofradía*).
- **Audio y Game Feel:** música Lofi nocturna con transición dinámica a tema de Jefe, ambiente marítimo/tormenta, voces en castellano con *ducking* automático, pool de 4 canales SFX, carraca de carrete procedural *thread-safe* (`OnAudioFilterRead`), caña parabólica curvada de 8 segmentos, lluvia, relámpagos, tarjeta trofeo de captura y menú de Pausa/Ajustes con sliders independientes de volumen.

---

## Controles

| Acción | Teclado y Ratón (PC) | HUD / Trackpad / Táctil |
|---|---|---|
| Cargar y lanzar caña | Mantener y soltar **Clic Izquierdo** | Mantener y soltar sobre el agua |
| Clavar anzuelo (*Hooking*) | **`Espacio`** o tirón rápido de ratón arriba | Botón **`CLAVAR AHORA`** |
| Recoger sedal (*Reeling*) | Mantener **Clic Izquierdo** | Mantener pulsación sobre el agua |
| Ajustar freno (`+/-`) | **Rueda del ratón**, **`W`/`S`** o **`↑`/`↓`** | Botones **`[-]` / `[+]`** en HUD |
| Tirón rítmico (N2 Eging / N3 Spinning) | **`E`** (o **Clic Izquierdo** en Eging) | Botón **`TIRÓN [E]`** |
| Mover / Contrapesar Kayak (N4) | **`A`/`D`** o **`←`/`→`** | Botones **`[◄]` / `[►]`** en HUD |
| Cortar sedal (doble confirmación segura) | **Clic Derecho** + **`C`** (o doble Clic Der.) | Doble toque en **`CORTAR SEDAL`** |
| Pausa, Ajustes y Controles | **`ESC`** | Botón **`II Pausa [ESC]`** |
| Avanzar Prólogo / Cerrar diálogos | **`Espacio`** / **`Enter`** / **`ESC`** | Botones en pantalla |

---

## Arquitectura del Código

```text
Assets/Scripts/
├── Core/                      # C# puro sin MonoBehaviour (testeable fuera de Unity)
│   ├── AI/                    # Estados FSM (FishStates.cs) y estrategias (FishBehaviorStrategies.cs)
│   ├── Config/                # Textos narrativos y diálogos (NarrativeCatalog.cs)
│   ├── Events/                # EventBus<T> tipado sin reflexión en runtime (EventBus.cs, GameEvents.cs)
│   ├── FSM/                   # Motor de estados genérico + CountdownTimer determinista
│   ├── Services/              # Interfaz ISaveRepository
│   ├── CoreMath.cs            # Utilidades matemáticas + IRandomProvider determinista
│   ├── EconomyService.cs      # Faucets/sinks, licencias, progresión, objetivos y anti-softlock
│   ├── FishAI.cs              # Orquestador de IA de cada captura
│   ├── FishingBalanceConfig.cs# Parámetros centralizados de balanceo (calibrados por simulación)
│   ├── FishingPhysics.cs      # Físicas de tensión, desgaste, rocas, tentáculos y vuelco de kayak
│   ├── GameModels.cs          # Catálogo completo y PlayerState con índices O(1)
│   └── SaveService.cs         # Fachada de persistencia con debounce de escritura
├── Runtime/                   # Integración Unity, pantallas MVP y bucle de pesca
│   ├── Fishing/               # FishingSessionController, FishingModalities (Strategy), SonarController, FishingInputReader
│   ├── Persistence/           # JsonFileSaveRepository (escritura atómica .tmp + respaldo .bak)
│   ├── UI/                    # CanvasHierarchy (5 sub-Canvas), ScreenRouter, CoreMenu/Meta/Overlay Presenters
│   ├── EventBusBootstrapper.cs# Limpieza automática ante Domain Reload
│   ├── GameBootstrapper*.cs   # Composition Root único (Zero-Inspector Wiring)
│   └── UIHelper.cs            # Factoría uGUI con caché de sprites y fallbacks seguros
├── Juice/                     # AudioManager (DSP thread-safe + pool SFX) y FeedbackManager (VFX con Object Pooling)
└── Editor/                    # Art/AudioImportPostprocessor y SetupHelper (verificación batch)
```

---

## Fidelidad al GDD y Desviaciones Justificadas

El juego implementa íntegramente las 4 zonas, 4 modalidades, 14 especies, 4 Reyes de la Noche, catálogo de equipamiento (incluyendo *Daiwa Caldia Seabass* y *Daiwa Fuego LT*), prólogo/epílogo, diálogos de Mateo, clima, sonda, vuelco, rocas sumergidas y diagrama completo de pantallas definidos en `GDD - Night Cast _1_.pdf`.

Ajustes documentados tras las rondas de balanceo y playtesting:
1. **Multiplicador máximo de racha (`x5.0` en GDD → `x2.5` con paso `+0.1` en v1.1):** la simulación Monte Carlo mostró que `x5.0` rompía la progresión económica permitiendo comprar el equipo de Nivel 3 en menos de 10 minutos; reducir el tope a `x2.5` mantiene la emoción de encadenar rachas preservando el esfuerzo real.
2. **Umbral de rotura de caña (`150%` acción base → `125%` potencia efectiva con freno `≥98%`):** corrige un fallo detectado al combinar caña + carrete multiplicador + trenzado en Nivel 4, donde el umbral sobre acción base provocaba roturas injustas incluso con equipo óptimo.
3. **Rescate anti-softlock (*Ayuda de la Cofradía*):** añadido tras las pruebas de usuario para evitar bloqueos irreversibles si un jugador rompe su caña básica y queda sin dinero ni cebos (repara la caña inicial o entrega 5 Titas gratis sin regalar dinero).

---

## Documentación de la Entrega Final

- [Informe Complementario (tareas, horas y fidelidad al GDD)](Docs/INFORME_COMPLEMENTARIO.md)
- [Informe de Playtesting con Usuarios Reales](Docs/INFORME_PLAYTESTING.md)
- [Guion del Vídeo de Gameplay Completo (< 3 min)](Docs/GUION_VIDEO_FINAL.md)
