# Ojos Abisales

Fuente ISF para ossia score con seis rostros animados, ojos reactivos y fondo transparente para mapping.

## En ossia score

1. Abre [Ojos Abisales.score](Ojos%20Abisales.score?raw=true) en ossia score 3.9.0. El ejemplo ya envía **Texture Out** por Spout a 1280 × 720 y 60 fps con el nombre **Ojos Abisales**. Si prefieres integrarlo en tu proyecto, arrastra [OjosAbisales.fs](Resource/ISF/OjosAbisales.fs?raw=true) desde el Explorador a la línea de tiempo de score.
2. Conecta la salida de audio de tu pista, o el canal de entrada de tu interfaz de audio, al puerto **spectrum** del shader. Score calcula la FFT en ese puerto a partir del audio. Para una pista local, mantén también su ruta de escucha si necesitas oírla por la salida de score.
3. Ajusta **audioGain** con una sección fuerte de la mezcla y usa **audioMix** para limitar cuánto afecta la música a los ojos. Deja **testPulse** en **0** para usar sólo el audio.
4. Pulsa **Play**. El intervalo sigue activo hasta que pulses **Stop** o dispares manualmente su final. En Arena, selecciona **Ojos Abisales** en **Sources > Spout Servers**. Si importaste sólo el shader, crea un dispositivo **Spout Output** en score y asígnalo en **Texture Out**.

## Rostros y ondas de color

Elige el rostro en **faceType**. Para ver el gato, selecciona **Gato**. Activa **eyesOnly** para proyectar solo los ojos del tipo elegido y usar **outputMode**. Desactívalo para volver al rostro completo. Con el rostro activo, **eyeScale** escala toda la cabeza, **positionX** y **positionY** la desplazan y **eyeSeparation** ajusta los ojos dentro de la cara.

- **ornaments** ajusta la opacidad de los abanicos laterales o del halo y el cuello de Humano. En 0 quedan ocultos para proyectar solo la silueta del rostro. En 0.75 acompañan el movimiento del audio. En Pez, Gato, Ajolote, Cabra y Pulpo, el abanico tiene tres capas de plumas. Cuando la onda alcanza la base de cada pluma, la luz recorre sus nervaduras hasta la punta y pasa a las filas exteriores. Las escamas y los pétalos quedan sobre la cara. El modo **eyesOnly** siempre los oculta.
- **waveStyle** elige el diseño de cada onda. **Fusión** viene seleccionado y abre una corona de pétalos que deja escamas iridiscentes a su paso. **Mandala** dibuja dos hileras de pétalos largos. **Escamas** enciende arcos superpuestos. Los tres diseños se expanden desde el centro, siguen el relieve del rostro y dejan el iris libre para **irisMandala**.
- **kickWaves** regula la intensidad de la onda. Empieza en 0.8 y se apaga en 0. Cada ataque de graves inicia una expansión de 0.64 segundos. Se pueden superponer hasta cuatro ondas. Los medios ensanchan los pétalos y los agudos realzan los destellos. Otros ataques de subgraves también pueden disparar el efecto.
- Para probar las ondas sin música, desactiva **eyesOnly**, deja **audioMix** en 0.85, pon **testBand** en 0 y alterna **testPulse** entre 0 y 1. Devuélvelo a 0 para escuchar la entrada de audio.
- **windStrength** regula el viento de 0 a 1. Prueba 0.65 para una brisa continua o 0 para inmovilizar el pelo y los bigotes.
- **windDirection** inclina los mechones a la izquierda en −1 y a la derecha en 1. En 0 solo ondulan.
- Los graves intensifican las ráfagas, los medios ondulan el pelo y los agudos iluminan las fibras. El rostro suaviza los cambios de banda con una entrada gradual y una salida más lenta. Los disparos de parpadeo y dilatación conservan su ritmo. Para probar sin música, sube **testPulse**, recorre **testBand** de 0 a 1 y devuelve **testPulse** a 0 al terminar.
- Los controles de mirada, parpadeo, pupila, color y mándalas siguen actuando sobre los ojos.

## Tipos de rostro

El selector **faceType** tiene seis opciones. **Ajolote** ocupa el lugar de Reptil en la posición 3 (cuarta opción). La luz se calcula en tiempo real a partir del relieve de cada superficie. El shader incluye todos los diseños y funciona sin texturas externas.

