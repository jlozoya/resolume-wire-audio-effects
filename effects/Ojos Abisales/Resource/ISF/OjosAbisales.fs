/*{
  "ISFVSN": "2",
  "CREDIT": "Fereachlv",
  "DESCRIPTION": "Ojos reactivos y rostro de gato con pelaje al viento.",
  "CATEGORIES": ["Generator"],
  "ALPHA": "premultiplied",
  "PASSES": [
    {"TARGET":"envelope","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"activity","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"gesture","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"dropState","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"mandalaState","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {}
  ],
  "INPUTS": [
    {"NAME":"spectrum","LABEL":"Entrada de audio","TYPE":"audioFFT","MAX":512},
    {"NAME":"audioGain","LABEL":"Sensibilidad","TYPE":"float","DEFAULT":16,"MIN":1,"MAX":64},
    {"NAME":"audioMix","LABEL":"Respuesta al audio","TYPE":"float","DEFAULT":0.85,"MIN":0,"MAX":1},
    {"NAME":"testPulse","LABEL":"Prueba manual","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"pupilSize","LABEL":"TamaÃ±o de pupila","TYPE":"float","DEFAULT":0.48,"MIN":0,"MAX":1},
    {"NAME":"gazeX","LABEL":"Mirada horizontal","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"gazeY","LABEL":"Mirada vertical","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"eyeOpening","LABEL":"Apertura","TYPE":"float","DEFAULT":0.95,"MIN":0,"MAX":1},
    {"NAME":"motion","LABEL":"Movimiento","TYPE":"float","DEFAULT":0.45,"MIN":0,"MAX":1},
    {"NAME":"hueBlend","LABEL":"Turquesa a violeta","TYPE":"float","DEFAULT":0.1,"MIN":0,"MAX":1},
    {"NAME":"outputMode","LABEL":"Ojos: par a uno","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"calibration","LABEL":"GuÃ­as de alineaciÃ³n","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"audioGaze","LABEL":"Mirada reactiva","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"audioBlink","LABEL":"Parpadeo reactivo","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"irisColor","LABEL":"Color del iris","TYPE":"color","DEFAULT":[0.025,0.96,0.73,1]},
    {"NAME":"autoColor","LABEL":"Color automÃ¡tico RGB","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"testBand","LABEL":"Prueba: graves, medios, agudos","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"eyeType","LABEL":"Tipo de ojo","TYPE":"long","VALUES":[0,1,2,3,4,5],"LABELS":["Pez","Gato","Humano","Reptil","Cabra","Pulpo"],"DEFAULT":0},
    {"NAME":"audioActions","LABEL":"Acciones musicales","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"randomLook","LABEL":"Miradas aleatorias","TYPE":"bool","DEFAULT":false},
    {"NAME":"randomInterval","LABEL":"Intervalo de miradas (s)","TYPE":"float","DEFAULT":4,"MIN":2,"MAX":12},
    {"NAME":"dropDilation","LABEL":"Dilatar pupila en el drop","TYPE":"bool","DEFAULT":false},
    {"NAME":"irisMandala","LABEL":"MÃ¡ndalas en el iris","TYPE":"bool","DEFAULT":false},
    {"NAME":"irisIridescent","LABEL":"Colores iridiscentes","TYPE":"bool","DEFAULT":false},
    {"NAME":"eyeScale","LABEL":"TamaÃ±o de los ojos","TYPE":"float","DEFAULT":1,"MIN":0.25,"MAX":1.65},
    {"NAME":"positionX","LABEL":"PosiciÃ³n horizontal","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"positionY","LABEL":"PosiciÃ³n vertical","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"eyeSeparation","LABEL":"SeparaciÃ³n entre centros","TYPE":"float","DEFAULT":0.494,"MIN":0,"MAX":0.90},
    {"NAME":"catFace","LABEL":"Rostro de gato","TYPE":"bool","DEFAULT":false},
    {"NAME":"windStrength","LABEL":"Intensidad del viento","TYPE":"float","DEFAULT":0.65,"MIN":0,"MAX":1},
    {"NAME":"windDirection","LABEL":"DirecciÃ³n del viento","TYPE":"float","DEFAULT":1,"MIN":-1,"MAX":1}
  ]
}*/

