# Informe Complementario — Night Cast: El Camino del Pescador

**Proyecto:** Night Cast: El Camino del Pescador (`GAME-17`)  
**Autor:** Miguel Ángel Sáez Rodríguez *(entrega individual — alumno con dispensa académica)*  
**Asignatura:** Diseño y Desarrollo de Videojuegos (MUIINF — ETSINF, UPV)  
**Fecha de entrega:** 22 de diciembre de 2026  

---

## 1. Reparto de Tareas y Autoría

Al tratarse de un desarrollo **100 % individual** bajo dispensa académica, **Miguel Ángel Sáez Rodríguez** ha realizado en exclusividad todas las fases del ciclo de vida del videojuego: conceptualización y GDD, arquitectura de software en C#, motor físico de tensión e IA de peces, dirección y producción de activos 2D/audio/doblaje, interfaz uGUI completa, refactorización arquitectónica, balanceo matemático por simulación, pruebas con usuarios y documentación final.

---

## 2. Tiempo Total Dedicado por Grandes Bloques

| Bloque de trabajo | Entregables y tareas principales realizadas | Horas dedicadas | % Total |
|---|---|---:|---:|
| **1. Diseño y GDD** | Concepto, análisis competitivo, PEGI 3, diseño de los 4 niveles, 14 especies, economía de desgaste/rachas y mapa de pantallas | 14 h | 13,3 % |
| **2. Programación Core, Físicas e IA** | Motor de tensión (`FishingPhysics`), FSM + Strategy (`FishAI`, `FishingModalities`), `SonarController`, `EconomyService`, `EventBus` y guardado atómico | 30 h | 28,6 % |
| **3. Contenidos de autor (Arte y Audio)** | Fondos nocturnos (8), sprites pixel-art de especies/equipo/personajes (30+), música Lofi y jefe, SFX, doblaje ES y carraca procedural DSP | 18 h | 17,1 % |
| **4. GUI, HUD y Game Feel** | Flujo completo de 10 pantallas en 5 sub-Canvas, barra de tensión con umbrales, zona dorada de clavado, tarjeta trofeo, pausa/ajustes, caña curvada y clima | 20 h | 19,0 % |
| **5. Integración, Refactor y Balanceo** | Refactorización en 3 fases (MVP, pooling VFX/sonda, dirty-checking HUD, compresión de assets), simulación Monte Carlo de economía y verificación Roslyn/Unity | 13 h | 12,4 % |
| **6. Documentación, QA y Presentación** | Pruebas con usuarios reales, corrección de incidencias, póster A0 (XII Feria A&G), vídeo pitch, vídeo gameplay final y memorias | 10 h | 9,5 % |
| **TOTAL** | **Versión final completa y verificada (`Night Cast v1.1`)** | **105 h** | **100 %** |

---

## 3. Evolución desde la Entrega Preliminar y Fidelidad al GDD

### Ampliaciones sobre la entrega preliminar (MVP)
La entrega preliminar cubría el núcleo de Nivel 1 (Playa) y una demostración básica. La versión final completa **el 100 % del alcance del GDD**:
- **4 niveles jugables completos** con mecánicas exclusivas: Surfcasting (Playa), Eging con tirones rítmicos y desgarro de tentáculos (Espigón), Spinning con recogida activa, rocas sumergidas y saltos (Acantilados), y Alta Mar en Kayak con sonda circular, cono subacuático, tormenta eléctrica y vuelco lateral.
- **Progresión integral:** 14 especies (4 *Reyes de la Noche*), 4 cañas, 4 carretes, 3 sedales, 5 cebos/señuelos, 3 licencias, prólogo/epílogo narrados, diálogos doblados de Mateo, Cuaderno de Capturas, Resumen del Amanecer y Modo Libre en el Muro de Honor.
- **Ingeniería y rendimiento:** separación estricta `Core / Runtime / Juice`, Zero-Inspector Wiring, Object Pooling para VFX y blips de sonda, 0 asignaciones en frames estables de HUD, 0 errores/warnings en compilación Unity 6 y suite de 43 pruebas automatizadas de Core.

### Desviaciones justificadas respecto al GDD original
| Aspecto | GDD original | Versión final | Justificación técnica / de diseño |
|---|---|---|---|
| **Tope de racha** | `x1.0` hasta `x5.0` | `x1.0` hasta `x2.5` (paso `+0.1`) | La simulación económica detectó inflación excesiva con `x5.0`; `x2.5` mantiene la tensión de las rachas sin romper los precios de tienda. |
| **Rotura de caña** | `≥150%` acción base | `≥125%` potencia efectiva (freno `≥98%`) | Evita roturas falsas en Nivel 4 cuando se combinan carrete multiplicador y trenzado PE con el equipo adecuado. |
| **Rescate económico** | No contemplado | *Ayuda de la Cofradía* (sin dinero gratis) | Detectado en QA: impide un softlock irreversible si el jugador rompe la caña básica y queda con `< €9` y 0 cebos. |
