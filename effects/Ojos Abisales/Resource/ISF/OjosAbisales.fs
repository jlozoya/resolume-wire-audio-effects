/*{
  "ISFVSN": "2",
  "CREDIT": "Fereachlv",
  "DESCRIPTION": "Ojos bioluminiscentes con mirada, color RGB y parpadeo reactivos.",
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
    {"NAME":"pupilSize","LABEL":"Tamaño de pupila","TYPE":"float","DEFAULT":0.48,"MIN":0,"MAX":1},
    {"NAME":"gazeX","LABEL":"Mirada horizontal","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"gazeY","LABEL":"Mirada vertical","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"eyeOpening","LABEL":"Apertura","TYPE":"float","DEFAULT":0.95,"MIN":0,"MAX":1},
    {"NAME":"motion","LABEL":"Movimiento","TYPE":"float","DEFAULT":0.45,"MIN":0,"MAX":1},
    {"NAME":"hueBlend","LABEL":"Turquesa a violeta","TYPE":"float","DEFAULT":0.1,"MIN":0,"MAX":1},
    {"NAME":"outputMode","LABEL":"Ojos: par a uno","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"calibration","LABEL":"Guías de alineación","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"audioGaze","LABEL":"Mirada reactiva","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"audioBlink","LABEL":"Parpadeo reactivo","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"irisColor","LABEL":"Color del iris","TYPE":"color","DEFAULT":[0.025,0.96,0.73,1]},
    {"NAME":"autoColor","LABEL":"Color automático RGB","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"testBand","LABEL":"Prueba: graves, medios, agudos","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1},
    {"NAME":"eyeType","LABEL":"Tipo de ojo","TYPE":"long","VALUES":[0,1,2,3,4,5],"LABELS":["Pez","Gato","Humano","Reptil","Cabra","Pulpo"],"DEFAULT":0},
    {"NAME":"audioActions","LABEL":"Acciones musicales","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"randomLook","LABEL":"Miradas aleatorias","TYPE":"bool","DEFAULT":false},
    {"NAME":"randomInterval","LABEL":"Intervalo de miradas (s)","TYPE":"float","DEFAULT":4,"MIN":2,"MAX":12},
    {"NAME":"dropDilation","LABEL":"Dilatar pupila en el drop","TYPE":"bool","DEFAULT":false},
    {"NAME":"irisMandala","LABEL":"Mándalas en el iris","TYPE":"bool","DEFAULT":false}
  ]
}*/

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

float mandalaLine(float distance, float width, float pixel) {
    return 1.0 - smoothstep(width, width + 1.6 * pixel, abs(distance));
}

vec2 mandalaPattern(float radius, float theta, float time, float side, vec3 bands, float pixel) {
    float turn = theta - side * (0.34 * time + 0.24 * sin(0.71 * time));
    float counterTurn = theta + side * 0.22 * time;
    float breath = 0.019 * sin(1.75 * time) + 0.045 * bands.x;
    float petals = 0.5 + 0.5 * cos(8.0 * turn);
    float lace = 0.5 + 0.5 * cos(16.0 * counterTurn);

    // Use two rotating rosettes, with a ring of 16 beads between the outer lines.
    float flowerRadius = 0.51 + breath + (0.18 + 0.047 * bands.y) * petals;
    float outerRadius = 0.77 + 0.5 * breath + 0.115 * lace;
    float flower = mandalaLine(radius - flowerRadius, 0.012, pixel);
    flower = max(flower, 0.78 * mandalaLine(radius - flowerRadius + 0.055, 0.008, pixel));
    float rim = mandalaLine(radius - outerRadius, 0.011, pixel);
    rim = max(rim, 0.65 * mandalaLine(radius - 0.938, 0.009, pixel));
    float bead = mandalaLine(radius - 0.90 - 0.36 * breath, 0.015 + 0.009 * bands.z, pixel)
               * smoothstep(0.84, 0.97, lace);
    return vec2(max(flower, 0.88 * rim), bead);
}