int selectedEye() { return catFace ? 1 : eyeType; }

float energy(float rawLevel) {
    float level = max(rawLevel * audioGain - 0.025, 0.0);
    return level / (1.0 + level);
}

float bandPeak(vec2 size, vec2 range) {
    float first = clamp(ceil(range.x * size.x), 1.0, size.x - 1.0);
    float last = clamp(ceil(range.y * size.x) - 1.0, first, size.x - 1.0);
    float peak = 0.0;
    for (float bin = first; bin <= last; bin += 1.0) {
        float u = (bin + 0.5) / size.x;
        float left = IMG_NORM_PIXEL(spectrum, vec2(u, 0.5 / size.y)).r;
        float right = IMG_NORM_PIXEL(spectrum, vec2(u, 1.0 - 0.5 / size.y)).r;
        peak = max(peak, max(left, right));
    }
    return energy(peak);
}

vec3 readBands() {
    // One FFT row per channel. Skip DC and use the louder stereo channel.
    vec2 size = IMG_SIZE(spectrum);
    if (size.x < 2.0 || size.y < 1.0) return vec3(0.0);
    return vec3(bandPeak(size, vec2(0.002, 0.021)),
                bandPeak(size, vec2(0.021, 0.09)),
                bandPeak(size, vec2(0.09, 0.36)));
}

vec3 activeBands(vec3 bands) {
    vec3 test = max(vec3(0.0), 1.0 - abs(vec3(0.0, 0.5, 1.0) - testBand) * 2.0);
    return audioMix * max(bands, testPulse * test);
}

float peakBand(vec3 bands) {
    return max(bands.x, max(bands.y, bands.z));
}

float lookHash(float seed) {
    return fract(sin(seed * 53.127 + 4.719) * 43758.5453);
}

vec2 lookDirection(float index) {
    float angle = index * 0.785398163;
    return vec2(cos(angle), sin(angle));
}

vec2 randomGaze(float time) {
    if (!randomLook) return vec2(0.0);
    float cycle = floor(time / randomInterval);
    float offset = 0.15 + (randomInterval - 1.3) * lookHash(cycle + 2.0);
    float elapsed = mod(time, randomInterval) - offset;
    float amount = smoothstep(0.0, 0.16, elapsed)
                 * (1.0 - smoothstep(0.46, 0.98, elapsed));
    float index = floor(lookHash(cycle + 31.0) * 8.0);
    return lookDirection(index) * vec2(0.28, 0.21) * amount;
}

const float glanceDuration = 0.56;

vec3 updateGesture(vec3 previous, float level, float dt) {
    float average = mix(previous.x, level, 1.0 - exp(-dt / 0.48));
    float remaining = max(0.0, previous.y - dt);
    float direction = previous.z;
    if (audioActions > 0.0 && remaining <= 0.0 && level > 0.18 && level - previous.x > 0.11) {
        remaining = glanceDuration;
        direction = mod(direction + 1.0 + floor(lookHash(TIME * 3.7) * 5.0), 8.0);
    }
    return vec3(average, remaining, direction);
}

float glanceAmount(float remaining) {
    float elapsed = glanceDuration - remaining;
    return smoothstep(0.0, 0.080, elapsed)
         * (1.0 - smoothstep(0.24, glanceDuration, elapsed));
}

vec2 musicalGaze(vec3 bands, float level) {
    // Bass looks down-left, mids look right, highs look up.
    vec2 direction = mat3x2(-0.33, -0.17, 0.34, 0.015, 0.055, 0.28) * bands;
    return audioGaze * smoothstep(0.035, 0.58, level)
         * direction / max(0.001, dot(bands, vec3(1.0)));
}

vec2 accentGaze(vec3 bands, vec2 accent, float time) {
    vec2 glide = vec2(0.095 * bands.y * sin(time * 2.7),
                      0.065 * bands.x * cos(time * 2.0));
    vec2 glance = lookDirection(accent.y) * vec2(0.25, 0.18) * glanceAmount(accent.x);
    return audioGaze * audioActions * (glide + glance);
}