| Tipo | Diseño |
|---|---|
| Pez | La mandíbula del pez abisal se abre con los graves. Se iluminan las branquias y los colmillos, y el señuelo oscila sobre la frente. |
| Gato | Orienta las orejas, entrecierra los ojos y levanta los bigotes. La diadema destella sobre el pelaje al viento. |
| Humano | Arquea las cejas, eleva los pómulos y mueve los labios. Puntos de luz siguen las cejas. El halo se expande con el bombo y **motion** regula la ondulación incluso sin música. |
| Ajolote | Frente turquesa, hocico dorado y ojos pequeños y oscuros. Los graves mueven la mandíbula y las patas delanteras. Las seis branquias rosadas se mecen y se iluminan al paso de las ondas. Pon **ornaments** en 0 para ocultar las plumas y conservar las branquias. |
| Cabra | Levanta las orejas, abre los ollares y mueve el hocico. Un destello recorre la espiral de los cuernos y el disco solar pulsa. |
| Pulpo | Manto de pigmento en espiral, pupila en W y ocho brazos curvos con ventosas. Las gotas de color se mueven con los brazos. |

**Gato**, **Humano** y **Cabra** tienen párpados. **Pez**, **Ajolote** y **Pulpo** conservan la apertura natural al cambiar **`eyeOpening`** o **`audioBlink`**.

**motion** ajusta los gestos en reposo y **audioActions** regula su respuesta a la música. Los graves mueven la mandíbula o el manto, los medios modulan la sonrisa o la ondulación y los agudos acentúan las orejas, las cejas y los reflejos. Para ver los gestos con menos ondas, baja **kickWaves**. En **eyesOnly** se mantienen únicamente los ojos del tipo elegido.

## Mirada, parpadeo y color

| Banda dominante | Mirada y detalle | Color con `autoColor = 1` |
|---|---|---|
| Graves | Abajo a la izquierda, pupila más amplia y anillo de luz. | Rojo |
| Medios | A la derecha, con más ondulación en las fibras. | Verde |
| Agudos | Hacia arriba, con más brillo en las fibras y el reflejo. | Azul |

- **`audioGaze`** ajusta cuánto se mueve la mirada con el sonido. La desviación aumenta con el nivel y mezcla direcciones cuando coinciden varias bandas. **`gazeX`** y **`gazeY`** siguen sirviendo para orientar los ojos.
- **`audioActions`** añade recorridos suaves con la energía de graves y medios, vistazos breves en distintas direcciones con los ataques y pulsos de pupila y brillo. En **0** quedan los movimientos base de cada banda.
- Activa **`randomLook`** para que ambos ojos den vistazos ocasionales y vuelvan a la mirada base, incluso en silencio. **`randomInterval`** ajusta el intervalo aproximado entre vistazos, de **2 a 12 segundos**.
- **`dropDilation`** viene apagado. Actívalo para que la pupila crezca durante aproximadamente un segundo cuando un ataque fuerte de graves sigue a una bajada breve de graves. Para probarlo sin música, pon **`testBand`** en **0**, deja **`testPulse`** en **0** durante un segundo y súbelo de golpe.
- **`audioBlink`** viene en **0**. En **Gato**, **Humano** y **Cabra**, súbelo para que los ataques fuertes cierren brevemente los ojos. En **1** el parpadeo puede cerrarlos por completo.
- **`irisColor`** abre el selector manual. Para usar exactamente ese color, pon **`autoColor`** y **`hueBlend`** en **0**. **`autoColor`** mezcla los colores de las bandas según la música y vuelve al color manual cuando baja la energía.
- Activa **`irisMandala`** para dibujar una mándala dentro del iris. La entrada se traza de adentro hacia afuera en unos tres segundos. Después, nuevas rosetas nacen junto a la pupila, se expanden y se desvanecen en el borde, incluso en silencio. Los graves amplían la onda, los medios abren los pétalos y los agudos resaltan los puntos exteriores.
- Activa **`irisIridescent`** para que el color recorra el iris como un reflejo nacarado. Funciona con la textura normal y con la mándala. Toma como base **`irisColor`** o la mezcla de **`autoColor`**.
- Para probar sin música, pon **`autoColor`** y **`testPulse`** en **1**. Cambia **`testBand`** entre **0**, **0.5** y **1**. Para probar el parpadeo, sube **`audioBlink`**, devuelve **`testPulse`** a **0**, espera un segundo y súbelo de golpe.

