# Ojos Abisales

Fuente ISF para ossia score, pensada para proyectar dos ojos sobre un pez de estética abisal. Los graves dilatan la pupila y recorren el iris con un anillo de luz. Los agudos resaltan las fibras y el reflejo. Los dos ojos comparten el análisis de la música y conservan movimiento suave en silencio. La textura tiene fondo transparente fuera de las órbitas.

## En ossia score

1. Abre [Ojos Abisales.score](Ojos%20Abisales.score?raw=true) en ossia score 3.9.0. El ejemplo ya envía **Texture Out** por Spout a 1280 × 720 y 60 fps con el nombre **Ojos Abisales**. Si prefieres integrarlo en tu proyecto, arrastra [OjosAbisales.fs](Resource/ISF/OjosAbisales.fs?raw=true) desde el Explorador a la línea de tiempo de score.
2. Conecta la salida de audio de tu pista, o el canal de entrada de tu interfaz de audio, al puerto **spectrum** del shader. Score calcula la FFT en ese puerto a partir del audio. Para una pista local, mantén también su ruta de escucha si necesitas oírla por la salida de score.
3. Deja **testPulse** en **0** durante la presentación. Sin música, llévalo a **1** para comprobar la dilatación y el brillo. Ajusta **audioGain** con una sección fuerte de la mezcla y usa **audioMix** para limitar cuánto afecta la música a los ojos.
4. Pulsa **Play**. El intervalo del shader queda activo hasta que pulses **Stop** o dispares manualmente su final. En Arena, selecciona **Ojos Abisales** en **Sources > Spout Servers**. Si importaste sólo el shader, crea un dispositivo **Spout Output** en score y asígnalo en el desplegable **Texture Out** del inspector.

## Probar con el audio de Windows

Si tienes VB-CABLE, asigna **CABLE Input** como dispositivo de salida del navegador o reproductor en **Configuración > Sistema > Sonido > Mezclador de volumen**. En score, abre **Settings > Settings > Audio**, elige **WASAPI (miniaudio)** y selecciona **CABLE Output** en **Capture**. Añade el dispositivo **Audio** en **Device Explorer** y asigna **audio:/in/main** al puerto **spectrum**. Deja **testPulse** en **0**, reproduce música en esa aplicación y pulsa **Play** en score. Al enviar una aplicación a VB-CABLE, su audio puede dejar de salir por tus altavoces hasta que habilites el monitoreo o restaures su salida.

## Alineación sobre el pez

1. Activa **calibration** con un valor de **1**. Verás el contorno y el centro de cada ojo, en turquesa a la izquierda y ámbar a la derecha.
2. Con **outputMode = 0**, toma una mitad de la textura por ojo en **Advanced Output > Input Selection** de Arena. En **Output Transformation**, alinea cada mitad con su órbita y recorta los bordes a la forma física. La geometría y la posición del proyector determinan estas correcciones.
3. Devuelve **calibration** a **0**. Usa **gazeX** y **gazeY** para corregir la mirada, y **eyeOpening** para ajustar la apertura. Con **outputMode = 1** obtienes un solo ojo centrado, útil si quieres enviar cada ojo por separado.

| Control | Función |
|---|---|
| `pupilSize` | Tamaño de la pupila en reposo. |
| `gazeX`, `gazeY` | Desplazan la mirada sin mover la órbita. |
| `eyeOpening` | Apertura de los párpados. Cero cierra el ojo. |
| `motion` | Amplitud del movimiento orgánico. Cero fija la mirada. |
| `hueBlend` | Mezcla del turquesa al violeta. |

[Shaders ISF en score](https://ossia.io/score-docs/processes/shaders.html) · [Audio en vivo en score](https://ossia.io/score-docs/common-practices/4-audio.html#using-live-audio-input) · [Spout en score](https://ossia.io/score-docs/devices/spout-device.html)