vec3 irisTint(vec3 bands, float level) {
    vec3 manualTint = mix(irisColor.rgb, vec3(0.60, 0.24, 1.0), hueBlend);
    vec3 weights = pow(bands, vec3(1.8));
    vec3 rgbTint = mat3(1.0, 0.10, 0.04,
                        0.12, 1.0, 0.14,
                        0.11, 0.37, 1.0) * weights;
    rgbTint /= max(0.001, peakBand(rgbTint));
    return mix(manualTint, rgbTint, autoColor * smoothstep(0.025, 0.22, level));
}

vec3 iridescentTint(vec3 baseTint, float radius, float theta, float time, float treble) {
    if (!irisIridescent) return baseTint;
    // Vary the color across the curved iris and move the reflection over time.
    float phase = 0.37 * radius + 0.17 * cos(theta - 0.42 * time)
                + 0.10 * sin(2.0 * theta + 0.28 * time) + 0.12 * time;
    vec3 interference = 0.52 + 0.48 * cos(6.2831853 * (phase + vec3(0.0, 0.67, 0.33)));
    return mix(baseTint, interference, 0.74 + 0.17 * treble);
}

float mandalaLine(float distance, float width, float pixel) {
    return 1.0 - smoothstep(width, width + 1.6 * pixel, abs(distance));
}

vec2 mandalaWave(float radius, float angle, float age, vec3 bands, float pixel) {
    float scale = mix(0.58, 1.13, age) + 0.048 * bands.x;
    float petals = 0.5 + 0.5 * cos(8.0 * angle);
    float lace = 0.5 + 0.5 * cos(16.0 * angle - 0.45);
    float flowerRadius = scale * (0.63 + (0.15 + 0.055 * bands.y) * petals);
    float outerRadius = scale * (0.81 + 0.075 * lace);
    float flower = mandalaLine(radius - flowerRadius, 0.012, pixel);
    flower = max(flower, 0.75 * mandalaLine(radius - flowerRadius + 0.048 * scale, 0.008, pixel));
    float rim = mandalaLine(radius - outerRadius, 0.011, pixel);
    float bead = mandalaLine(radius - 0.914 * scale, 0.013 + 0.010 * bands.z, pixel)
               * smoothstep(0.84, 0.97, lace);
    // Each rosette fades at the edge and a new one begins beside the pupil.
    float visibility = smoothstep(0.0, 0.19, age) * (1.0 - smoothstep(0.77, 1.0, age));
    return visibility * vec2(max(flower, 0.82 * rim), bead);
}

vec2 mandalaPattern(float radius, float theta, float time, float side, vec3 bands, float pixel) {
    float cycle = time * 0.44;
    vec2 leading = mandalaWave(radius, theta - side * time * 0.19, fract(cycle), bands, pixel);
    vec2 following = mandalaWave(radius, theta + side * time * 0.12 + 0.21,
                                fract(cycle + 0.5), bands, pixel);
    return max(leading, 0.82 * following);
}

float mandalaReveal(float radius, float theta, float progress) {
    // Reveal the inner petals first and draw each ring around the iris.
    float sweep = fract(theta * 0.159154943 + 0.5);
    float start = clamp((radius - 0.36) * 1.03 + 0.16 * sweep, 0.035, 0.875);
    return smoothstep(start, start + 0.10, progress);
}

const float blinkDuration = 0.23;

bool hasEyelids() {
    return selectedEye() == 1 || selectedEye() == 2 || selectedEye() == 4;
}

vec3 updateBlink(vec3 previous, float level, float dt) {
    if (!hasEyelids() || audioBlink <= 0.0) return vec3(level, 0.0, 0.0);
    float average = mix(previous.x, level, 1.0 - exp(-dt / 0.38));
    float remaining = max(0.0, previous.y - dt);
    float cooldown = max(0.0, previous.z - dt);
    if (cooldown <= 0.0 && level > 0.19 && level - previous.x > 0.13) {
        remaining = blinkDuration;
        cooldown = 0.68;
    }
    return vec3(average, remaining, cooldown);
}

float blinkClosure(float remaining) {
    float elapsed = blinkDuration - remaining;
    return audioBlink * smoothstep(0.0, 0.060, elapsed)
         * (1.0 - smoothstep(0.085, blinkDuration, elapsed));
}

