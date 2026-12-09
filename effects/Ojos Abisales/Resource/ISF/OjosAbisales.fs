/*{
  "ISFVSN": "2",
  "CREDIT": "Fereachlv",
  "DESCRIPTION": "Ojos bioluminiscentes con controles para audio y mapping.",
  "CATEGORIES": ["Generator"],
  "ALPHA": "premultiplied",
  "PASSES": [
    {"TARGET":"envelope","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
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
    {"NAME":"calibration","LABEL":"Guías de alineación","TYPE":"float","DEFAULT":0,"MIN":0,"MAX":1}
  ]
}*/

float energy(float rawLevel) {
    float level = max(rawLevel * audioGain - 0.025, 0.0);
    return level / (1.0 + level);
}

float bandPeak(vec2 size, vec2 range) {
    float first = clamp(floor(range.x * size.x), 1.0, size.x - 1.0);
    float last = clamp(ceil(range.y * size.x), first, size.x - 1.0);
    float peak = 0.0;
    for (float bin = first; bin <= last; bin += 1.0) {
        float u = (bin + 0.5) / size.x;
        float left = IMG_NORM_PIXEL(spectrum, vec2(u, 0.5 / size.y)).r;
        float right = IMG_NORM_PIXEL(spectrum, vec2(u, 1.0 - 0.5 / size.y)).r;
        peak = max(peak, max(left, right));
    }
    return energy(peak);
}

vec2 readBands() {
    // One FFT row per channel. Skip DC and use the louder stereo channel.
    vec2 size = IMG_SIZE(spectrum);
    if (size.x < 2.0 || size.y < 1.0) return vec2(0.0);
    return vec2(bandPeak(size, vec2(0.002, 0.021)),
                bandPeak(size, vec2(0.09, 0.36)));
}

float crosshair(vec2 p, float feather) {
    vec2 d = abs(p);
    float thin = min(d.x, d.y);
    float lengthwise = max(d.x, d.y);
    return (1.0 - smoothstep(feather, 2.0 * feather, thin))
         * (1.0 - smoothstep(0.18, 0.21, lengthwise));
}

vec4 renderEye(vec2 p, float side, float bass, float treble, float pixel) {
    float radius = length(p);
    float socket = 1.0 - smoothstep(1.02 - pixel, 1.02 + pixel, radius);
    if (socket <= 0.0) return vec4(0.0);

    if (calibration > 0.5) {
        float outline = 1.0 - smoothstep(pixel, 3.0 * pixel, abs(radius - 0.97));
        vec3 marker = side < 0.0 ? vec3(0.09, 1.0, 0.73) : vec3(1.0, 0.52, 0.24);
        return vec4(max(outline, crosshair(p, pixel)) * marker * socket, socket);
    }

    float t = TIME;
    vec2 drift = 0.038 * motion * vec2(sin(t * 0.73), cos(t * 0.91));
    vec2 gaze = vec2(gazeX, gazeY) * vec2(0.28, 0.20) + drift;
    gaze.x -= side * 0.068;
    vec2 iris = (p - gaze) / vec2(0.79, 0.86);
    float r = length(iris);
    float theta = atan(iris.y, iris.x + 0.00001);
    float curl = 0.20 * sin(11.0 * r - side * 2.0 * theta - t * motion * 0.9);
    float fibers = sin(54.0 * theta + 29.0 * curl + 4.6 * r);
    float fine = sin(101.0 * theta - 18.0 * r + 15.0 * curl);
    float veins = pow(max(0.0, 0.50 + 0.35 * fibers + 0.15 * fine), 2.2);
    float lace = 0.5 + 0.5 * cos(21.0 * r + 3.0 * sin(8.0 * theta));
    float irisEdge = 1.0 - smoothstep(0.84, 1.01, r);
    float innerLight = 0.42 * exp(-36.0 * abs(r - (0.43 + 0.22 * bass)));
    float shimmer = 0.43 * treble * veins * lace;

    vec3 teal = vec3(0.025, 0.96, 0.73);
    vec3 violet = vec3(0.60, 0.24, 1.0);
    vec3 tint = mix(teal, violet, hueBlend);
    vec3 bright = mix(tint, vec3(0.65, 0.95, 1.0), 0.25 * treble);
    float hemisphere = sqrt(max(0.0, 1.0 - dot(p, p)));
    vec3 rgb = vec3(0.003, 0.012, 0.019) * (0.2 + hemisphere);
    rgb += bright * (0.055 + 0.58 * veins + 0.13 * lace + innerLight + shimmer)
         * irisEdge * (0.45 + 0.55 * hemisphere) * (0.66 + 0.52 * bass);

    float pupilWidth = mix(0.13, 0.34, pupilSize) + 0.115 * bass;
    float pupilRadius = length(iris / vec2(pupilWidth, 0.64 + 0.06 * bass));
    float pupilEdge = max(0.035, pixel / pupilWidth);
    rgb *= mix(0.028, 1.0, smoothstep(1.0 - pupilEdge, 1.0 + pupilEdge, pupilRadius));

    // The reflection stays on the globe as the iris moves underneath it.
    vec2 glint = (p - vec2(-0.32, 0.47)) / vec2(0.15, 0.085);
    float reflection = exp(-2.2 * dot(glint, glint));
    rgb += vec3(0.61, 0.91, 1.0) * reflection * (0.30 + 0.42 * treble);

    float lid = 1.0 - smoothstep(eyeOpening - 2.0 * pixel, eyeOpening + pixel,
                                 abs(p.y) + 0.21 * p.x * p.x);
    float visible = lid * smoothstep(0.0, 0.09, eyeOpening);
    return vec4(clamp(rgb, 0.0, 1.0) * visible * socket, socket);
}

void main() {
    vec2 previous = IMG_NORM_PIXEL(envelope, vec2(0.5)).rg;
    if (PASSINDEX == 0) {
        vec2 target = readBands();
        vec2 tau = mix(vec2(0.20, 0.13), vec2(0.038, 0.028), step(previous, target));
        float dt = clamp(TIMEDELTA, 0.001, 0.10);
        vec2 response = 1.0 - exp(-dt / tau);
        gl_FragColor = vec4(mix(previous, target, response), 0.0, 1.0);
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

    float bass = audioMix * max(previous.x, testPulse);
    float treble = audioMix * max(previous.y, testPulse * 0.78);
    float feather = 1.0 / max(1.0, RENDERSIZE.y * yRadius);
    gl_FragColor = renderEye(eye, mix(side, 1.0, single), bass, treble, feather);
}
