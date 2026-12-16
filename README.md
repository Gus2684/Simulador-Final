# Simulador Industrial 3D — Celda de Estirado-Soplado PET LeBao (L-BS511)

Simulador interactivo en primera persona que reproduce la operación completa de una celda semiautomática de estirado-soplado de bidones PET de 5 galones, integrada por un **Horno Infrarrojo LeBao** y una **Sopladora LeBao L-BS511**.

Está diseñado para practicar el procedimiento operativo estándar, el control de variables térmicas y neumáticas, la prevención de riesgos (EPP y seguridad bimanual) y la identificación de defectos de calidad en planta.

---

## ¿Qué podés hacer en el simulador?

### Operación del Horno Infrarrojo LeBao
- **Control de 12 zonas de temperatura (PID `A` a `L`)** distribuidas en 3 niveles (cuello, cuerpo y base), con lecturas en tiempo real (`PV` actual y `SV` objetivo) tanto en las pantallas 3D del tablero como en un **panel 2D interactivo** con botones `-`/`+`, deslizadores y accesos rápidos (*Perfil óptimo 105 °C*, *+5 °C*, *-5 °C*).
- **Encendido independiente** de calefactores infrarrojos (Perilla 1) y cadena transportadora (Perilla 2).
- **Recorrido continuo con auto-reposición**: las preformas giran y avanzan por el túnel infrarrojo calentándose progresivamente; al retirar una preforma lista, el husillo vacío vuelve a la entrada y se repone automáticamente con una preforma fría nueva.
- **Manejo de atascos**: cargar una preforma torcida (o que ocurra un incidente) detiene la cadena, quema la preforma y exige retirarla con guantes para reanudar el proceso.

### Operación de la Sopladora LeBao L-BS511
- **Controlador BF541 funcional**: alternar modo `AUTO` / `MANUAL`, limpiar alarmas (`CLEAR`), reiniciar ciclo (`RESET`) y ajustar tiempos de pre-soplado, alta presión y escape.
- **Revisión y calibración neumática**: lectura de manómetros de baja presión (`0.8–1.0 MPa` óptimos) y alta presión (`2.5–3.5 MPa` óptimos), más válvula reguladora de aire comprimido y parada de emergencia (`STOP`).
- **Arranque bimanual obligatorio**: el ciclo solo inicia si accionás simultáneamente ambos botones verdes (izquierdo y derecho) con tus dos manos; presionar solo uno dispara una alerta de seguridad.
- **Ciclo completo animado**: cierre de molde → sellado y descenso de varilla → pre-soplado → soplado de alta presión → escape de aire → apertura de molde.
- **Recuperación ante bloqueos**: si surge un error mientras ya cargaste una preforma en la sopladora, podés retirarla del molde y depositarla en la bandeja de **Preformas Enfriadas**.

### Control de Calidad y Estaciones de Planta
- **Inspección visual y diagnóstico**: cada bidón terminado refleja en su transparencia, color y forma los parámetros reales con los que se fabricó. Al clasificarlo se muestra un informe detallado con causa raíz, acción correctiva y telemetría del ciclo.
- **Estaciones con capacidad ilimitada**: estación de **Guantes EPP**, cajón de **Preformas Frías**, bandeja de **Preformas Enfriadas**, mesa **Apto** y estación **Descarte**.

### Modos de uso y Audio Industrial
- **Modo Tutorial Guiado (13 pasos)**: te acompaña con una flecha indicadora 3D (y flecha direccional en el borde de la pantalla si el objetivo queda detrás) a través de toda la puesta en marcha, la producción del primer bidón y un recorrido práctico por las 6 fallas más frecuentes. Podés avanzar paso a paso o saltearlo en cualquier momento.
- **Jornada Normal**: producción continua con reloj de turno acelerado (`x60`), contadores de bidones conformes/fallidos, puntajes de **Seguridad**, **Calidad** y **Tiempo**, e incidentes aleatorios en planta resaltados en rojo para detectar y resolver en vivo.
- **Menú desplegable de simulación de fallas**: permite provocar fallas a voluntad (baja presión, descalibración PID, sobrecalentamiento o atasco) o restaurar condiciones óptimas para demostraciones.
- **Audio ambiental industrial**: sonido continuo de compresores, zumbido térmico del horno, golpes mecánicos de molde, descargas neumáticas de aire comprimido y alertas sonoras (silenciable con `M`).