const float dropDuration = 1.05;

vec3 updateDrop(vec3 previous, float bass, float dt) {
    if (!dropDilation) return vec3(bass, 0.0, 0.0);
    float baseline = mix(previous.x, bass, 1.0 - exp(-dt / 0.42));
    // Keep the detector armed briefly while a sharp attack crosses the threshold.
    float quiet = bass < 0.11 ? min(previous.y + dt, 0.86) : max(previous.y - 2.0 * dt, 0.0);
    float remaining = max(0.0, previous.z - dt);
    if (remaining <= 0.0 && previous.y >= 0.55 && bass >= 0.22 && bass - previous.x >= 0.12) {
        quiet = 0.0;
        remaining = dropDuration;
    }
    return vec3(baseline, quiet, remaining);
}

float dropAmount(float remaining) {
    if (!dropDilation) return 0.0;
    float elapsed = dropDuration - remaining;
    return smoothstep(0.0, 0.075, elapsed)
         * (1.0 - smoothstep(0.25, dropDuration, elapsed));
}

float crosshair(vec2 p, float feather) {
    vec2 d = abs(p);
    float thin = min(d.x, d.y);
    float lengthwise = max(d.x, d.y);
    return (1.0 - smoothstep(feather, 2.0 * feather, thin))
         * (1.0 - smoothstep(0.18, 0.21, lengthwise));
}

vec2 irisScale() {
    if (selectedEye() == 1) return vec2(0.79, 0.84);
    if (selectedEye() == 2) return vec2(0.57, 0.72);
    if (selectedEye() == 3) return vec2(0.89, 0.92);
    if (selectedEye() == 4) return vec2(0.82, 0.78);
    if (selectedEye() == 5) return vec2(0.89, 0.80);
    return vec2(0.79, 0.86);
}

// Species change the pupil silhouette without shifting the projection guides.
float pupilDistance(vec2 iris, float bass, float accent, float drop) {
    float dilation = 0.115 * bass + 0.043 * accent + 0.20 * drop;
    if (selectedEye() == 1) {
        float width = mix(0.060, 0.255, pupilSize) + dilation;
        return length(iris / vec2(width, 0.79 + 0.05 * bass));
    }
    if (selectedEye() == 2) {
        return length(iris * vec2(1.0, 1.13)) / (mix(0.16, 0.49, pupilSize) + dilation);
    }
    if (selectedEye() == 3) {
        float width = mix(0.048, 0.19, pupilSize) + dilation;
        return abs(iris.x) / width + pow(abs(iris.y) / 0.80, 1.6);
    }
    if (selectedEye() == 4) {
        vec2 d = abs(iris) / vec2(0.67, mix(0.085, 0.24, pupilSize) + dilation);
        return pow(d.x, 5.0) + pow(d.y, 3.3);
    }
    if (selectedEye() == 5) {
        float x = iris.x / 0.68;
        float wShape = 0.42 * abs(abs(x) - 0.50) - 0.11;
        return length(vec2(x, (iris.y - wShape) / (mix(0.09, 0.23, pupilSize) + dilation)));
    }
    float width = mix(0.13, 0.34, pupilSize) + dilation;
    return length(iris / vec2(width, 0.64 + 0.06 * bass));
}

