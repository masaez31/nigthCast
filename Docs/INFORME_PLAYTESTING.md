# Informe de Resultados de Playtesting — Night Cast: El Camino del Pescador

**Proyecto:** Night Cast: El Camino del Pescador (`GAME-17`)  
**Autor:** Miguel Ángel Sáez Rodríguez (MUIINF — UPV)  
**Versión evaluada:** Build pre-entrega → Build final `v1.0` (con mejoras aplicadas)  

---

## 1. Metodología y Participantes

Se realizaron sesiones individuales de prueba con **4 usuarios reales** (duración media: 12–15 minutos por participante, sin explicación previa de controles durante los primeros 5 minutos para medir la claridad de la interfaz y el aprendizaje en Nivel 1, seguido de pruebas dirigidas en Niveles 2, 3 y 4 con *Modo Exhibición*):

| Tester | Perfil de jugador | Zonas probadas | Duración |
|---|---|---|---|
| **U1** *(confirmar iniciales/perfil)* | Jugador habitual de PC / indies (*Stardew Valley*, *Dredge*) | N1 Playa, N2 Espigón, N3 Acantilados | 15 min |
| **U2** *(confirmar iniciales/perfil)* | Jugador casual en portátil (uso principal de trackpad) | N1 Playa, Lonja/Garaje, N4 Kayak | 14 min |
| **U3** *(confirmar iniciales/perfil)* | Aficionado a juegos arcade / acción | N1 a N4 + combates contra Jefes | 16 min |
| **U4** *(confirmar iniciales/perfil)* | Perfil no gamer / pruebas en estand de la XII Feria A&G | N1 Playa y N4 Kayak | 10 min |

---

## 2. Puntos de Atasco Detectados y Mejoras Aplicadas

| # | Punto de atasco / problema observado | Severidad | Mejora implementada en la versión final |
|---|---|---|---|
| **1** | **Corte accidental del sedal con Clic Derecho:** durante peleas intensas, 2 testers pulsaron Clic Derecho sin querer y perdieron un jefe y su racha al instante. | Alta | Implementada **doble confirmación segura** (fiel al GDD): el primer Clic Derecho arma una alerta de 2,5 s (`¿CONFIRMAR CORTE? [C / Clic Der.]`) y requiere `[C]` o segundo clic para cortar. |
| **2** | **Dificultad para ajustar el freno con trackpad de portátil (U2):** el gesto de scroll resultaba impreciso al regular la estrella del freno en combate. | Alta | Añadidos **botones clicables `[-]` y `[+]`** junto al indicador de freno en el HUD de combate (además de rueda y teclas `W`/`S`) y controles `[◄]` / `[►]` para Kayak. |
| **3** | **Ventana de "Clavado Perfecto" poco legible:** los jugadores pulsaban `Espacio` nada más ver el cartel sin saber por qué obtenían *Bien* en lugar de *Perfecto*. | Media | Añadida **franja dorada visual (`42%–78%`)** dentro de la barra de picada con etiqueta *Zona Dorada = Clavado Perfecto*. |
| **4** | **Dudas sobre cuándo se cansaba el pez y qué hacer a continuación en el Puerto:** faltaba ver el desgaste de energía del pez y el próximo hito de progresión. | Media | Añadidas **barra de stamina del pez**, marcadores fijos de tensión (`75%` crítico / `100%` rotura), **tarjeta trofeo con sprite al capturar** y banner dinámico de **Próximo Objetivo** en Puerto Base. |
| **5** | **Ausencia de menú de Pausa y consulta de controles en partida:** al olvidar la tecla `[E]` en Eging o querer bajar solo la música, debían salir de la noche. | Media | Implementado **Menú de Pausa (`ESC` / `II Pausa`)** que congela la partida, muestra la guía completa de controles y ofrece sliders independientes de *Música* y *Efectos/Voces*. |
| **6** | **Posible bloqueo económico y economía inicial demasiado permisiva:** era fácil enriquecerse abusando de freno al 0% o, en el extremo contrario, quedarse sin fondos ni cebos. | Alta | Rebalanceo integral (freno mínimo efectivo, tiempos de picada y curva de precios calibrados) + **Ayuda de la Cofradía** de Mateo (repara caña básica o da 5 Titas si hay quiebra total, sin regalar dinero). |
| **7** | **En Eging (N2) algunos jugadores hacían Clic Izquierdo esperando dar el tirón:** solo respondía la tecla `[E]`. | Baja | Habilitado **Clic Izquierdo además de `[E]`** para ejecutar tirones rítmicos en Eging, igualando la especificación del GDD. |

---

## 3. Comentarios de los Usuarios y Propuestas Futuras

- **Qué les gustó más:**
  - La atmósfera nocturna y el contraste sonoro entre el oleaje Lofi, las voces en castellano de Mateo y el chirrido metálico de la carraca cuando el pez embiste.
  - Que cada zona cambie realmente cómo se juega (el pajarito que se hunde en el espigón y el radar/vuelco del kayak en tormenta sorprendieron muy positivamente).
  - La sensación de tensión real cuando aparece un *Rey de la Noche* o salta una emboscada inesperada.
- **Qué les gustó menos (antes de las correcciones):**
  - El texto de controles quedaba oculto si cerrabas el diálogo de Mateo rápido (resuelto con el Menú de Pausa y recordatorios en HUD).
  - En el primer intento de Eging se les enganchó el pajarito en el fondo muy rápido (suavizado el feedback visual rojo y habilitado clic izquierdo).
- **Propuestas de mejora para versiones futuras (post-asignatura):**
  - Modo competición/ranking online de récords de peso por especie.
  - Compilación nativa móvil (Android/iOS) aprovechando los controles táctiles ya preparados en el HUD.
  - Ciclo de misiones diarias encargadas por Mateo en la lonja.