float mandalaReveal(float radius, float theta, float progress) {
    // Reveal the inner petals first and draw each ring around the iris.
    float sweep = fract(theta * 0.159154943 + 0.5);
    float start = clamp((radius - 0.36) * 1.03 + 0.16 * sweep, 0.035, 0.875);
    return smoothstep(start, start + 0.10, progress);
}

const float blinkDuration = 0.23;

bool hasEyelids() {
    return eyeType == 1 || eyeType == 2 || eyeType == 4;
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
    if (eyeType == 1) return vec2(0.79, 0.84);
    if (eyeType == 2) return vec2(0.57, 0.72);
    if (eyeType == 3) return vec2(0.89, 0.92);
    if (eyeType == 4) return vec2(0.82, 0.78);
    if (eyeType == 5) return vec2(0.89, 0.80);
    return vec2(0.79, 0.86);
}

// Species change the pupil silhouette without shifting the projection guides.
float pupilDistance(vec2 iris, float bass, float accent, float drop) {
    float dilation = 0.115 * bass + 0.043 * accent + 0.20 * drop;
    if (eyeType == 1) {
        float width = mix(0.060, 0.255, pupilSize) + dilation;
        return length(iris / vec2(width, 0.79 + 0.05 * bass));
    }
    if (eyeType == 2) {
        return length(iris * vec2(1.0, 1.13)) / (mix(0.16, 0.49, pupilSize) + dilation);
    }
    if (eyeType == 3) {
        float width = mix(0.048, 0.19, pupilSize) + dilation;
        return abs(iris.x) / width + pow(abs(iris.y) / 0.80, 1.6);
    }
    if (eyeType == 4) {
        vec2 d = abs(iris) / vec2(0.67, mix(0.085, 0.24, pupilSize) + dilation);
        return pow(d.x, 5.0) + pow(d.y, 3.3);
    }
    if (eyeType == 5) {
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

    vec3 tint = irisTint(bands, level);
    vec3 bright = mix(tint, vec3(0.67, 0.94, 1.0), 0.25 * treble);
    float hemisphere = sqrt(max(0.0, 1.0 - dot(p, p)));
    vec3 background = vec3(0.003, 0.012, 0.019);
    if (eyeType == 2) background = mix(background, vec3(0.65, 0.58, 0.51), 1.0 - irisEdge);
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
        if (eyeType == 1 || eyeType == 2) opening *= 0.80;
        float lid = 1.0 - smoothstep(opening - 2.0 * pixel, opening + pixel,
                                     abs(p.y) + 0.21 * p.x * p.x);
        visible = lid * smoothstep(0.0, 0.09, opening);
    }
    return vec4(clamp(rgb, 0.0, 1.0) * visible * socket, socket);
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

    float mandalaProgress = IMG_NORM_PIXEL(mandalaState, vec2(0.5)).r;
    if (PASSINDEX == 4) {
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        float stepSize = irisMandala ? dt / 2.8 : -dt / 0.65;
        gl_FragColor = vec4(clamp(mandalaProgress + stepSize, 0.0, 1.0), 0.0, 0.0, 1.0);
        return;
    }

    vec2 canvas = isf_FragNormCoord - 0.5;
    float aspect = RENDERSIZE.x / max(RENDERSIZE.y, 1.0);
    canvas.x *= aspect;
    float single = step(0.5, outputMode);
    float side = canvas.x < 0.0 ? -1.0 : 1.0;
    float pairRadius = min(0.280, 0.208 * aspect);
    float radius = mix(pairRadius, min(0.395, 0.435 * aspect), single);
    float yRadius = radius * 0.83;
    float separation = 0.247 * aspect * (1.0 - single);
    vec2 eye = (canvas - vec2(side * separation, 0.0)) / vec2(radius, yRadius);

    float feather = 1.0 / max(1.0, RENDERSIZE.y * yRadius);
    gl_FragColor = renderEye(eye, mix(side, 1.0, single), bands, accent.yz,
                            blinkClosure(blink.y), dropAmount(drop.z), mandalaProgress, feather);
}