vec4 renderEye(vec2 p, float side, vec3 bands, vec2 accent, float blink, float drop,
               float mandalaProgress, float pixel) {
    float radius = length(p);
    float socket = 1.0 - smoothstep(1.02 - pixel, 1.02 + pixel, radius);
    if (socket <= 0.0) return vec4(0.0);

    if (calibration > 0.5) {
        float outline = 1.0 - smoothstep(pixel, 3.0 * pixel, abs(radius - 0.97));
        vec3 marker = side < 0.0 ? vec3(0.09, 1.0, 0.73) : vec3(1.0, 0.52, 0.24);
        return vec4(max(outline, crosshair(p, pixel)) * marker * socket, socket);
    }

    float bass = bands.x;
    float mids = bands.y;
    float treble = bands.z;
    float level = peakBand(bands);
    float t = TIME;
    float action = audioActions * glanceAmount(accent.x);
    vec2 drift = 0.038 * motion * vec2(sin(t * 0.73), cos(t * 0.91));
    vec2 gaze = vec2(gazeX, gazeY) * vec2(0.28, 0.20) + drift
              + musicalGaze(bands, level) + accentGaze(bands, accent, t) + randomGaze(t);
    gaze.x -= side * 0.068;
    gaze = clamp(gaze, vec2(-0.40, -0.32), vec2(0.40, 0.32));
    vec2 iris = (p - gaze) / irisScale();
    float r = length(iris);
    float theta = atan(iris.y, iris.x + 0.00001);
    float curl = (0.20 + 0.18 * mids) * sin(11.0 * r - side * 2.0 * theta - t * motion * 0.9);
    float fibers = sin(54.0 * theta + 29.0 * curl + 4.6 * r);
    float fine = sin(101.0 * theta - 18.0 * r + 15.0 * curl);
    float veins = pow(max(0.0, 0.50 + 0.35 * fibers + 0.15 * fine), 2.2);
    float lace = 0.5 + 0.5 * cos(21.0 * r + 3.0 * sin(8.0 * theta));
    float irisEdge = 1.0 - smoothstep(0.84, 1.01, r);
    float innerLight = 0.42 * exp(-36.0 * abs(r - (0.43 + 0.22 * bass + 0.15 * action)));
    float shimmer = 0.43 * treble * veins * lace;

    vec3 tint = iridescentTint(irisTint(bands, level), r, theta, t, treble);
    vec3 bright = mix(tint, vec3(0.67, 0.94, 1.0), 0.25 * treble);
    float hemisphere = sqrt(max(0.0, 1.0 - dot(p, p)));
    vec3 background = vec3(0.003, 0.012, 0.019);
    if (selectedEye() == 2) background = mix(background, vec3(0.65, 0.58, 0.51), 1.0 - irisEdge);
    vec3 rgb = background * (0.2 + hemisphere);
    float reveal = mandalaReveal(r, theta * side, mandalaProgress);
    float fiberVisibility = mix(1.0, 0.34, reveal);
    rgb += bright * (0.055 + 0.58 * veins + 0.13 * lace + innerLight + shimmer + 0.14 * action)
         * irisEdge * (0.45 + 0.55 * hemisphere) * (0.66 + 0.52 * bass) * fiberVisibility;

    float pupilRadius = pupilDistance(iris, bass, action, drop);
    float pupilEdge = max(0.035, 6.0 * pixel);
    float irisMask = smoothstep(1.0 - pupilEdge, 1.0 + pupilEdge, pupilRadius);
    rgb *= mix(0.028, 1.0, irisMask);
    if (reveal > 0.0) {
        vec2 pattern = mandalaPattern(r, theta, t, side, bands, pixel);
        vec3 pearl = mix(tint, vec3(1.0), 0.57);
        vec3 ornament = bright * pattern.x * (0.72 + 0.26 * level) + pearl * pattern.y * 0.65;
        rgb += ornament * reveal * irisMask * irisEdge * (0.58 + 0.42 * hemisphere);
    }

    // The reflection stays on the globe as the iris moves underneath it.
    vec2 glint = (p - vec2(-0.32, 0.47)) / vec2(0.15, 0.085);
    float reflection = exp(-2.2 * dot(glint, glint));
    rgb += vec3(0.61, 0.91, 1.0) * reflection * (0.30 + 0.42 * treble);

    float visible = 1.0;
    if (hasEyelids()) {
        float opening = eyeOpening * (1.0 - blink);
        if (selectedEye() == 1 || selectedEye() == 2) opening *= 0.80;
        float lid = 1.0 - smoothstep(opening - 2.0 * pixel, opening + pixel,
                                     abs(p.y) + 0.21 * p.x * p.x);
        visible = lid * smoothstep(0.0, 0.09, opening);
    }
    return vec4(clamp(rgb, 0.0, 1.0) * visible * socket, socket);
}

