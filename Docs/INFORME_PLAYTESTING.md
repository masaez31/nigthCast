# Informe de Resultados de Playtesting — Night Cast: El Camino del Pescador

**Proyecto:** Night Cast: El Camino del Pescador (`GAME-17`)  
**Autor:** Miguel Ángel Sáez Rodríguez (MUIINF — ETSINF, UPV)  
**Versión evaluada:** Build pre-entrega → Build final `v1.1` (con todas las mejoras aplicadas)  

---

## 1. Metodología y Participantes

Se realizaron pruebas individuales con **4 usuarios reales** (10–15 minutos por sesión; primeros 5 minutos sin explicación previa para evaluar la intuición de la interfaz en Nivel 1, seguidos de pruebas en Niveles 2, 3 y 4 con *Modo Exhibición*):

| Participante | Perfil de jugador | Zonas probadas | Duración |
|---|---|---|---|
| **Tester 1 (T1)** | Jugador habitual de PC / indies (*Stardew Valley*, *Dredge*) | N1 Playa, N2 Espigón, N3 Acantilados | 15 min |
| **Tester 2 (T2)** | Jugador casual en portátil (uso principal de trackpad) | N1 Playa, Lonja/Garaje, N4 Kayak | 14 min |
| **Tester 3 (T3)** | Aficionado a juegos arcade y retos de reflejos | N1 a N4 + combates contra Jefes | 16 min |
| **Tester 4 (T4)** | Perfil casual / pruebas en demostración | N1 Playa, N3 Spinning y N4 Kayak | 11 min |

---

## 2. Puntos de Atasco Detectados y Mejoras Aplicadas

| # | Punto de atasco / problema observado | Severidad | Mejora aplicada en el build final |
|---|---|---|---|
| **1** | **Exploit de lance corto y clavado fuera de zona:** lanzar muy cerca daba piezas iguales con menos recogida, y clavar antes de la franja dorada no penalizaba. | Alta | Escalado de picada/espera/peso/Reyes por distancia (franja dorada profunda `≥75 m`) y 3 zonas reales de clavado (Dorado `+15 % €` / `-22 %` stamina; Rojo riesgo de escape inmediato y en combate). |
| **2** | **Spinning poco realista y caja de rocas visible:** en Nivel 3 el señuelo no se hundía y picaba siempre al llenar la barra; la caja de rocas rompía la inmersión. | Alta | Ocultada la caja visual (avisos tensos `¡A punto de enrocar!` por proximidad), hundimiento real del minnow si dejas de recoger y picada probabilística guiada por la *Vida del señuelo*. |
| **3** | **Corte accidental del sedal con Clic Derecho:** en peleas tensas, pulsar Clic Derecho por error cortaba la línea al instante y perdía la racha. | Alta | Implementada **doble confirmación segura** (`[Clic Der.]` arma alerta 2,5 s → `[C]` o segundo clic confirma), fiel al GDD. |
| **4** | **Dificultad al regular freno en trackpad (T2) y dudas sobre si lo hacían bien:** el scroll en portátil era impreciso y faltaban guías positivas en directo. | Media | Añadidos botones **`[-]`/`[+]`** de freno, **`[◄]`/`[►]`** en Kayak, **coach visual en directo** (`✓ Zona óptima`, `★ Pez fatigado`, franjas verdes/rojas) y bloqueo en vivo en la sonda. |
| **5** | **Ausencia de pausa, riesgo de softlock y fallos visuales menores:** faltaba menú de pausa/volúmenes, se podía quedar sin dinero ni cebos, y el pescador flotaba en Acantilados/Espigón. | Media | Añadido **Menú de Pausa (`ESC`)** con volúmenes independientes y controles, rescate **Ayuda de la Cofradía** (anti-softlock), recolocación pixel-perfect en Acantilados y Espigón y limpieza de transparencia en 10 sprites. |

---

## 3. Comentarios de los Usuarios y Propuestas de Mejora

- **Qué les gustó más:**
  - La atmósfera nocturna y el apartado sonoro: contraste entre música Lofi, voces dobladas en castellano (normalizadas) y el chirrido procedural de la carraca en combate.
  - Que cada uno de los 4 niveles aporte mecánicas distintas (tirones en Eging, hundimiento y recogida en Spinning, sonda y vuelco lateral del kayak en tormenta).
  - La sensación de tensión real con los *Reyes de la Noche*, las emboscadas y la tarjeta trofeo al capturar.
- **Qué les gustó menos (resuelto antes de entrega):**
  - Al principio costaba entender por qué escapaban algunos peces o cuándo pulsar `Espacio` (solucionado con las franjas de color y el coach visual en directo).
  - En los primeros intentos en Eging/Spinning sorprendía el enroque en el fondo (resuelto con la mini-barra de profundidad y los avisos previos de enroque).
- **Propuestas de mejora futuras (post-asignatura):**
  - Ranking online de récords de peso por especie y misiones diarias encargadas por Mateo.
  - Compilación nativa móvil (Android/iOS) aprovechando los controles táctiles ya integrados en el HUD.