## Probar con el audio de Windows

Con VB-CABLE, asigna **CABLE Input** como salida del navegador o reproductor en **Configuración > Sistema > Sonido > Mezclador de volumen**. En score, abre **Settings > Settings > Audio**, elige **WASAPI (miniaudio)** y selecciona **CABLE Output** en **Capture**. Añade un dispositivo **Audio** en **Device Explorer** y asigna **audio:/in/main** a **spectrum**. Reproduce música y deja **testPulse** en **0**.

Para escuchar al mismo tiempo, abre **Configuración > Sistema > Sonido > Más opciones de configuración de sonido**. En la pestaña **Grabación**, abre **CABLE Output > Propiedades > Escuchar**. Activa **Escuchar este dispositivo** y elige tus **Auriculares** en **Reproducir mediante este dispositivo**. Deja **CABLE Input** como la salida de la aplicación musical.

## Si se congela la imagen en Arena

Si el contador de score avanza y tanto **Composition Monitor** como **Preview Monitor** repiten el mismo cuadro, comprueba que **Texture Out** apunte a **Spout Out:/** y que el clip activo en Arena sea **Ojos Abisales**.

Para recuperar la salida en score 3.9.1, deja Arena abierta. El procedimiento vuelve al inicio del intervalo y puede interrumpir la proyección. Si estás en directo, cambia primero a una capa de respaldo.

1. Pulsa **Stop** (■) en score. Con la reproducción activa, la opción de reconexión está deshabilitada.
2. En **Device Explorer**, haz clic derecho en **Spout Out** y elige **Reconnect**.
3. Pulsa **Play** (▶) en score. Dale tiempo al emisor para reconectarse y comprueba el movimiento en ambos monitores de Arena. Con **Pez**, **motion** en 0.45 y **eyesOnly** desactivado, el señuelo se mueve incluso en silencio.

Si el rostro se mueve pero las ondas no reaccionan, comprueba la entrada **spectrum** y usa **testPulse** como se explica arriba. Si score deja de responder, protege tus cambios sin guardar antes de reiniciarlo.

## Alineación sobre el pez

Activa **eyesOnly** para ajustar las órbitas de forma independiente del rostro.

1. Activa **calibration** con un valor de **1**. Verás el contorno y el centro de cada ojo, en turquesa a la izquierda y ámbar a la derecha.
2. Ajusta **eyeScale** para cambiar el tamaño de las órbitas. Con **positionX** y **positionY** puedes moverlas juntas. **eyeSeparation** controla la distancia entre centros como fracción del ancho de imagen. Ajusta estos controles mirando las guías.
3. Con **outputMode = 0**, selecciona la región de cada ojo en **Advanced Output > Input Selection** de Arena. En **Output Transformation**, alinea cada región con su órbita y recorta los bordes a la forma física.
4. Devuelve **calibration** a **0**. Usa **gazeX** y **gazeY** para corregir la mirada. Con **outputMode = 1** obtienes un solo ojo, con tamaño y posición ajustables.

| Control | Función |
|---|---|
| `eyeScale` | Escala de ambos ojos. **1** conserva el tamaño original. |
| `positionX`, `positionY` | Mueven las órbitas. Cero centra el conjunto, positivo mueve a la derecha o hacia arriba. |
| `eyeSeparation` | Distancia horizontal entre centros. **0.494** conserva la separación original. |
| `pupilSize` | Tamaño de la pupila en reposo. |
| `gazeX`, `gazeY` | Desplazan la mirada sin mover la órbita. |
| `eyeOpening` | Apertura de los párpados en Gato, Humano y Cabra. Cero cierra el ojo. |
| `motion` | Amplitud del movimiento orgánico. Cero fija la mirada. |
| `hueBlend` | Mezcla el color manual hacia el violeta. |

[Shaders ISF en score](https://ossia.io/score-docs/processes/shaders.html) · [Audio en vivo en score](https://ossia.io/score-docs/common-practices/4-audio.html#using-live-audio-input) · [Spout en score](https://ossia.io/score-docs/devices/spout-device.html)