// Coordinates in half-heights. The roots stay on the skull while the tips
// trail the travelling gust, with shorter waves riding on the long locks.
vec4 renderCat(vec2 p, vec3 bands, vec2 accent, float blink, float drop,
               float progress, float px) {
    if (abs(p.x)>1.6 || abs(p.y)>1.4) return vec4(0.0);
    // A common slow phase keeps the large locks and fine tips moving together.
    float t = TIME * 1.04719755;
    float gust = windStrength * (0.54 + 0.19 * sin(t - 2.6*p.x)
               + 0.10 * sin(2.0*t + 4.0*p.y) + 0.62 * bands.x);
    float reach = smoothstep(0.38, 1.04, length(p * vec2(1.0, 1.12)));
    float wave = sin(6.0*p.x - 2.0*t + 4.0*p.y)
               + 0.32 * sin(11.0*p.y - 3.0*t + 6.0*p.x);
    vec2 q = p - reach * gust * vec2(0.088 * windDirection + 0.024 * wave,
                                     (0.025 + 0.017*bands.y) * wave);
    vec2 m = vec2(abs(q.x), q.y);
    float side = p.x < 0.0 ? -1.0 : 1.0;
    vec2 polar = (m + vec2(0.0,0.16)) * vec2(1.0,1.23);
    float r = length(polar);
    float a = atan(polar.y, polar.x + 0.0001);
    float flank = smoothstep(-0.18,0.18,q.x);
    float curl = sin(10.0*r - 6.0*a + 1.4*flank) + 0.44*sin(19.0*r + 9.0*a);
    float flow = a + 0.062*curl + 0.14*sin(4.0*a + 4.0*r)
               + 0.016 * reach * gust * sin(12.0*r - 2.0*t + 7.0*a);
    float lock = sin(32.0*flow + 3.0*sin(11.0*flow));
    float strand = sin(95.0*flow + 1.7*lock + 3.0*r);
    float edge = 0.94 - 0.085*sin(a) - 0.15*abs(sin(a))
               + 0.066*lock + 0.034*strand + 0.023*sin(191.0*flow);
    float head = 1.0 - smoothstep(edge-0.018, edge+0.018, r);

    // Curved pinnae with a dark concha and a double luminous rim.
    float h = (m.y - 0.09) / 0.84;
    float earX = m.x - 0.49 - 0.28*h;
    float ear = 0.33*(1.0-h) + 0.045*sin(3.14*h) - abs(earX)
              + 0.004*sin(83.0*m.y + 7.0*earX);
    ear = min(ear, h*0.42 + 0.10);
    float tuft = sin(52.0*earX - 12.0*h + 4.0*sin(4.0*h + earX*8.0));
    ear += 0.018*tuft*(1.0-h);
    float pinna = smoothstep(-0.009,0.009,ear);
    vec3 rose = vec3(1.0,0.055,0.37);
    vec3 ice = vec3(0.045,0.83,1.0);
    vec3 gold = vec3(1.0,0.52,0.045);
    vec3 rim = mix(rose, side > 0.0 ? gold : ice, 0.5+0.5*sin(13.0*h + 12.0*ear));
    vec3 earRGB = vec3(0.065,0.008,0.115) + rim * (0.94*exp(-37.0*abs(ear-0.035))
                + 0.35*exp(-49.0*abs(ear-0.087)) + 0.49*pow(0.5+0.5*sin(95.0*earX-32.0*h+3.0*tuft),4.0)*smoothstep(0.03,0.16,ear));

    float hue = 4.2*flow + 5.3*r + 3.4*flank + 0.55*lock + 0.6*bands.y;
    vec3 dye = 0.5 + 0.5*cos(hue + vec3(0.0,4.19,2.09));
    dye = mix(dye*dye, ice, 0.42*smoothstep(0.54,0.95,cos(8.0*flow)));
    float silk = 0.5+0.5*sin(64.0*flow + 1.8*strand + 2.0*r);
    float shine = pow(silk,7.0) * (0.45 + 0.55*lock);
    float hairs = 0.5+0.5*cos(224.0*flow+3.0*strand+14.0*r);
    float tips = smoothstep(0.6,1.0,r);
    vec3 fur = vec3(0.022,0.009,0.064) + dye * (0.49 + 0.36*lock + 0.24*strand)
             + mix(dye,vec3(1.0),0.46) * shine * (0.84 + bands.z)
             + ice * tips * (0.12+0.45*bands.z) * silk;
    fur *= 0.64+0.36*hairs;
    fur += (0.12+0.23*bands.z)*pow(hairs,5.0)*mix(dye,vec3(1.0),0.56);
    float alpha = max(head,pinna);
    vec3 rgb = mix(earRGB*pinna, fur, head);

    // Chin, paired whisker pads and the bridge of the nose.
    vec2 b = vec2(abs(p.x),p.y);
    float pad = length((b-vec2(0.17,-0.45))/vec2(0.242,0.172));
    float chin = length((b-vec2(0.0,-0.57))/vec2(0.235,0.16));
    float bridge = smoothstep(0.0,0.10,0.19 - abs(b.x) + 0.08*b.y)
                 * smoothstep(-0.41,-0.29,b.y) * (1.0-smoothstep(-0.12,0.32,b.y));
    rgb = mix(rgb, ice*(0.27+0.13*sin(72.0*b.x+2.0*sin(13.0*b.y))+0.09*cos(163.0*b.x+9.0*b.y)),bridge);
    rgb = mix(rgb,vec3(0.14,0.07,0.24)+0.28*ice*silk,1.0-smoothstep(0.76,1.12,chin));
    float lip = b.y + 0.535 + 0.064*sin(10.3*b.x);
    float muzzle = (1.0-smoothstep(0.80,1.23,pad))*smoothstep(-0.022,0.025,lip);
    vec3 cream = mix(vec3(0.48,0.82,1.0),vec3(1.0,0.74,0.46),smoothstep(-0.2,0.2,p.x));
    rgb = mix(rgb,cream*(0.86-0.44*pad+0.12*strand+0.14*silk),muzzle);
    rgb *= 1.0 - 0.91*(1.0-smoothstep(0.006,0.018,abs(lip)))*(1.0-smoothstep(0.22,0.34,b.x));
    rgb *= 1.0 - 0.9*(1.0-smoothstep(0.002,0.012,b.x))*smoothstep(-0.55,-0.53,b.y)*(1.0-smoothstep(-0.44,-0.4,b.y));
    float nose = max(b.y+0.328+1.35*b.x*b.x, -b.y-0.484+0.91*b.x);
    vec3 leather = mix(vec3(0.08,0.008,0.078),rose,smoothstep(-0.48,-0.32,b.y));
    leather *= 1.0-0.98*exp(-length((b-vec2(0.078,-0.388))*vec2(46.0,80.0)));
    leather += vec3(0.56,0.38,0.65)*exp(-100.0*abs(b.y+0.347+1.4*b.x*b.x));
    rgb = mix(rgb,leather,1.0-smoothstep(-0.008,0.006,nose));

    // Keep the sockets locked to the face even during strong gusts.
    float center = 0.35 + 0.17*(eyeSeparation-0.494);
    vec2 e = b - vec2(center,-0.055);
    e.y -= 0.24*e.x;
    e /= vec2(0.241,0.192);
    float contour = length(vec2(e.x,e.y+0.16*e.x*e.x)) + 0.23*abs(e.y);
    rgb *= smoothstep(1.02,1.42,contour);
    rgb += mix(ice,gold,0.5+0.5*side)*0.68*exp(-44.0*abs(contour-1.12));
    if (contour < 1.04) {
        vec4 globe = renderEye(vec2(e.x*side,e.y),side,bands,accent,blink,drop,progress,px/0.192);
        rgb = mix(rgb,globe.rgb*1.48,1.0-smoothstep(0.96,1.04,contour));
    }
    // Long, tapered whiskers bend at the free end only.
    rgb *= alpha;
    for (int i=0; i<5; ++i) {
        float k = float(i);
        float u = (b.x - 0.15 - 0.025*sin(4.0*k))/(0.91+0.13*sin(2.0*k));
        float y = -0.415 - 0.029*k + (0.32-0.118*k)*u - 0.24*u*u
                + u*u*gust*(0.032*wave+0.054*windDirection*side);
        float line = 1.0-smoothstep(0.0,px*1.6+0.003*(1.0-u),abs(b.y-y));
        line *= smoothstep(0.0,0.16,u)*(1.0-smoothstep(0.74,1.0,u));
        rgb = mix(rgb,vec3(0.81,0.91,1.0),line);
        alpha += (1.0-alpha)*line;
    }
    return vec4(clamp(rgb,0.0,1.0),alpha);
}