---

## Defectos de calidad simulados

| Resultado | Causa principal | Cómo se ve el bidón |
|---|---|---|
| **Apto (Conforme)** | Temperatura `95–125 °C` equilibrada, traspaso `<6 s` y alta presión `≥2.2 MPa` | Azul PET transparente uniforme y forma correcta |
| **Blanqueamiento (Pearlescence)** | Temperatura baja (`<95 °C`) o retiro antes de estabilizar `PV = SV` | Opaco blanquecino por estirado en frío |
| **Cristalización / Reventón** | Temperatura excesiva (`>125 °C`) | Lechoso/amarronado, deformado/roto, con sonido de reventón |
| **Espesor desparejo / Base descentrada** | Gran diferencia (`>16 °C`) entre zonas PID superiores e inferiores | Forma asimétrica y base inclinada |
| **Enfriamiento por demora** | Demora mayor a `6 s` en el traspaso del horno al molde | Deformación lateral asimétrica |
| **Presión insuficiente** | Alta presión menor a `2.2 MPa` | Bidón parcialmente inflado y sin definición |
| **Preforma quemada** | Carga torcida o atasco en el horno | Preforma carbonizada (debe descartarse en Descarte) |

---

## Controles

| Tecla / Acción | Función |
|---|---|
| `W A S D` o Flechas | Moverse por la celda |
| `Mouse` | Mirar alrededor |
| `Ctrl` | Agacharse |
| `E` | Interactuar con controles de máquina (perillas, panel PID, teclas BF541, válvula neumática, manómetros, STOP y estación EPP) |
| `Clic Izquierdo` | Usar **Brazo Izquierdo** (tomar/depositar preformas o bidones, presionar Botón Verde Izquierdo) |
| `Clic Derecho` | Usar **Brazo Derecho** (tomar/depositar preformas o bidones, presionar Botón Verde Derecho) |
| `Clic Izq + Clic Der` | Accionamiento bimanual simultáneo frente a los botones verdes de la sopladora |
| `R` | Cargar una preforma torcida en un husillo vacío (para provocar atasco) |
| `G` | Equipar o quitar guantes térmicos EPP |
| `F` | Alternar entre **Tutorial Guiado** y **Jornada Normal** |
| `M` | Silenciar o activar el sonido ambiental y efectos |
| `Alt` | Mostrar u ocultar el cursor del mouse para hacer clic en botones de la pantalla |
| `ESC` | Cerrar el panel de configuración de temperaturas |
| `1` / `2` / `3` / `4` | Atajos rápidos para simular fallas (1: baja presión, 2: falla PID, 3: atasco en horno, 4: restaurar condiciones óptimas) |

---

## Cómo descargar y ponerlo en práctica

1. **Descargá el simulador**: ingresá a la sección **Releases** de este repositorio y descargá el archivo comprimido `.zip` de la última versión para Windows.
2. **Descomprimí la carpeta completa**: extraé todo el contenido del `.zip` en una carpeta de tu PC.
   > **Importante:** no muevas el archivo `.exe` fuera de la carpeta extraída; debe permanecer junto a la carpeta `*_Data` y los archivos `.dll` que lo acompañan.
3. **Iniciá el simulador**: hacé doble clic en el ejecutable (`.exe`).
   - Si Windows muestra el aviso de *SmartScreen* por aplicación no firmada, hacé clic en **Más información** → **Ejecutar de todas formas**.
4. **Primeros pasos dentro de la simulación**:
   - Al entrar comenzás en el **Modo Tutorial Guiado**: seguí las indicaciones del panel derecho y la flecha 3D para equiparte los guantes (`G`), revisar la neumática, encender el horno, transferir tu primera preforma caliente en menos de 5 segundos, accionar el soplado bimanual y clasificar el bidón.
   - Si ya conocés el proceso y querés ir directo a producir con incidentes reales de turno, presioná **`Alt`** para liberar el cursor y hacé clic en **SALTAR TUTORIAL** (o presioná **`F`**).
   - Para cerrar el simulador en cualquier momento, podés usar **`Alt + F4`**.