void main() {
    vec3 bands = IMG_NORM_PIXEL(envelope, vec2(0.5)).rgb;
    if (PASSINDEX == 0) {
        vec3 target = readBands();
        vec3 tau = mix(vec3(0.24, 0.26, 0.19), vec3(0.038, 0.055, 0.028), step(bands, target));
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        gl_FragColor = vec4(mix(bands, target, 1.0 - exp(-dt / tau)), 1.0);
        return;
    }

    bands = activeBands(bands);
    vec3 blink = IMG_NORM_PIXEL(activity, vec2(0.5)).rgb;
    if (PASSINDEX == 1) {
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        gl_FragColor = vec4(updateBlink(blink, peakBand(bands), dt), 1.0);
        return;
    }

    vec3 accent = IMG_NORM_PIXEL(gesture, vec2(0.5)).rgb;
    if (PASSINDEX == 2) {
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        gl_FragColor = vec4(updateGesture(accent, peakBand(bands), dt), 1.0);
        return;
    }

    vec3 drop = IMG_NORM_PIXEL(dropState, vec2(0.5)).rgb;
    if (PASSINDEX == 3) {
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        gl_FragColor = vec4(updateDrop(drop, bands.x, dt), 1.0);
        return;
    }

    vec4 visualState = IMG_NORM_PIXEL(mandalaState, vec2(0.5));
    float mandalaProgress = visualState.r;
    if (PASSINDEX == 4) {
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        float stepSize = irisMandala ? dt / 2.8 : -dt / 0.65;
        // Use the three spare channels for the face. Keep onset detection upstream.
        vec3 tau = mix(vec3(0.46, 0.35, 0.24), vec3(0.24, 0.17, 0.11),
                       step(visualState.gba, bands));
        vec3 smoothBands = mix(visualState.gba, bands, 1.0 - exp(-dt / tau));
        gl_FragColor = vec4(clamp(mandalaProgress + stepSize, 0.0, 1.0), smoothBands);
        return;
    }

    vec2 canvas = isf_FragNormCoord - 0.5 - 0.5 * vec2(positionX, positionY);
    float aspect = RENDERSIZE.x / max(RENDERSIZE.y, 1.0);
    canvas.x *= aspect;
    if (catFace) {
        float size = 0.44 * eyeScale * min(1.0, aspect / 1.4);
        gl_FragColor = renderCat(canvas / size, visualState.gba, accent.yz, blinkClosure(blink.y),
                                 dropAmount(drop.z), mandalaProgress, 1.0 / (size * RENDERSIZE.y));
        return;
    }
    float single = step(0.5, outputMode);
    float side = canvas.x < 0.0 ? -1.0 : 1.0;
    float pairRadius = min(0.280, 0.208 * aspect);
    float radius = eyeScale * mix(pairRadius, min(0.395, 0.435 * aspect), single);
    float yRadius = radius * 0.83;
    float separation = 0.5 * eyeSeparation * aspect * (1.0 - single);
    vec2 scale = vec2(radius, yRadius);
    vec2 eye = (canvas - vec2(side * separation, 0.0)) / scale;
    float feather = 1.0 / max(1.0, RENDERSIZE.y * yRadius);
    float closure = blinkClosure(blink.y);
    float dilation = dropAmount(drop.z);
    vec4 nearest = renderEye(eye, mix(side, 1.0, single), bands, accent.yz,
                             closure, dilation, mandalaProgress, feather);
    if (single > 0.5 || abs(canvas.x) + separation >= radius * (1.02 + feather)) {
        gl_FragColor = nearest;
        return;
    }

    // A fixed layer order avoids cutting either eye at the center line.
    vec2 otherEye = (canvas + vec2(side * separation, 0.0)) / scale;
    vec4 other = renderEye(otherEye, -side, bands, accent.yz,
                          closure, dilation, mandalaProgress, feather);
    vec4 front = side > 0.0 ? nearest : other;
    vec4 back = side > 0.0 ? other : nearest;
    gl_FragColor = front + back * (1.0 - front.a);
}
