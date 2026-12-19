/*{
  "ISFVSN": "2",
  "CREDIT": "Fereachlv",
  "DESCRIPTION": "Seis rostros con mandalas y escamas iridiscentes al ritmo del bombo.",
  "CATEGORIES": ["Generator"],
  "ALPHA": "premultiplied",
  "PASSES": [
    {"TARGET":"envelope","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"activity","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"gesture","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"dropState","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"mandalaState","WIDTH":"1","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
    {"TARGET":"kickState","WIDTH":"2","HEIGHT":"1","PERSISTENT":true,"FLOAT":true},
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
    {"NAME":"faceType","LABEL":"Tipo de rostro","TYPE":"long","VALUES":[0,1,2,3,4,5],"LABELS":["Pez","Gato","Humano","Ajolote","Cabra","Pulpo"],"DEFAULT":0},
    {"NAME":"audioActions","LABEL":"Acciones musicales","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"randomLook","LABEL":"Miradas aleatorias","TYPE":"bool","DEFAULT":false},
    {"NAME":"randomInterval","LABEL":"Intervalo de miradas (s)","TYPE":"float","DEFAULT":4,"MIN":2,"MAX":12},
    {"NAME":"dropDilation","LABEL":"Dilatar pupila en el drop","TYPE":"bool","DEFAULT":false},
    {"NAME":"irisMandala","LABEL":"Mándalas en el iris","TYPE":"bool","DEFAULT":false},
    {"NAME":"irisIridescent","LABEL":"Colores iridiscentes","TYPE":"bool","DEFAULT":false},
    {"NAME":"eyeScale","LABEL":"Tamaño de los ojos","TYPE":"float","DEFAULT":1,"MIN":0.25,"MAX":1.65},
    {"NAME":"positionX","LABEL":"Posición horizontal","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"positionY","LABEL":"Posición vertical","TYPE":"float","DEFAULT":0,"MIN":-1,"MAX":1},
    {"NAME":"eyeSeparation","LABEL":"Separación entre centros","TYPE":"float","DEFAULT":0.494,"MIN":0,"MAX":0.90},
    {"NAME":"eyesOnly","LABEL":"Solo ojos","TYPE":"bool","DEFAULT":false},
    {"NAME":"windStrength","LABEL":"Intensidad del viento","TYPE":"float","DEFAULT":0.65,"MIN":0,"MAX":1},
    {"NAME":"windDirection","LABEL":"Dirección del viento","TYPE":"float","DEFAULT":1,"MIN":-1,"MAX":1},
    {"NAME":"kickWaves","LABEL":"Ondas de bombo","TYPE":"float","DEFAULT":0.8,"MIN":0,"MAX":1},
    {"NAME":"ornaments","LABEL":"Abanicos laterales","TYPE":"float","DEFAULT":0.75,"MIN":0,"MAX":1},
    {"NAME":"waveStyle","LABEL":"Diseño de la onda","TYPE":"long","VALUES":[0,1,2],"LABELS":["Fusión","Mandala","Escamas"],"DEFAULT":0}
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
    return faceType == 1 || faceType == 2 || faceType == 4;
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
    if (faceType == 1) return vec2(0.79, 0.84);
    if (faceType == 2) return vec2(0.57, 0.72);
    if (faceType == 3) return vec2(0.96, 0.96);
    if (faceType == 4) return vec2(0.82, 0.78);
    if (faceType == 5) return vec2(0.89, 0.80);
    return vec2(0.79, 0.86);
}

// Species change the pupil silhouette without shifting the projection guides.
float pupilDistance(vec2 iris, float bass, float accent, float drop) {
    float dilation = 0.115 * bass + 0.043 * accent + 0.20 * drop;
    if (faceType == 1) {
        float width = mix(0.060, 0.255, pupilSize) + dilation;
        return length(iris / vec2(width, 0.79 + 0.05 * bass));
    }
    if (faceType == 2) {
        return length(iris * vec2(1.0, 1.13)) / (mix(0.16, 0.49, pupilSize) + dilation);
    }
    if (faceType == 3) {
        return length(iris) / (mix(0.32, 0.79, pupilSize) + dilation);
    }
    if (faceType == 4) {
        vec2 d = abs(iris) / vec2(0.67, mix(0.085, 0.24, pupilSize) + dilation);
        return pow(d.x, 5.0) + pow(d.y, 3.3);
    }
    if (faceType == 5) {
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
    if (faceType == 2) background = mix(background, vec3(0.65, 0.58, 0.51), 1.0 - irisEdge);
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

    // Behind sculpted lids the globe has its own corneal reflections.
    if (!eyesOnly) {
        vec2 shineUV = (p-vec2(-0.27,0.22))*vec2(8.5,11.0);
        float shine = exp(-dot(shineUV,shineUV));
        float pin = length(p-vec2(-0.10,0.32));
        vec3 lens = vec3(0.66,0.91,1.0)*(0.85*shine+0.55*exp(-48.0*pin));
        float limbus = exp(-30.0*abs(r-0.81));
        rgb *= 1.68;
        if (faceType==2) {
            float rings=0.5+0.5*cos(32.0*r-4.0*t*motion);
            vec3 radiance=mix(vec3(0.58,0.71,1.0),tint,0.34);
            rgb=mix(rgb,radiance*(0.76+0.32*rings)+vec3(0.43)*exp(-2.6*r),0.79-0.46*reveal);
        }
        rgb += tint*irisMask*(0.16*irisEdge+0.29*limbus+0.11*exp(-8.0*abs(pupilRadius-1.1)));
        rgb += lens + vec3(0.21,0.34,0.48)*exp(-8.0*length(p-vec2(-0.29,0.32)));
        return vec4(clamp(rgb,0.0,1.0)*socket,socket);
    }


    float visible = 1.0;
    if (hasEyelids()) {
        float opening = eyeOpening * (1.0 - blink);
        if (faceType == 1 || faceType == 2) opening *= 0.80;
        float lid = 1.0 - smoothstep(opening - 2.0 * pixel, opening + pixel,
                                     abs(p.y) + 0.21 * p.x * p.x);
        visible = lid * smoothstep(0.0, 0.09, opening);
    }
    return vec4(clamp(rgb, 0.0, 1.0) * visible * socket, socket);
}

// Two texels store the onset detector and four independent wave lifetimes.
const float waveLife = 0.64;
const float afterglow = 0.26; // let the outer vanes fade after the ring has left
float waveFront(float age) { return 0.055+1.54*age-0.066*age*age; }
float wavePhase(float id,float angle,float age,float behind) {
    return 2.0943951*id+1.35*age+5.3*behind+0.88*cos(18.849556*angle+0.7*id);
}
float petalSpan(float front) {
    return waveStyle==0?0.081+0.19*min(front,0.95):0.085+0.34*min(front,0.93);
}
vec4 updateKicks(vec4 detector, vec4 remaining, float dt) {
    vec2 bins = IMG_SIZE(spectrum);
    float low = 0.0;
    if (bins.x >= 2.0 && bins.y >= 1.0)
        low = bandPeak(bins, vec2(0.001, 0.006));
    low = audioMix * max(low, testPulse * max(0.0, 1.0 - 2.0 * testBand));
    float fast = mix(detector.x, low, 1.0 - exp(-dt / 0.017));
    float slow = mix(detector.y, fast, 1.0 - exp(-dt / 0.105));
    float cooldown = max(0.0, detector.z - dt);
    bool hit = cooldown <= 0.0 && fast > 0.105 && fast - detector.x > 0.6 * dt
            && fast - slow > 0.066 + 0.13 * slow;
    if (isf_FragNormCoord.x < 0.5) {
        return vec4(fast, slow, hit ? 0.16 : cooldown,
                    mod(detector.w + (hit ? 1.0 : 0.0), 6.0));
    }
    vec4 tails = max(vec4(0.0), remaining - dt);
    return hit ? vec4(waveLife+afterglow, tails.xyz) : tails;
}

// Front relief in half-heights. Each surface carries signed coverage,
// depth, reflectance and emissive inlays, independently of the projection.
const vec3 brass = vec3(0.94,0.55,0.20);
const vec3 pearl = vec3(0.81,0.85,0.92);
const vec3 metal = vec3(0.16,0.205,0.285);
const vec3 obsidian = vec3(0.032,0.047,0.081);
const vec3 frost = vec3(0.08,0.78,1.0);
const vec3 fire = vec3(1.0,0.28,0.064);

struct Surface {
    float dist;
    float z;
    vec3 color;
    float polish;
    vec3 glow;
};

float sq(float x) { return x*x; }
float sat(float x) { return clamp(x,0.0,1.0); }
float fall(float x) { return exp(-x*x); }
float bump(vec2 v, float x, float y, float w, float h) {
    vec2 q = (v-vec2(x,y))/vec2(w,h);
    return exp(-dot(q,q));
}
float oval(vec2 v, vec2 c, vec2 axes) {
    return (length((v-c)/axes)-1.0)*min(axes.x,axes.y);
}
float dome(float d,float w) { return sqrt(sat(-d/w)); }
float inside(float d,float w) { return 1.0-smoothstep(-w,w,d); }
float trace(float d,float w) { return 1.0-smoothstep(0.0,w,abs(d)); }
float band(float v,float a,float b,float w) { return smoothstep(a-w,a+w,v)*inside(v-b,w); }
float segment(vec2 p,vec2 a,vec2 b) {
    vec2 v=b-a;
    return length(p-a-v*sat(dot(p-a,v)/dot(v,v)));
}
float softUnion(float a,float b,float k) {
    float f = sat(0.5+0.5*(b-a)/k);
    return mix(b,a,f)-k*f*(1.0-f);
}
float ticks(float a,float count) { return abs(fract(a*count/6.2831853+0.5)-0.5); }
vec2 tilt(vec2 v,float a) { return mat2(cos(a),-sin(a),sin(a),cos(a))*v; }

// Fold a ring into lancet petals. The distance is corrected for the
// slope of each side to keep the illuminated outline even at the tips.
vec4 lotus(float sector,float r,float front,float span,float width,
           float px,vec3 body,vec3 edge,float sparkle) {
    float u=1.0+(r-front)/span;
    float x=abs(fract(sector+0.5)-0.5)*2.0*width;
    float bow=4.0*u*(1.0-u);
    float slope=4.0*width*(1.0-2.0*u)/span;
    float normalX=inversesqrt(1.0+sq(slope));
    float d=(x-width*bow)*normalX;
    // Widen only the moving side of the line, proportional to the
    // distance it travels per frame. Keep the radial veins sharp.
    float travel=0.27*min(max(TIMEDELTA,0.0),0.033)*1.47/waveLife;
    float filterPx=length(vec2(px,travel*abs(slope)*normalX));
    float mask=inside(d-0.011,1.5*filterPx)*band(u,-0.025,1.025,0.065);
    float arch=fall(d/0.022);
    float rim=trace(d,0.007+filterPx)*sqrt((0.007+px)/(0.007+filterPx));
    float vein=trace(x,0.006+px)*band(u,0.14,0.62,0.1);
    float inset=trace(d+0.023,0.004+filterPx);
    float gem=abs(u-0.66)*span*0.45+x;
    float star=fall(gem/(0.016+px));
    vec3 col=body*(0.09+0.68*sat(u)+0.40*vein)+edge*(0.35*arch+0.56*inset);
    col+=mix(edge,pearl,0.32)*1.10*rim+(pearl+edge)*(0.91+sparkle)*star;
    return vec4(col*mask,mask);
}

// Stagger two rows of overlapping arcs. Each scale stays attached to
// the surface as the light travels across its lip, recess and pearl.
vec3 nacre(float sector,float r,float px,vec3 body,vec3 edge,float sparkle) {
    const float pitch=0.081;
    vec2 cells=abs(fract(sector+vec2(0.5,0.0))-0.5)*2.0;
    vec2 tips=1.31*sqrt(1.0-0.97*cells*cells)+vec2(0.0,1.0);
    vec2 depth=2.0*fract((tips-r/pitch)*0.5)*pitch;
    float d=min(depth.x,depth.y);
    float x=mix(cells.x,cells.y,smoothstep(-px,px,depth.x-depth.y));
    float banding=0.5+0.5*cos(83.0*d+1.7*x);
    float shine=0.5+0.5*cos(17.0*r-0.7+1.7*x);
    float glint=fall((d-0.011)/(0.005+px));
    float flute=trace(d-0.036,0.006+px);
    float pearlDot=fall(x/0.17)*fall((d-0.064)/0.011);
    vec3 metalHue=mix(body,edge,0.50*sq(x)+0.33*shine);
    vec3 col=metalHue*(0.17+0.76*banding)+edge*(0.58*flute+0.28*fall(d/0.027));
    col+=mix(edge,pearl,0.49)*(1.13*glint+(0.9+sparkle)*pearlDot);
    float seam=min(d,2.0*pitch-max(depth.x,depth.y));
    return col*smoothstep(0.0,0.003+px,seam);
}

// The newest wave is on top. Reconstruct its palette and symmetry from
// the beat number so the previous blooms never jump when a kick arrives.
vec4 kickPattern(vec2 uv,float r,vec3 bands,float px) {
    if (kickWaves<=0.0) return vec4(0.0);
    vec4 tails=IMG_NORM_PIXEL(kickState,vec2(0.75,0.5))-afterglow;
    if (tails.x<=0.0) return vec4(0.0);
    float beat=IMG_NORM_PIXEL(kickState,vec2(0.25,0.5)).w;
    float angle=atan(abs(uv.x)+0.00001,uv.y)/6.2831853;
    vec4 bloom=vec4(0.0);
    for (int i=0; i<4; ++i) {
        if (tails[i]<=0.0) break;
        float age=1.0-tails[i]/waveLife;
        float id=mod(beat-float(i),6.0);
        float front=waveFront(age);
        float behind=front-r;
        if (behind < -0.11 || behind > 0.79) continue;
        float fade=smoothstep(0.0,0.16,age)*inside(age-0.865,0.135);
        float count=12.0+4.0*mod(id,3.0);
        float sector=angle*count+0.5*mod(id,2.0);
        float phase=wavePhase(id,angle,age,behind);
        vec3 hueOffset=vec3(0.0,4.18879,2.094395);
        vec3 body=0.53+0.51*cos(phase+hueOffset);
        body*=body;
        vec3 edge=0.55+0.48*cos(phase+hueOffset+2.33);
        float trail=inside(behind-0.45,0.26);
        float scaleMask=smoothstep(0.10,0.27,r)*smoothstep(-0.039,0.066,behind);
        float glow=fall(behind/0.099);
        vec3 col=body*0.46+edge*glow;
        if (waveStyle!=1) {
            vec3 plates=nacre(24.0*angle,r-0.065*age,px,body,edge,bands.z);
            col=mix(col,plates,scaleMask);
        }
        float opacity=trail*smoothstep(-0.076,0.086,behind);
        if (waveStyle!=2) {
            float span=petalSpan(front);
            float width=(3.141593/count)*(front-0.48*span)*(0.92+0.20*bands.y);
            vec4 outer=lotus(sector+0.5,r,front-0.22*span,span,width,px,edge,body,bands.z);
            vec4 inner=lotus(sector,r,front,span,width,px,body,edge,bands.z);
            vec4 petals=inner+outer*(1.0-inner.a);
            if (waveStyle==0) petals*=inside(behind-0.93*span,0.084);
            col=col*(1.0-petals.a)+petals.rgb;
            opacity=max(petals.a,opacity*(waveStyle==1?0.38:1.0));
        }
        float a=fade*opacity;
        bloom+=vec4(col,1.0)*a*(1.0-bloom.a);
    }
    return bloom*kickWaves;
}

vec3 glaze(vec3 base,vec4 bloom,float grain) {
    return base*(1.0-0.92*bloom.a)+bloom.rgb*(0.93+0.49*grain);
}

// Bevel a joint and place a narrow metallic or luminous thread inside it.
void seam(inout Surface s,float d,float w,vec3 trim,float strength) {
    float edge = trace(d,w);
    s.z -= strength*edge*0.64*w;
    s.color *= 1.0-strength*edge*0.96;
    s.glow += trim * strength * trace(d,0.43*w);
}

vec3 illuminate(Surface s,vec2 p,vec3 bands,float px) {
    // Use signed screen derivatives for both GL and flipped texture targets.
    vec2 grad = vec2(dFdx(s.z)*sign(dFdx(p.x)),dFdy(s.z)*sign(dFdy(p.y)))/px;
    vec3 n = normalize(vec3(-grad,1.0));
    vec3 key = normalize(vec3(-0.65+0.16*sin(TIME*0.52),0.84,0.76));
    vec3 h = normalize(key+vec3(0,0,1));
    vec3 fill = normalize(vec3(0.88,0.25,0.18));
    float nl = sat(dot(n,key));
    float rim = pow(1.0-n.z,2.0);
    vec3 reflected = reflect(vec3(0,0,-1),n);
    float strip = fall((reflected.x-0.79)*9.0)*smoothstep(-0.7,0.2,reflected.y);
    float line = fall((reflected.y+0.58+0.14*reflected.x)*13.0);
    vec3 spec = mix(vec3(1.0),s.color,0.76*s.polish);
    vec3 light = vec3(1.02,0.93,0.84)*nl + vec3(0.07,0.095,0.16)
               + vec3(0.12,0.39,0.72)*sat(dot(n,fill));
    vec3 c = s.color*light;
    c += spec*(0.075+0.92*s.polish)*pow(sat(dot(h,n)),mix(23.0,110.0,s.polish));
    c += spec*(0.018+0.82*s.polish)*(strip*vec3(0.47,0.89,1.4)+line*vec3(1.0,0.63,0.28));
    c += rim*mix(vec3(0.9,0.46,0.18),vec3(0.11,0.63,1.0),smoothstep(-0.4,0.4,n.x))*0.64;
    c += s.glow*(0.85+0.26*bands.y+0.6*bands.z);
    return max(c,vec3(0.0));
}

// The iris moves underneath the lid. The corners remain attached to the face.
vec3 setEye(vec3 rgb,vec2 local,vec2 axes,float side,float slope,float openness,
            vec3 bands,vec2 accent,float blink,float drop,float progress,float px) {
    vec2 e = local;
    e.y -= slope*e.x;
    e /= axes;
    if (abs(e.x)>1.32 || abs(e.y)>1.46) return rgb;
    float aperture = hasEyelids() ? eyeOpening*(1.0-blink) : 1.0;
    float x = e.x;
    float arch = pow(max(0.0,1.0-x*x),faceType==2 ? 0.94 : 0.72);
    float base = -0.18*arch;
    float top = base + (openness+0.18)*aperture*arch*(1.0-0.13*x);
    float lower = base - (0.79*openness-0.18)*aperture*arch*(1.0+0.1*x);
    float d = max(max(e.y-top,lower-e.y),abs(x)-1.0);
    if (faceType==5) d=length(e)-1.0;
    float fade = inside(abs(x)-1.01,0.12);
    float aa = px/axes.y;
    if (calibration>0.5) {
        vec2 guide = vec2(e.x*side,e.y);
        vec4 mark = renderEye(guide,side,bands,accent,blink,drop,progress,aa);
        return rgb*(1.0-mark.a)+mark.rgb;
    }
    if (faceType==5) {
        rgb*=1.0-.65*fall(d/.094);
        rgb+=vec3(.22,.29,.46)*trace(d-.078,.039);
    } else {
        rgb *= 1.0-0.92*fade*fall(d/0.155);
        rgb += vec3(0.38,0.43,0.54)*fall((e.y-lower+0.080)/0.035)*fade;
        rgb += vec3(0.065,0.15,0.22)*fall((e.y-top-0.11)/0.08)*fade;
    }
    if (d<aa && aperture>0.002) {
        vec2 globe = vec2(e.x*side,e.y);
        vec4 eye = renderEye(globe,side,bands,accent,0.0,drop,progress,aa);
        float shade = 0.56+0.44*smoothstep(0.0,0.27,top-e.y);
        rgb = mix(rgb,eye.rgb*shade,inside(d,aa)*smoothstep(0.0,0.085,aperture));
    }
    return rgb;
}

// Sample each vane at its attachment to the face. A single colour travels
// down the shaft, leaving the vane's own barbs and outline visible.
vec3 featherPulse(float direction,float along,float layer) {
    vec4 tails=IMG_NORM_PIXEL(kickState,vec2(0.75,0.5));
    if (tails.x<=0.0) return vec3(0);
    float beat=IMG_NORM_PIXEL(kickState,vec2(0.25,0.5)).w;
    vec2 axis=vec2(cos(direction),sin(direction));
    // Evaluate the front at the temple, in the same space as each face.
    vec2 root=vec2(0.46,0.025)+0.42*axis;
    if (faceType==1) root=(root+vec2(0.0,0.16))*vec2(1.0,1.23);
    float angle=atan(root.x,root.y)/6.2831853;
    float y=normalize(root).y;
    float radius=1.014-0.11*y;
    if (faceType==1) radius=0.94-0.085*y-0.15*abs(y);
    if (faceType==3) radius=.728-.101*abs(y);
    if (faceType==4) radius=0.61+0.09*abs(y);
    if (faceType==5) radius=.78+.123*y;
    // Travelling delay in radial units, first along a vane, then to the
    // next row. The impact colour is shared by the whole vane.
    float delay=0.138*layer+0.084*smoothstep(0.46,1.0,along);
    vec3 light=vec3(0.0);
    for (int i=0; i<4; ++i) {
        if (tails[i]<=0.0) break;
        float age=1.0-(tails[i]-afterglow)/waveLife;
        float front=waveFront(age);
        // In fusion the first scales follow the leading petals.
        float offset=waveStyle==0?0.65*petalSpan(front):0.0;
        float dt=front-radius-offset-delay;
        if (dt<=0.0) continue;
        float phase=wavePhase(mod(beat-float(i),6.0),angle,age,offset)+0.84*layer;
        vec3 tint=0.52+0.48*cos(phase+vec3(0.0,4.18879,2.094395));
        float pulse=smoothstep(0.0,0.106,dt)*inside(dt-0.282,0.184);
        light+=pulse*(tint*tint+0.084)*smoothstep(0.0,0.086,tails[i]);
    }
    return light*kickWaves;
}

// Layered, articulated vanes grow from pivots near the temples. The audio
// fans them open at the outer edge without moving the mask or its eyes.
Surface plumage(vec2 b,vec3 bands,float t,float layer,float px) {
    float species = float(faceType);
    vec2 pivot=vec2(0.46,0.025);
    // Compress the taller rows vertically to fit the projection.
    vec2 v=b-pivot;
    v.y*=1.0+0.14*layer;
    float r=length(v);
    float a=atan(v.y,v.x+0.00001);
    float spread = 0.024*sin(t+species)+0.047*bands.y;
    float turn = 0.23+0.18*sin(species*1.9);
    if (faceType==0) turn=-0.12;
    if (faceType==3) turn=-0.043;
    if (faceType==5) turn=0.53;
    float twist = turn*r + 0.085*sin(4.8*r+t)*windStrength;
    float n = faceType==4 ? 5.0 : 7.0;
    if (faceType==0) n=11.0;
    if (faceType==5) n=9.0;
    float span = 1.47+spread;
    float stepAngle = 2.0*span/n;
    if (faceType==0) { twist=turn*r+0.055*sin(6.5*r-t); stepAngle*=0.585; }
    if (faceType==3) { twist=turn*r+.068*sin(t+3.*r); stepAngle*=.67; }
    if (faceType==5) { twist=turn*r+0.065*sin(6.0*r-t); stepAngle*=0.63; }
    float stagger=0.5*mod(layer,2.0);
    n+=2.0*stagger;
    float u = (a-twist)/stepAngle;
    float id = floor(u+0.5-stagger)+stagger;
    float width = abs(u-id)*2.0;
    float flank = sat(abs(id)*2.0/n);
    float size = (1.23-0.37*flank+0.11*sin(3.7*id+species+1.7))
               * (0.97+0.022*sin(t+id)+0.026*bands.x);
    if (faceType==0) size=1.25-0.32*flank+0.043*sin(3.0*id);
    if (faceType==3) size=1.31-.22*flank+.048*cos(3.*id);
    if (faceType==4) size=1.26-0.38*flank;
    if (faceType==5) size=1.18-0.27*flank+0.08*cos(2.7*id);
    size=clamp(size*(0.80+0.21*layer),0.10,1.46);
    float along = r/size;
    float taper = (1.0-0.99*smoothstep(0.63,1.023,along))*0.995;
    if (faceType==0) taper=1.02-0.99*smoothstep(0.56,1.02,along);
    if (faceType==3) taper=1.05-1.06*smoothstep(0.47,1.05,along);
    taper*=1.0-0.065*layer;
    float d=max(max((width-taper)*r*stepAngle*0.5,(along-1.0)*size),
                max(abs(id)-0.5*n,0.117-r));
    d=max(d,abs(b.y)-1.078);
    float tube = min(1.1,width/max(0.065,taper));
    float lens = length(vec2((along-0.665)*4.8,tube*1.42));
    float k=0.5+0.5*cos(7.0*along+id*0.58+species);
    float ribs = abs(sin(62.0*along-5.0*tube));
    float path = tube+0.07*cos(16.0*along);
    float height = 0.095*dome(d,0.105)+0.029*fall(lens)+0.003*ribs;
    float trim = trace(path-0.82,0.12)+trace(lens-1.0,0.10);
    float beads = length(vec2(fract(along*22.0)-0.5,(tube-0.46)*1.94));
    float lights = trace(beads,0.29)*band(along,0.28,0.54,0.018);
    vec3 amethyst=mix(vec3(0.19,0.054,0.39),vec3(0.035,0.21,0.44),k);
    vec3 edge=mix(vec3(0.73,0.14,0.93),frost,k);
    if (faceType==0) { amethyst=vec3(0.044,0.19,0.33); edge=mix(frost,fire,k); }
    if (faceType==3) { amethyst=vec3(.22,.041,.42); edge=mix(frost,vec3(1.,.063,.25),k); }
    if (faceType==4) { amethyst=vec3(0.17,0.08,0.16); edge=mix(frost,brass,k); }
    if (faceType==5) { amethyst=vec3(0.36,0.04,0.24); edge=mix(vec3(0.93,0.1,0.38),frost,k); }
    if (layer==1.0) {
        amethyst=mix(amethyst,vec3(0.03,0.32,0.45),0.56);
        edge=mix(edge,frost,0.63);
    } else if (layer==2.0) {
        amethyst=mix(amethyst,vec3(0.32,0.046,0.285),0.58);
        edge=mix(edge,vec3(0.98,0.26,0.62),0.61);
    }
    vec3 base = mix(amethyst,brass,sat(trim+inside(d+0.009,0.005)*0.04));
    float lit = 0.58+0.31*cos(14.0*r-2.0*t+id*0.7);
    vec3 glow = brass*(0.37*trim+trace(d+0.008,0.008)*0.80)+edge*(
                (0.4+lit)*lights+lit*trace(path-0.22,0.105)+1.5*fall(2.9*lens)
                +0.75*trace(lens-0.63,0.08)+0.13*fall(lens));
    if (faceType==0) glow=mix(fire,edge,0.38*layer)*trace(d+0.010,0.009)
                         +mix(frost,edge,0.45*layer)*(0.16+0.40*lit)*pow(ribs,3.0);
    if (faceType==3) glow=vec3(1.,.34,.57)*trace(d+.014,.014)+edge*lit*trace(tube-.38,.19);
    if (d<1.32*px && kickWaves>0.0) {
        vec3 pulse=featherPulse(id*stepAngle+0.4*turn,along,layer);
        float shaft=trace(tube,0.20);
        float border=trace(d+0.011,0.015);
        float barbs=0.115+0.42*sq(ribs);
        float enamel=0.56*fall(lens)+1.15*trace(lens-0.74,0.1);
        glow+=pulse*(barbs+1.46*shaft+border+0.75*trim+lights+enamel);
    }
    return Surface(d,height+0.011*trim,base,0.56,glow);
}

// Hold the eye sockets steady for mapping. The jaw follows the bass,
// the cheeks follow the midrange and short accents lift ears and brows.
vec3 expression(vec3 bands,float t) {
    vec4 elapsed=vec4(waveLife+afterglow)-IMG_NORM_PIXEL(kickState,vec2(.75,.5));
    vec4 attacks=smoothstep(vec4(0.),vec4(.098),elapsed)*
                 (1.0-smoothstep(vec4(.106),vec4(.345),elapsed));
    float beat=max(max(attacks.x,attacks.y),max(attacks.z,attacks.w));
    vec3 idle=vec3(.27+.25*sin(2.17*t),.49+.47*sin(1.38*t+.6),
                   .73*pow(.5+.5*cos(2.61*t-.9),8.0));
    vec3 sound=vec3(.68*beat+.42*bands.x,1.23*bands.y+.28*beat,
                    bands.z*1.35+.38*beat);
    return clamp(idle*motion+sound*audioActions,0.,1.);
}


// Construct the frontal silhouette from a broad forehead, a shallow
// temporal hollow, cheek arches, two mandibular planes and a level chin.
float faceOutline(vec2 b) {
    float x=b.x, y=b.y;
    float temple=0.686-0.028*fall((y-0.153)/0.144)+0.014*fall((y+0.075)/0.104);
    float side=x-temple+0.068*sq(max(y-0.3,0.0));
    float forehead=0.87*x+0.47*y-0.818;
    float crown=y+0.436*x*x-0.913;
    float top=-softUnion(-side,-forehead,0.107);
    top=-softUnion(-top,-crown,0.126);
    float mandible=0.969*x-0.25*y-0.681;
    float jaw=0.571*x-0.821*y-0.814;
    float chin=-y+0.12*x*x-0.876;
    float bottom=-softUnion(-mandible,-jaw,0.078);
    bottom=-softUnion(-bottom,-chin,0.052);
    return -softUnion(-top,-bottom,0.047);
}

// Orient the facial planes independently of the rays in the background.
vec4 ascent(vec2 p,vec3 bands,vec2 accent,float blink,float drop,
            float progress,float px,float t) {
    vec2 b=vec2(abs(p.x),p.y);
    float x=b.x, y=b.y;
    float side=p.x<0.0 ? -1.0 : 1.0;
    vec2 eye=b-vec2(0.306+0.138*(eyeSeparation-0.494),0.125);
    vec3 act=expression(bands,t);
    float pulse=0.5+0.5*sin(t);
    float delight=act.y+.16*motion*sin(1.6*t+side*.61);
    float lift=.063*act.z+.033*act.x+.009*side*motion*sin(1.5*t);
    float phase=t;
    float flow=0.17+0.66*motion+0.14*bands.y;
    float up=phase*2.0;
    float head=faceOutline(b);
    float cheek=bump(b,.398,-.078+.32*(x-.40)+.051*delight,.174,.146);
    float cheekHollow=bump(b,0.49,-0.357+0.87*(x-0.442),0.154,0.213);
    float eyelid=bump(eye,0.0,0.0,0.149,0.069);
    float socket=bump(eye,0.0,0.024,0.222,0.126);
    float brow=eye.y-.13-lift+1.72*sq(eye.x-.048);
    float brows=fall(brow/0.098)*fall(eye.x/0.239);
    float nose=bump(b,0.0,-0.047,0.094,0.256);
    float tip=bump(b,0.0,-0.203,0.093,0.073);
    float wing=bump(b,0.102,-0.231,0.061,0.064);
    float nostril=bump(b,0.087,-0.256+0.038*fall((x-0.112)/0.061),0.047,0.018);
    float septum=bump(b,0.0,-0.257,0.041,0.051);
    float baseNose=bump(b,0.0,-0.265,0.146,0.057);
    float chin=bump(b,0.0,-0.747,0.196,0.106);
    float mouth=bump(b,0.0,-0.436,0.282,0.166);
    float smile=.069*delight-.019*act.x;
    float corners=bump(b,.248,-.49+smile,.042,.034);
    float lip=y+.489-.004*fall((x-.099)/.095)+.002*fall(x/.038)-smile*sq(sat(x/.248));
    float spread=1.0-smoothstep(0.068,0.268,x);
    float upper=(0.062+0.020*fall((x-0.060)/0.069))*spread;
    float lower=0.084*sqrt(spread);
    float gap=(.006+.078*act.x+.016*bands.x)*spread;
    float lips=inside(max(lip-upper,-lip-lower-gap),0.008)*inside(x-0.261,0.012);
    float crease=trace(lip+0.5*gap,0.013+gap)*inside(x-0.264,0.017);

    // The temples slope away from the frontal plane. The cheekbones
    // catch light above the jaw even with the ornaments turned off.
    float plane=x-0.503+0.081*fall((y-0.17)/0.18)+0.165*smoothstep(0.24,0.87,-y);
    float h=0.68-0.30*x*x-0.17*sq(y-0.03)-0.78*(plane+sqrt(plane*plane+0.014));
    h+=0.079*cheek-0.054*cheekHollow+0.056*brows-0.126*socket+0.062*eyelid;
    h+=0.154*nose+0.125*tip+0.075*wing+0.039*septum-0.029*baseNose;
    h+=0.062*mouth+0.084*chin-0.026*corners;
    h+=0.012*bump(b,0.041,-0.343,0.021,0.056);
    h+=spread*(0.055*fall((lip-upper*0.61)/0.043)+0.065*fall((lip+lower*0.52+gap)/0.045));
    h-=0.014*crease+0.029*bump(b,0.0,-0.608,0.147,0.06);
    h-=0.053*fall(head/0.063)*inside(y-0.63,0.127);
    vec2 g=vec2(dFdx(h)*sign(dFdx(p.x)),dFdy(h)*sign(dFdy(p.y)))/px;
    vec3 n=normalize(vec3(-g,1.0));
    float nl=sat(dot(n,normalize(vec3(-0.14+0.097*sin(phase),0.83,0.91))));
    float fresnel=sq(1.0-n.z);
    float shade=0.25+0.75*nl;
    vec3 indigo=vec3(0.046,0.04,0.21);
    vec3 blue=vec3(0.094,0.40,0.88);
    vec3 coral=vec3(1.0,0.13,0.246);
    vec3 sun=vec3(1.0,0.58,0.047);
    vec3 white=vec3(1.0,0.968,0.89);
    float warm=smoothstep(0.02,1.03,y+0.54*x+0.096*sin(5.0*y-up));
    float center=fall(x/0.39);
    float corona=smoothstep(0.23,0.89,y+0.44*x);
    // Field lines bend over brows and cheeks, flow around the lips and
    // straighten as they stream into the column of light above the forehead.
    float field=x-0.151*h+0.096*cheek-0.047*socket-0.045*brows
              -0.048*wing-0.023*tip+0.036*mouth-0.020*chin;
    field+=0.031*sin(10.0*y-2.0*x+0.35*sin(phase))*sin(7.0*x);
    field+=0.034*flow*sin(18.0*y+3.0*x-up)*sin(5.0*x+1.0);
    field=mix(field,x+0.046*flow*sin(12.0*y-up)*sin(9.0*x),smoothstep(0.5,1.04,y));
    field+=0.082*sin(11.0*x+10.0*y+0.5*sin(phase))*bump(b,0.31,-0.292,0.26,0.194);
    const float freq=143.0;
    float stripes=freq*field+3.0*h*inside(y-0.63,0.19)-2.0*phase+(0.31+0.74*flow)*sin(16.0*y-up);
    float eddy=length((b-vec2(0.244,-0.202))*vec2(1.03,1.29));
    stripes=mix(stripes,119.0*eddy-2.0*phase+4.7,0.70*fall(eddy/0.155));
    float ridge=0.5+0.5*cos(stripes)*(1.0-smoothstep(1.8,4.2,fwidth(stripes)));
    float track=pow(ridge,2.9);
    float drift=0.5+0.5*cos(9.0*y-2.0*phase+3.0*h+1.54*sin(6.0*x));
    float front=0.5+0.5*sin(5.0*y-up+1.5*cos(6.0*x));
    vec3 base=mix(indigo,blue,shade);
    base=mix(base,vec3(0.91,0.852,1.0),sat(0.84*nl+0.18*center+0.22*cheek));
    base=mix(base,mix(coral,sun,corona),warm*(0.29+0.45*corona));
    base*=0.78+0.22*drift;
    vec3 thread=mix(coral,sun,warm);
    thread=mix(thread,white,0.41*front+0.36*nl);
    vec3 rgb=mix(base,thread,0.48*ridge+0.12*track);
    rgb+=vec3(0.23,0.36,0.53)*pow(nl,6.0)*(0.36+0.47*center);
    rgb+=thread*track*(0.09+0.19*drift+0.22*bands.z);
    rgb+=sun*corona*(0.10+0.21*ridge);
    rgb+=white*bump(b,0.0,0.54,0.138,0.3)*(0.12+0.064*pulse);
    rgb+=blue*(0.21*cheek+0.11*chin)*(1.0-0.54*ridge);
    float alabaster=0.31*fall((x-0.255)/0.216)*fall((y+0.134)/0.274)+0.20*chin;
    rgb+=vec3(0.76,0.84,1.0)*alabaster*(0.89-0.57*ridge);
    rgb*=1.0-0.37*cheekHollow;
    rgb+=vec3(0.18,0.26,0.37)*fall((x-0.023)/0.069)*fall((y+0.065)/0.219)*(1.0-0.46*ridge);
    rgb*=0.55+0.45*shade;
    rgb=rgb/(1.0+0.27*max(rgb-0.68,vec3(0.0)));
    rgb=mix(rgb,indigo+blue*0.27*ridge,sat(0.64*socket+0.77*baseNose+0.76*corners));
    rgb=mix(rgb,vec3(0.055,0.033,0.097),smoothstep(0.06,0.74,nostril));
    vec3 lipTint=mix(indigo,vec3(0.49,0.22,0.43),shade)+vec3(0.10,0.14,0.26)*track;
    lipTint+=vec3(0.41,0.53,0.61)*fall((lip+0.032+gap)/0.024)*spread*(0.82+0.18*ridge);
    rgb=mix(rgb,lipTint,lips);
    rgb=mix(rgb,vec3(0.042,0.011,0.078),max(crease,0.71*corners));
    rgb+=sun*(0.41*trace(head+0.008,0.012)+0.29*fresnel);
    rgb+=white*0.14*trace(head+0.014,0.009);
    // Ears and raised helix.
    vec2 earUV=tilt(b-vec2(0.692,-0.105),-0.162);
    float ear=oval(earUV,vec2(0.0),vec2(0.121,0.230));
    float cartilage=oval(earUV,vec2(-0.017,-0.009),vec2(0.085,0.154));
    vec3 ears=mix(indigo,coral,0.69*fall((ear+0.03)/0.048));
    ears+=sun*(0.98*trace(ear+0.012,0.014)+0.65*trace(cartilage,0.022));
    ears+=blue*0.6*fall((cartilage+0.027)/0.026);
    ears+=white*0.58*bump(earUV,0.014,-0.152,0.032,0.028);
    rgb=mix(ears,rgb,inside(head,0.012));
    float crownBlend=min(1.0,1.34*ornaments)*smoothstep(0.50,0.83,y)*fall(x/0.51);
    float alpha=inside(min(head,ear),px+0.21*crownBlend);
    // Preserve a clean matte with the halo dialled down.
    alpha*=1.0-crownBlend*smoothstep(0.58,0.92,y);
    rgb=mix(rgb,mix(coral,sun,0.77)+vec3(0.12,0.36,0.21)*ridge,
            crownBlend*smoothstep(0.57,0.83,y));
    vec4 bloom=kickPattern(b,length(b)-0.063*sat(h),bands,px);
    float mask=1.0-0.74*sat(lips+nostril+crease);
    rgb=glaze(rgb,bloom*mask,0.25+0.65*ridge);
    // The orbit has a dark sweep at the outer canthus and a reflected
    // lower rim. Both curves follow the projected eye spacing.
    float wingLine=eye.y-0.092+2.41*sq(eye.x-0.024);
    float liner=band(eye.x,-0.165,0.267,0.046);
    rgb+=sun*(.41+.7*act.z)*trace(brow,.009)*fall((eye.x-.04)/.172);
    float stars=length(vec2(fract((eye.x-.04)*21.)-.5,(brow-.038)*23.));
    rgb+=white*trace(stars,.23)*fall((eye.x-.04)/.164)*(.4+.68*act.z);
    rgb=mix(rgb,indigo*0.45,0.68*fall(wingLine/0.024)*liner*(0.36+0.64*eyeOpening*(1.0-blink)));
    rgb+=vec3(0.26,0.27,0.39)*trace(eye.y+0.068-0.71*eye.x*eye.x,0.013)*fall(eye.x/0.136);
    vec2 gazePlane=vec2(eye.x,eye.y+0.028*sq(eye.x/0.166)-0.015);
    rgb=setEye(rgb,gazePlane,vec2(0.164,0.145),side,-0.006,(.438+.15*act.z-.104*delight),bands,accent,blink,drop,progress,px);
    // Neck and shoulders below the chin. The outer ribs blend into
    // the same travelling waves as the temples and the coronal stream.
    float radius=length(b*vec2(0.79,1.0));
    float a=atan(x+0.0001,y+0.003);
    float neckWidth=0.516+0.078*sq(y+0.77)+0.16*exp(5.7*(-y-1.22));
    float neck=x-neckWidth;
    float collar=smoothstep(0.48,0.89,-y)*inside(neck,0.022);
    float tendon=x-0.12*sq(y+0.61)-0.072*sin(5.0*y+phase);
    float cord=0.5+0.5*cos(106.0*(x/(1.0+1.64*sq(min(0.0,y+0.92))))+9.0*tendon-up);
    float throat=x-0.49*(y+1.07);
    float throatLight=fall(throat/0.044);
    vec3 neckRGB=mix(indigo,coral,0.26*cord+0.27*throatLight);
    neckRGB+=blue*smoothstep(0.4,1.1,x)*(0.63+0.39*cord);
    neckRGB+=sun*(0.72*exp(-14.0*abs(neck))+0.35*pow(cord,4.0)*smoothstep(0.15,0.52,x));
    neckRGB*=0.28+0.74*smoothstep(-0.08,0.38,head);
    neckRGB+=coral*(0.22*throatLight+0.13*cord)*drift;
    float rays=90.0*a+(1.1+3.6*flow)*sin(4.7*radius-2.0*phase+9.0*a)+0.82*sin(22.0*a+phase);
    float blade=0.5+0.5*sin(rays);
    float ribbon=0.5+0.5*cos(21.0*radius-4.0*phase+2.4*sin(rays*0.5));
    float fringe=0.5+0.5*cos(70.0*radius-6.0*phase+sin(rays));
    float hot=smoothstep(-0.25,1.45,y+0.24*sin(5.0*radius-up));
    float widthRay=1.53+0.10*sin(11.0*a+phase)+0.09*blade+0.083*bands.x;
    float haze=inside(radius-widthRay,0.32);
    vec3 aura=mix(vec3(0.025,0.52,0.84),vec3(0.76,0.042,0.54),smoothstep(-0.86,0.2,y));
    aura=mix(aura,mix(coral,sun,smoothstep(0.96,1.64,y)),hot);
    aura=mix(aura,blue,0.5*smoothstep(0.9,1.53,radius));
    vec3 halo=aura*(0.24+0.78*blade+0.36*ribbon)+0.12*pearl*pow(blade,4.0)*fringe;
    halo+=coral*0.61*exp(-3.0*abs(head));
    float column=fall(x/(0.162+0.46*sq(y-0.88)))*smoothstep(0.57,1.21,y);
    float sparks=ridge;
    halo=mix(halo,sun*(0.76+0.65*sparks)+white*0.38*fringe,column);
    halo+=sun*column*(0.51+0.45*bands.x);
    // Continue the forehead filaments through the top of the silhouette.
    float plume=fall(x/(0.30+0.174*sin(2.3*y+0.41*sin(phase))))*smoothstep(0.46,0.86,y);
    halo=mix(halo,mix(vec3(1.0,0.21,0.018),vec3(1.0,0.90,0.38),sparks)+sun*0.22,plume);
    float auraAlpha=sat(ornaments*(1.0+0.71*plume))*max(haze,column*inside(y-1.49,0.14));
    float trim=inside(radius-1.74,0.16);
    float lowerFade=smoothstep(-1.61,-1.42,y);
    collar*=lowerFade*trim*min(1.0,ornaments*1.5);
    halo=glaze(halo,bloom*0.74,blade);
    neckRGB=glaze(neckRGB,bloom*0.72,cord);
    vec3 back=neckRGB*collar+halo*auraAlpha*(1.0-collar);
    float coverage=collar+auraAlpha*(1.0-collar);
    return vec4(clamp(rgb,0.0,1.0)*alpha+min(back,vec3(coverage))*(1.0-alpha),alpha+coverage*(1.0-alpha));
}


// Ribbed gill plates around a dark open jaw. Each tooth has its own
// centreline, radius and depth so the back row stays behind the lip.
Surface abyss(vec2 p,vec2 b,vec2 eye,vec3 bands,float t) {
    float x=b.x,y=b.y;
    float a=atan(y+0.116,x+0.0001);
    float r=length(b+vec2(0,0.116));
    float shell=oval(b,vec2(0,-0.102),vec2(0.987,0.868));
    vec3 act=expression(bands,t);
    float hinge=-.05+.092*act.x+.012*bands.x;
    vec2 aperture=vec2(.726+.038*act.y,.419+hinge);
    vec2 mouth=(b-vec2(0.0,-0.404-hinge))/aperture;
    float u=atan(mouth.y,mouth.x+0.0001);
    float v=length(mouth)-1.0;
    float lip=0.435*v;
    float orbit=length(eye*vec2(1.0,1.08));
    float folds=.5+.5*cos(36.*r+4.*sin(2.*a+act.y)-3.*a-1.45*act.x*sat(x));
    float brow=orbit-0.29+0.043*cos(a*7.0);

    float spine=0.5+0.5*cos(22.0*a+4.0*r);
    float cheek=smoothstep(0.55,0.9,x);
    float serration=0.039*spine+0.11*pow(spine,5.0);
    float crest=band(y,0.11,0.86,0.07);
    float d=shell-serration*(0.38+0.62*crest);
    float z=0.32*dome(shell,0.67)+0.021*folds+0.065*spine*cheek
           +0.111*fall(lip/0.08)+0.085*fall(brow/0.061);
    vec3 color=mix(vec3(0.035,0.10,0.164),vec3(0.04,0.47,0.48),folds);
    color=mix(color,brass,0.6*trace(brow,0.051)+0.32*trace(lip-0.018,0.025));
    float pores=ticks(2.0*u,29.0);
    vec3 glow=frost*(0.84*trace(length(vec2(pores*0.117,lip-0.067)),0.018)
               +0.51*trace(brow-0.033,0.008)+0.31*trace(d+0.011,0.014)
               +(.24+.41*act.z)*pow(spine,6.0)*cheek);
    float gill=36.*(r+.14*y*y)-3.*act.x;
    float slit=pow(.5+.5*cos(gill),6.)*cheek*band(y,-.53,.035,.12);
    z-=slit*.034;
    color*=1.-.6*slit;
    glow+=mix(frost,brass,act.y)*slit*(.31+.84*act.x);
    glow+=fire*(0.44*trace(lip,0.018)+0.32*trace(orbit-0.263,0.011));
    Surface s=Surface(d,z,color,0.46,glow);
    if (v<0.0) {
        float f=u*6.5;
        float id=floor(f+0.5);
        float len=(0.32+0.24*sq(cos(id*1.71))+0.11*sq(sin(id*0.73)))*smoothstep(0.0,0.57,abs(u));
        float q=min(1.0,-v/max(len,0.0001));
        float width=0.35*(1.0-q)*(1.0-0.4*q);
        float tooth=abs(f-id-0.073*sin(4.0*q));
        float fang=inside(tooth-width,0.065)*inside(-v-len,0.024);
        float root=smoothstep(0.0,0.13,q);
        s.color=mix(vec3(0.006,0.002,0.024),mix(brass,pearl,sat(q+0.18)),fang*root);
        s.z=0.043*fang+0.065*sqrt(max(0.0,width*width-tooth*tooth));
        s.polish=0.18*fang;
        s.glow=mix(vec3(0.004,0.002,0.011),mix(fire,vec3(0.9,0.86,0.59),sat(q)),fang*(0.22+0.53*root));
        float throat=fall((v+.67)/.2)*(.5+.5*sin(31.*v-3.*t+3.*sin(6.*u)));
        s.glow+=fire*exp(13.0*v)*.25+vec3(.21,.095,.63)*throat*(.13+.74*act.x)*(1.-fang);
        s.glow+=brass*fang*fall((q-.86+.21*act.x)/.106)*(.38+.68*act.z);
    }
    // A thin arched stalk, lit from the droplet at its tip.
    float bend=.14*motion*sin(t*1.4)+.31*act.z;
    vec2 hook=tilt(p-vec2(-.035,.774),bend)-vec2(.225,0.);
    float stalk=max(abs(length(hook)-.225)-.014,-.079-hook.y);
    float lamp=length(hook-vec2(.225,.0));
    if (min(stalk,lamp-0.102)<s.dist) {
        s.dist=min(stalk,lamp-0.102);
        s.z=0.14*dome(s.dist,0.105);
        s.color=metal;
        s.glow=mix(frost,fire,act.z)*(.36+.74*trace(lamp-.082,.008))
              +vec3(.96,.88,.54)*(1.35+act.x)*fall(lamp/(.047+.034*act.x));
    }
    return s;
}


// Stationary layers of pigment, sampled in the material's own coordinates.
float pigmentSeed(vec2 p) {
    vec3 q=fract(p.xyx*vec3(.137,.173,.119));
    q+=dot(q,q.yzx+19.19);
    return fract((q.x+q.y)*q.z);
}

float wash(vec2 p) {
    vec2 i=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(pigmentSeed(i),pigmentSeed(i+vec2(1.,0.)),f.x),
               mix(pigmentSeed(i+vec2(0.,1.)),pigmentSeed(i+1.),f.x),f.y);
}

vec4 inkLayer(vec3 c,float coverage) {
    return vec4(clamp(c,0.,1.)*coverage,coverage);
}

// Filaments grow along the bend of each stalk. Each row has a different
// spacing, and the ends trail the current more than the roots do.
vec4 gillFan(vec2 b,float k,float side,vec3 act,float t,float px) {
    vec2 root=vec2(.669-.113*k,-.142+.194*k);
    float phase=1.9*t+2.15*k+.31*side;
    float angle=.135+.523*k+.132*motion*sin(phase)+.093*act.z+.091*(k-.88)*act.x;
    vec2 q=tilt(b-root,angle);
    float reach=.916-.089*k+.025*act.x;
    float u=sat(q.x/reach);
    float arch=sin(3.14159*u);
    float bend=-.113*arch+.049*arch*sin(6.3*u-1.67*k)
              +u*u*(.034+.048*motion)*sin(phase-3.5*u);
    float y=q.y-bend;
    float shaft=.075*(1.-u)+.005+.008*sin(6.*u)*arch;
    float dist=length(vec2(q.x-reach*u,y))-shaft;
    float v=abs(y);
    if (v>.38 || q.x<-.08 || q.x>reach+.07) return vec4(0.);
    vec3 coral=vec3(1.,.13,.235);
    vec3 gold=vec3(1.,.66,.118);
    vec3 lagoon=vec3(.075,.80,.86);
    float plume=smoothstep(.01,.18,arch);
    float mist=plume*fall(v/(.023+.17*arch));
    float fan=.64*mist;
    vec3 threads=fan*mix(vec3(.31,.017,.39),coral,.5+.48*sin(7.*u+side));
    for (int j=0;j<3;++j) {
        float row=float(j);
        float f=(49.+13.*row)*u-(13.+row)*v+1.33*sq(v/.26)*sin(8.*u-phase+row)
              +.52*sin(22.*v+6.*u+row+.36*phase)+.29*sign(y)
              +.34*wash(vec2(u*21.+11.*row,29.*v))*smoothstep(.0,.16,v);
        float id=floor(f+.5);
        float seed=pigmentSeed(vec2(id+17.*k,side+7.*row+sign(y)));
        float spread=(.223-.03*row)*pow(max(0.,arch),.64)*(.68+.62*seed);
        spread*=1.+.16*act.x+.09*sin(phase+id*.16);
        float h=sat(v/max(.001,spread));
        float edge=max(v-spread,max(.045-q.x,q.x-reach+.003));
        float w=(.56-.44*h)*(.69+.46*seed);
        float barb=inside(edge,px*1.4)*inside(abs(f-id)-w,min(.53,px*(57.+row*19.)));
        vec3 dye=mix(vec3(.18,.014,.412),vec3(1.,.054,.61),sat(.62*h+.19*row+.52*seed));
        dye=mix(dye,mix(coral,gold,.52*seed),sat(.57*seed+.74*cos(5.1*u-1.3*k+row)-.21));
        dye*=.66+.42*seed+.14*cos(24.*v);
        dye=mix(dye,lagoon,.37*smoothstep(.77,.985,u));
        dye+=vec3(.9,.44,.57)*pow(h,5.)*(.12+.64*seed);
        float a=barb*(.73+.24*seed);
        threads=mix(threads,dye,a);
        fan+=a*(1.-fan);
    }
    float rib=y/max(.007,shaft);
    float veins=.5+.5*sin(12.*rib+2.*sin(9.*u));
    vec3 stem=mix(lagoon,gold,smoothstep(.05,.58,u));
    stem=mix(stem,coral,.52*smoothstep(.3,1.,rib));
    stem*=.53+.39*fall((rib-.17)/.8)+.09*veins;
    stem+=vec3(1.,.82,.62)*(.34*trace(rib-.4,.115)+.48*trace(dist+.006,.009));
    vec3 light=featherPulse(angle,u,0.);
    stem+=vec3(.36,.15,.24)*(wash(vec2(u*44.,rib*4.))-.45);
    float core=inside(dist,px);
    vec4 gill=inkLayer(stem+light*.65,core);
    gill+=vec4(threads+light*fan*.54,fan)*(1.-core);
    gill.rgb*=smoothstep(-.025,.29,u)*.77+.23;
    gill.rgb=min(gill.rgb,vec3(gill.a));
    return gill;
}

// A short throat and forefeet fill the lower silhouette. The toes share
// the wrist's motion so the webbing never separates when the bass hits.
vec4 axolotlChest(vec2 b,float side,vec3 act,float t,float px) {
    float phase=t*1.64+side*.86;
    float extend=.024*motion*sin(phase)+.031*act.x;
    float chest=oval(b,vec2(0.,-.335),vec2(.542,.401+extend));
    vec3 teal=vec3(.023,.61,.73);
    vec3 rose=vec3(.94,.087,.338);
    float fold=b.y-.21*sq(b.x);
    vec3 throat=mix(vec3(.036,.044,.182),teal,smoothstep(.15,.63,b.x));
    throat+=rose*.14*fall((fold+.591+extend)/.036);
    throat+=teal*(.42*trace(chest+.018,.018)+.19*wash(vec2(22.*b.x,72.*fold)));
    vec4 back=inkLayer(throat,inside(chest,px));
    vec2 arm=tilt(b-vec2(.358,-.338),-.496-.045*side+.08*motion*sin(phase)+.041*act.y);
    float u=sat(arm.x/.731);
    float offset=.145*sin(3.52*u)+extend*u;
    vec2 hand=tilt(arm-vec2(.731,-.054+extend),-.36+.073*sin(phase)*motion);
    float w=.121-.061*u+.023*fall((u-.61)/.23);
    float limb=length(vec2(arm.x-.731*u,arm.y-offset))-w;
    float toes=oval(hand,vec2(.038,-.007),vec2(.104,.099));
    for (int i=0;i<4;++i) {
        float a=float(i)-1.5;
        vec2 tip=tilt(hand,-.20+a*(.465+.047*act.x));
        float l=.29-.051*abs(a)+.02*sin(2.*a+side);
        float finger=length(vec2(tip.x-clamp(tip.x,0.,l),tip.y))-(.041-.032*sat(tip.x/l));
        toes=softUnion(toes,finger,.023);
    }
    float d=softUnion(limb,toes,.03);
    float stroke=.54*wash(arm*vec2(19.,52.))+.46*wash(arm*vec2(73.,109.));
    vec3 hue=mix(teal,rose,.5+.45*cos(10.5*u+1.75*side+.79*stroke));
    hue=mix(hue,vec3(1.,.53,.17),.42*fall((u-.81)/.14));
    hue=mix(hue,mix(teal,vec3(.32,.087,.643),.5+.43*side),smoothstep(.017,.221,hand.x));
    hue*=.36+.56*stroke+.33*fall((arm.y-offset-.031)/.045);
    hue+=mix(teal,vec3(.95,.79,.832),stroke)*trace(d+.008,.012)*.53;
    hue+=vec3(1.,.58,.23)*.31*smoothstep(.64,.85,stroke);
    hue*=smoothstep(.19,.85,b.x);
    vec4 leg=inkLayer(hue,inside(d,px));
    return leg+back*(1.-leg.a);
}

// The face is viewed slightly from below. The upper muzzle projects
// forward over a curved vermilion jaw, with a quiet, nearly level mouth.
vec4 axolotl(vec2 p,vec2 b,float side,vec3 bands,vec2 accent,float drop,float progress,float t,float px) {
    vec3 act=expression(bands,t);
    vec4 back=axolotlChest(b,side,act,t,px);
    for(int j=2;j>=0;--j) {
        vec4 fan=gillFan(b,float(j),side,act,t,px);
        back=fan+back*(1.-fan.a);
    }
    float x=b.x,y=b.y;
    float gap=.045*act.x*act.x;
    float mouth=-.129+.027*cos(6.31*x)+.037*pow(x,4.)+.037*act.y*smoothstep(.31,.76,x);
    float lip=y-mouth;
    float open=gap*inside(x-.38,.27);
    float skull=oval(b,vec2(0.,-.012),vec2(.822,.543));
    float cheeks=oval(b,vec2(0.,-.09),vec2(.855,.405));
    float chin=oval(b,vec2(0.,-.176-.79*gap),vec2(.727,.36));
    float d=softUnion(softUnion(skull,cheeks,.086),chin,.094);
    if(d>=px) return back;
    vec2 eye=tilt(b-vec2(.435+.148*(eyeSeparation-.494),.132),.41);
    vec2 e=eye/vec2(.062,.078);
    float orbit=length(e);
    float shade=1.-sat(sq(x/.892)+sq((y+.07)/.63));
    float cheek=bump(b,.59,-.095+.021*act.y,.227,.124);
    float nose=bump(b,0.,-.042,.42,.216);
    float brow=bump(b,.418,.225,.151,.081);
    float cheekLine=y+.6*sq(x)+.158;
    vec2 flow=vec2(p.x,y+.36*x*x+.022*sin(p.x*9.));
    float cloud=wash(flow*vec2(7.,16.));
    float brush=wash(flow*vec2(13.,56.)+1.75*cloud);
    float dust=wash(flow*vec2(63.,111.)+2.12*brush);
    float paint=.53*cloud+.29*brush+.18*dust;
    vec3 peach=vec3(1.,.44,.201);
    vec3 cyan=vec3(.058,.82,.897);
    vec3 mist=vec3(.63,1.,.898);
    vec3 lilac=vec3(.43,.201,.607);
    vec3 amber=vec3(1.,.785,.217);
    float tint=smoothstep(.24,.87,paint+.11*sin(5.*y+5.*p.x));
    vec3 skin=mix(cyan,mist,tint);
    skin=mix(skin,lilac,sat(1.06*cheek+.18*(1.-shade)+.14*sin(22.*cheekLine+3.*cloud)));
    float muzzle=(1.-smoothstep(.27,.625,x+.066*(brush-.5)))*inside(y-.247+.38*sq(x)+.169*(paint-.52),.184);
    skin=mix(skin,mix(peach,amber,smoothstep(-.15,.16,y+.231*(paint-.42))),muzzle);
    skin=mix(skin,vec3(1.,.28,.381),sat(.54*cheek+.24*inside(lip,.12)));
    skin*=.51+.27*sqrt(shade)+.17*paint+.16*brush;
    skin+=vec3(.98,.89,.783)*(.126*nose+.147*brow+.193*paint);
    skin+=vec3(.17,.119,.162)*(dust-.51);
    // Small clusters of pigment follow the curvature of the cheekbones.
    vec2 cells=flow*vec2(19.,29.)+vec2(1.4*brush,.38*cloud);
    float seed=pigmentSeed(floor(cells));
    float spots=trace(length(fract(cells)-.5),.095+.259*seed);
    skin+=mix(peach,mist,seed)*spots*(.12+.43*cheek+.12*bands.z);
    float contour=flow.y-.025*sin(7.*flow.x+2.4*cloud);
    float filigree=sin(144.*contour+3.*brush+5.*cloud);
    skin+=vec3(.083,.104,.143)*filigree*(.27+.56*cheek+.15*cloud);
    float nares=length(tilt(b-vec2(.159,-.007),.47)/vec2(.013,.017));
    skin+=amber*.29*trace(nares-1.29,.39);
    skin=mix(skin,vec3(.405,.166,.067),.65*inside(nares-.78,.41));
    // Shadow under the lip and a translucent roll on the lower jaw.
    float under=lip+open;
    float shadow=smoothstep(.0,.40,-under);
    vec3 jaw=mix(vec3(.885,.282,.085),vec3(.65,.061,.244),smoothstep(.0,.276,-under));
    jaw=mix(jaw,vec3(.081,.034,.20),shadow*.95);
    jaw=mix(jaw,lilac,smoothstep(.44,.89,x)*.78);
    float stroke=wash(vec2(11.*p.x,112.*(under+.07*sq(x)))+cloud*.98);
    jaw*=.57+.33*sqrt(shade)+.19*paint+.05*brush;
    jaw+=vec3(.125,.062,.058)*(stroke-.49);
    jaw+=vec3(.81,.204,.24)*(.133*fall((under+.14)/.18)+.101*(dust-.43));
    jaw+=vec3(.137,.186,.523)*trace(d+.017,.021)*smoothstep(.38,.94,x);
    jaw+=peach*(.24*trace(under+.014,.014)+.12*fall((under+.06)/.059));
    float lips=inside(x-.64,.125);
    skin=mix(skin,jaw,inside(under,.008));
    skin=mix(skin,vec3(.28,.058,.063),lips*inside(max(lip,-under)-.002,.005)*(.46+.49*act.x));
    skin+=vec3(.97,.61,.26)*lips*(.13*trace(lip-.010,.008)+.11*trace(under+.014,.009));
    skin+=mist*(.22*trace(d+.013,.011)+.34*fall((d+.029)/.055))*smoothstep(-.431,.31,y);
    vec4 wave=kickPattern(b,length(b)-.017*shade,bands,px);
    skin=glaze(skin,wave*(.042+.51*smoothstep(.012,.154,abs(lip))),brush);
    // A dark wet cornea with a thin coloured iris. Keep the original
    // gaze, dilation and expanding iris controls inside that cornea.
    if (orbit<2.45) {
        float aa=px/.074;
        skin=mix(skin,vec3(.226,.056,.247),.59*fall((orbit-1.12)/.375));
        skin+=mix(peach,mist,smoothstep(-.5,.5,e.y))*(.34*trace(orbit-1.19,.116)+.14*trace(orbit-1.51,.079));
        vec2 globe=vec2(side*e.x,e.y);
        vec4 pupil=renderEye(globe,side,bands,accent,0.,drop,progress,aa);
        vec3 lens=vec3(.009,.009,.039)+pupil.rgb*mix(.117,.86,progress);
        lens+=vec3(.063,.086,.208)*fall((orbit-.81)/.146);
        lens+=pearl*(.113*fall((e.y-.54)/.246)+.94*bump(globe,-.28,.54,.176,.144)+.6*bump(globe,.09,.726,.071,.072));
        if(calibration>.5) lens=pupil.rgb;
        skin=mix(skin,lens,inside(orbit-1.,aa));
    }
    vec4 face=inkLayer(skin,inside(d,px));
    return face+back*(1.-face.a);
}

// Mountain oracle. The horn follows a tapered spiral from the crown down
// to the curl at the jaw. Transverse rings follow its changing radius.
Surface oracle(vec2 p,vec2 b,vec2 eye,vec3 bands,float t) {
    float x=b.x,y=b.y;
    vec3 act=expression(bands,t);
    float drift=windStrength*(.041+.035*bands.x)*sin(2.*t+4.*y)+.042*act.y*sin(t);
    float whisk = abs(p.x-drift*smoothstep(0.57,1.03,-y));
    float throat = whisk/(1.28+y);
    float flow = 0.72*throat+0.093*sin(8.0*y+5.0*x)+0.027*sin(17.0*y+3.0*x);
    float beard = oval(vec2(whisk,y),vec2(0.0,-0.645),vec2(0.231,0.346))
                +0.045*sin(34.0*flow)+0.015*sin(137.0*flow);
    float width=0.35+0.245*smoothstep(-0.59,0.19,y);
    float skull=oval(b,vec2(0.0,0.066),vec2(width,0.764));
    float muzzle=oval(b,vec2(0.0,-0.505),vec2(0.298,0.236));
    float face=softUnion(skull,muzzle,0.13);
    float strand=atan(x,max(y+0.81,0.16))+0.075*sin(5.0*y+7.5*x);
    float curl=0.5+0.5*cos(38.0*strand+4.0*sin(7.0*y));
    float threads=0.5+0.5*sin(86.0*strand+6.0*curl+sin(19.0*y));
    float orbit=length(eye*vec2(1.0,1.44));
    float path=x-0.092-0.57*sq(y+0.15);
    float blaze=inside(path,0.047);
    vec3 wool=mix(vec3(0.147,0.126,0.165),vec3(0.69,0.56,0.41),0.47*curl+0.41*threads);
    wool=mix(wool,pearl,blaze*0.45);
    float depth=0.28*dome(face,0.62)+0.069*blaze+0.008*curl
               +0.047*fall((orbit-0.24)/0.073)+0.045*dome(muzzle,0.23);
    vec3 glow=brass*(0.65*trace(path,0.010)+0.38*trace(orbit-0.239,0.011));
    Surface s=Surface(face,depth,wool,0.24,glow);

    // Set the muzzle forward, with a divided upper lip and nostril folds.
    float snout=max(y+0.383+0.87*x*x,-y-0.579+0.53*x);
    vec2 nostrilSize=vec2(.068+.012*act.x,.022+.016*act.x);
    float nostril=oval(tilt(b-vec2(.123,-.459),.39),vec2(0),nostrilSize);
    float lip=y+.617+.048*sin(13.7*x)-.052*act.y*sat(x/.21);
    float velvet=inside(snout,0.021);
    s.color=mix(s.color,vec3(0.129,0.086,0.093),velvet);
    s.z=mix(s.z,0.326-0.78*sq(x)-1.45*sq(y+0.438),inside(muzzle,0.043));
    s.z+=0.042*dome(snout,0.084)-0.036*inside(nostril,0.017);
    s.color*=1.0-inside(nostril,0.012);
    s.glow*=smoothstep(-0.38,-0.24,y);
    s.glow+=brass*0.58*trace(snout,0.011);
    float part=.046*act.x*inside(x-.194,.035);
    seam(s,abs(lip+.5*part)-.5*part,.016,vec3(.063,.006,.021),inside(x-.24,.03));
    s.color*=1.-inside(abs(lip+.5*part)-.5*part,.006);
    seam(s,x,0.008,vec3(0.0),band(y,-0.618,-0.55,0.016));

    // A sunburst inlay over the forehead.
    vec2 jewel=b-vec2(0.0,0.445);
    float radius=length(jewel);
    float spin=1.1*t*motion+act.x;
    float ray=.5+.5*cos(24.*atan(jewel.y,x+.00001)+4.*radius+3.5*sin(spin));
    float disc=radius-0.184-0.058*pow(ray,3.0);
    float inlay=inside(disc,0.009);
    s.z+=inlay*(0.049+0.033*ray);
    s.color=mix(s.color,mix(metal,brass,ray),inlay);
    s.glow+=brass*(trace(disc,0.009)+0.58*trace(radius-0.111,0.011));
    s.glow+=frost*((1.6+act.z)*fall(radius/(.048+.022*act.x))+.54*trace(radius-.069,.013));

    if (face>0.0) {
        float fibres=0.5+0.5*cos(143.0*flow+3.0*sin(35.0*flow));
        s=Surface(beard,0.064*dome(beard,0.22),mix(metal,brass,fibres),0.31,
                  brass*(0.45*fibres+0.15)*smoothstep(0.55,1.05,-y));
        vec2 v=b-vec2(0.717,0.294);
        float a=atan(v.y,v.x);
        float u=3.14159-a;
        if (u>5.4) u-=6.28318;
        float radiusH=0.442+0.085*sin(u-0.72)-0.18*smoothstep(2.8,5.2,u);
        float w=0.177-0.169*smoothstep(1.05,5.16,u);
        float ribs=0.5+0.5*cos(44.0*u+6.0*length(v));
        float arc=abs(length(v)-radiusH)-w*(0.94+0.06*ribs);
        float horn=max(arc,max(-u-0.11,u-5.19));
        if (horn<s.dist) {
            float stripe=abs(length(v)-radiusH)/w;
            float gilded=0.13+0.52*ribs+0.25*trace(stripe-0.68,0.14);
            s=Surface(horn,sqrt(max(0.0,w*w-sq(length(v)-radiusH)))+0.029*w*ribs,
                      mix(metal*0.32,brass,gilded),0.82,
                      brass*(.48*trace(horn+.011,.012)+.21*pow(ribs,6.0)));
            s.glow+=mix(frost,brass,.46)*fall((u-4.62*act.x-.17)/.27)*(.21+.65*act.x);
        }
        float flick=.46*act.z+.106*motion*sin(t*2.6+sign(p.x));
        vec2 earP=tilt(b-vec2(.435,.17),-.204+flick)-vec2(.331,0.);
        float ear=oval(earP,vec2(0,0.028*cos(9.0*earP.x)),vec2(0.348,0.119));
        if (ear<0.0 || ear<s.dist) {
            s=Surface(ear,0.061*fall((ear+0.039)/0.033),mix(metal,brass,exp(17.0*min(ear,0.0))),
                      .49,brass*.46*trace(ear+.012,.011));
            s.glow+=brass*.34*trace(earP.y-.028*cos(9.*earP.x),.016);
        }
    }
    return s;
}


// Nearest point, side of the centreline and longitudinal coordinate.
// Each cubic continues the preceding one, including the small spiral tips.
vec2 cubicPoint(vec2 a,vec2 b,vec2 c,vec2 d,float u) {
    float v=1.0-u;
    return v*v*v*a+3.0*v*u*(v*b+u*c)+u*u*u*d;
}

void armArc(inout vec3 hit,vec2 p,vec2 a,vec2 b,vec2 c,vec2 d,float start,float span) {
    vec2 prev=a;
    for (int j=1; j<=18; ++j) {
        float u=float(j)/18.;
        vec2 next=cubicPoint(a,b,c,d,u);
        vec2 line=next-prev;
        float f=sat(dot(p-prev,line)/max(0.0000001,dot(line,line)));
        vec2 delta=p-prev-f*line;
        float rr=dot(delta,delta);
        if (rr<hit.x)
            hit=vec3(rr,sign(line.x*delta.y-line.y*delta.x),start+(u+(f-1.0)/18.)*span);
        prev=next;
    }
}

vec3 armPath(vec2 p,int arm) {
    vec3 h=vec3(8.0,0.0,0.0);
    if (arm==0) {
        armArc(h,p,vec2(.34,.30),vec2(.62,.19),vec2(1.05,.49),vec2(.768,.59),0.,.43);
        armArc(h,p,vec2(.768,.59),vec2(.505,.675),vec2(.56,.88),vec2(.73,.90),.43,.30);
        armArc(h,p,vec2(.73,.90),vec2(.902,.92),vec2(.886,.72),vec2(.752,.75),.73,.19);
        armArc(h,p,vec2(.752,.75),vec2(.672,.768),vec2(.71,.849),vec2(.764,.82),.92,.08);
    } else if (arm==1) {
        armArc(h,p,vec2(.26,.266),vec2(.54,-.065),vec2(.85,.062),vec2(1.04,.285),0.,.51);
        armArc(h,p,vec2(1.04,.285),vec2(1.245,.526),vec2(1.426,.22),vec2(1.283,.116),.51,.28);
        armArc(h,p,vec2(1.283,.116),vec2(1.165,.03),vec2(1.087,.22),vec2(1.19,.254),.79,.15);
        armArc(h,p,vec2(1.19,.254),vec2(1.25,.274),vec2(1.26,.202),vec2(1.215,.197),.94,.06);
    } else if (arm==2) {
        armArc(h,p,vec2(.143,.238),vec2(.33,-.24),vec2(.947,.06),vec2(.957,-.417),0.,.42);
        armArc(h,p,vec2(.957,-.417),vec2(.965,-.783),vec2(.406,-.802),vec2(.443,-.464),.42,.31);
        armArc(h,p,vec2(.443,-.464),vec2(.472,-.199),vec2(.811,-.302),vec2(.753,-.491),.73,.19);
        armArc(h,p,vec2(.753,-.491),vec2(.72,-.609),vec2(.55,-.534),vec2(.644,-.442),.92,.08);
    } else {
        armArc(h,p,vec2(.09,.242),vec2(.026,-.09),vec2(.414,-.105),vec2(.251,-.426),0.,.43);
        armArc(h,p,vec2(.251,-.426),vec2(.115,-.694),vec2(.508,-.786),vec2(.349,-.96),.43,.32);
        armArc(h,p,vec2(.349,-.96),vec2(.219,-1.102),vec2(.014,-.943),vec2(.096,-.814),.75,.17);
        armArc(h,p,vec2(.096,-.814),vec2(.157,-.718),vec2(.277,-.811),vec2(.189,-.873),.92,.08);
    }
    return h;
}

vec2 armDrift(vec2 p,float phase,float flex) {
    float reach=smoothstep(.18,.91,length(p-vec2(.21,.31)));
    return reach*flex*vec2(.106*sin(phase+4.7*p.y),.078*cos(phase+3.7*p.x));
}

Surface octopus(vec2 b,vec2 eye,vec3 bands,float t,float side) {
    const vec3 blue=vec3(.014,.47,.94);
    const vec3 pink=vec3(1.0,.037,.29);
    const vec3 honey=vec3(1.,.69,.055);
    const vec3 aqua=vec3(.02,.94,.89);
    const vec3 ink=vec3(.048,.008,.121);
    vec3 act=expression(bands,t);
    float flex=min(1.02,.88*motion+.59*act.y+.13*act.x);
    float breathe=.024*motion*sin(t*2.)+.061*act.x;
    vec2 uv=(b-vec2(0,.647))/vec2(.467+breathe,.392+.35*breathe);
    float mantle=(length(uv)-1.)*.41;
    float orbit=length(eye);
    float head=softUnion(mantle,orbit-.224,.126);
    head=softUnion(head,oval(b,vec2(0,.292),vec2(.355,.26)),.1);
    // Liquid pigment wraps around a spiral on the mantle, then fans out
    // into ridges between the eyes. The roots of the arms stay fixed.
    vec2 q=vec2(uv.x*side,uv.y-.28);
    float r=length(q);
    float az=atan(q.y,q.x+.00001);
    float current=az+6.6*r+.37*sin(4.*r-t)+.47*t;
    float swirl=sin(current);
    float curl=smoothstep(.37,.77,b.y);
    float stream=24.*b.x+5.2*sin(4.*b.y+2.3*b.x)+.47*sin(2.*t);
    float stroke=mix(sin(stream),swirl,curl);
    float thread=mix(cos(stream*4.),cos(4.*current),curl);
    float tint=.5+.5*sin(4.7*side*b.x-1.1*b.y+1.21*stroke+.66*sin(t));
    vec3 hue=mix(aqua,pink,smoothstep(.24,.79,tint));
    hue=mix(hue,blue,.33-.29*stroke);
    hue=mix(hue,honey,smoothstep(.49,.97,stroke)*smoothstep(.48,.98,b.y));
    float spiral=trace(swirl-.4,.11)*curl;
    float pores=length(fract(vec2(8.*r,6.*az/6.2831853))-.5);
    vec3 color=hue*(.53+.26*stroke+.127*thread);
    float ridge=trace(head+.011,.015);
    float irisRing=trace(orbit-.188,.012);
    vec3 shine=hue*(.27+.09*thread)+honey*(.49*ridge+spiral*.77);
    shine+=pearl*trace(pores,.232)*curl*(.43+.59*bands.z);
    color=mix(color,ink,inside(orbit-.207,.019));
    shine=mix(shine,honey*irisRing+.58*aqua*trace(orbit-.208,.01),inside(orbit-.219,.018));
    float height=.21*dome(head,.35)+.016*stroke+.003*thread+.042*fall((orbit-.19)/.035);
    Surface s=Surface(head,height,color,.38,shine);

    if (b.x>1.54 || b.y>1.07) return s;
    for (int i=0; i<4; ++i) {
        if ((i==0 && (b.y<.025 || b.x>1.18)) || (i==1 && (b.y<-.12 || b.y>.64)) ||
            (i==2 && (b.y>.45 || b.y<-.94 || b.x>1.23)) || (i==3 && (b.x>.64 || b.y>.41))) continue;
        float k=float(i);
        float strength=flex*(i==3?.55:1.0);
        float phase=1.53*t+1.86*k+.36*side;
        vec2 p=b-armDrift(b,phase,strength);
        vec3 path=armPath(p,i);
        float u=path.z;
        float width=(i==2?.148:.111)*(1.0-.94*u)+.004;
        width*=1.+.058*sin(17.*u-3.*t)+.13*bands.x;
        float d=sqrt(path.x)-width;
        if (d>.012) continue;
        float across=path.y*sqrt(path.x)/width;
        float roll=.5+.5*cos(8.4*u-phase+2.2*across);
        vec3 dye=mix(blue,aqua,roll);
        float underside=smoothstep(-.30,.40,across+.42*sin(7.5*u-2.*t+k));
        if (i==2 || i==3) underside=1.-underside;
        dye=mix(dye,pink,underside);
        float stripe=sin(16.*across-14.*u+2.*sin(phase+7.*u));
        float silk=trace(across-.55*sin(10.*u-t),.098);
        vec3 pigment=dye*(.42+.23*sq(roll)+.13*stripe);
        vec3 glint=dye*(.34+.16*stripe)+honey*.83*silk;
        glint+=mix(aqua,pearl,.47)*trace(d+.006,.008)*.44;
        // A winding double row of recessed suckers with raised pearl rims.
        float pitch=(i==2?19.:14.)*u+11.*u*u;
        float bank=across-.17*sin(8.*u-phase);
        float row=step(0.,bank);
        vec2 cup=vec2(fract(pitch+.5*row)-.5,(abs(bank)-.364)*1.12);
        float circle=length(cup);
        float show=band(u,.142,.74,.072)*(.14+.86*underside)*(i==0?.72:1.);
        float ring=trace(circle-.257,.091)*show;
        pigment=mix(pigment,ink,show*inside(circle-.235,.055));
        glint*=1.-show*inside(circle-.21,.04);
        glint+=mix(pearl,honey,.19+.12*sin(pitch))*ring*(1.04+.6*bands.z);
        float z=.023+.57*sqrt(max(0.,width*width-path.x))+.011*ring;
        float cover=inside(d,.006)*smoothstep(.015,.144,u)*smoothstep(.136,.207,orbit);
        s.z=mix(s.z,z,cover);
        s.color=mix(s.color,pigment,cover);
        s.glow=mix(s.glow,glint,cover);
        s.dist=min(s.dist,d);
    }
    // Pendant beads stretch from the arms and catch light at the bottom.
    if (b.y<-.30 && b.x>.32 && b.x<1.19) {
        float phase=1.53*t+3.72+.36*side;
        for (int i=0;i<4;++i) {
            float k=float(i);
            // Keep each bead attached to the same point on the lower curl.
            vec2 anchor=cubicPoint(vec2(.957,-.417),vec2(.965,-.783),
                                   vec2(.406,-.802),vec2(.443,-.464),.07+.196*k);
            vec2 root=anchor+armDrift(anchor,phase,flex);
            root=anchor+armDrift(root,phase,flex);
            float h=root.y-b.y;
            float len=.196+.072*cos(8.4*k+1.6*t)+.096*act.x;
            // Shorten the thread gently as its bead approaches the matte.
            len=softUnion(len,root.y+1.076,.066);
            float width=.006+.012*fall((h-len)/.029);
            float dist=length(vec2(b.x-root.x,h-clamp(h,0.,len)))-width;
            if (dist<s.dist) {
                vec3 paint=mix(pink,aqua,.5+.5*cos(k*4.1));
                s=Surface(dist,.012,paint*.32,.08,paint*.57+pearl*.59*fall((h-len)/.017));
            }
        }
    }
    float dropY=.003-.032*act.x;
    float jewel=min(b.x+.43*abs(b.y-dropY)-.029,
                    max(b.x-.005,abs(b.y-.087)-.088));
    if (jewel<s.dist) s=Surface(jewel,.017,honey*.35,.2,honey*.78+pearl*.6*fall((b.y-dropY)/.022));
    return s;
}

// Coordinates in half-heights. The roots stay on the skull while the tips
// trail the travelling gust, with shorter waves riding on the long locks.
vec4 renderCat(vec2 p, vec3 bands, vec2 accent, float blink, float drop,
               float progress, float px) {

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
    vec3 act=expression(bands,t);
    float perk=act.z+.33*act.y+.24*motion*sin(2.1*t+side*1.05);
    float earX=m.x-.49-(.32-.166*perk)*h-.023*sin(h*5.1+side)*act.x;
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
    float hairs = 0.5+0.5*cos(154.0*flow+2.0*strand+14.0*r);
    float tips = smoothstep(0.6,1.0,r);
    vec3 fur = vec3(0.022,0.009,0.064) + dye * (0.49 + 0.36*lock + 0.24*strand)
             + mix(dye,vec3(1.0),0.46) * shine * (0.84 + bands.z)
             + ice * tips * (0.12+0.45*bands.z) * silk;
    fur *= 0.64+0.36*hairs;
    fur += (0.12+0.23*bands.z)*pow(hairs,5.0)*mix(dye,vec3(1.0),0.56);
    // Silky locks over an arched forehead, cheekbones and outer ruff.
    vec2 socket = m-vec2(0.35,-0.045);
    float orbit=length(vec2(socket.x,socket.y*1.24-0.25*socket.x));
    float tuftLight=0.5+0.5*sin(91.0*flow+sin(5.0*r)+lock);
    float faceLight=0.19*dome(r-0.94,0.81)+0.034*lock
                 +0.075*fall((orbit-0.33)/0.077)+0.061*fall(m.x/0.19);
    Surface silks=Surface(r-edge,faceLight,fur,0.39,vec3(0.0));
    vec3 caustic = illuminate(silks,p,bands,px);
    fur = 0.68*fur + 0.39*caustic;
    fur += mix(brass,ice,tuftLight)*0.52*trace(r-edge+0.023,0.016);
    fur += 0.16*ice*pow(tuftLight,4.0)*trace(orbit-0.33,0.114);
    earRGB += brass*0.77*trace(ear-0.014,0.013)+0.21*rose*trace(ear-0.066,0.019);
    if (max(head,pinna)>0.0) {
        vec4 bloom=kickPattern(polar,r+0.009*curl+0.004*lock,bands,px);
        fur=glaze(fur,bloom,0.43*silk+0.33*hairs+0.24*shine);
        earRGB=glaze(earRGB,bloom*0.72,0.5+0.5*tuft);
    }
    // A filigree crest with a sapphire centre, framed by the brow.
    vec2 forehead=vec2(m.x,m.y-0.267);
    float jewel=abs(forehead.y)*0.51+forehead.x;
    float diadem=forehead.y-0.56*forehead.x+0.161+0.057*sin(13.0*forehead.x);
    float brow=inside(m.x-0.479,0.082);
    fur*=1.0-0.64*inside(jewel-0.109,0.016);
    fur+=brass*(0.84*trace(jewel-0.096,0.012)+0.66*trace(diadem,0.010)*brow
           +0.30*trace(diadem-0.031,0.008)*brow);
    fur+=mix(ice,rose,0.22)*(1.5*fall(jewel/0.041)+0.73*trace(jewel-0.063,0.008));
    fur+=pearl*fall(jewel/0.020);
    // Short engraved sunbursts follow the angle and the beat of the crest.
    vec2 crestUV=vec2(forehead.x,forehead.y*.56);
    float flare=trace(sin(9.*atan(crestUV.x+.0001,crestUV.y)+1.8*act.y),.22);
    fur+=gold*flare*band(length(crestUV),.096,.169,.014)*(.25+.75*act.z);
    float alpha = max(head,pinna);
    vec3 rgb = mix(earRGB*pinna, fur, head);

    // Chin, paired whisker pads and the bridge of the nose.
    vec2 b = vec2(abs(p.x),p.y);
    float pad = length((b-vec2(.17,-.45+.029*act.y))/vec2(.242,.172+.019*act.x));
    float chin = length((b-vec2(0.0,-0.57))/vec2(0.235,0.16));
    float bridge = smoothstep(0.0,0.10,0.19 - abs(b.x) + 0.08*b.y)
                 * smoothstep(-0.41,-0.29,b.y) * (1.0-smoothstep(-0.12,0.32,b.y));
    rgb = mix(rgb, ice*(0.27+0.13*sin(72.0*b.x+2.0*sin(13.0*b.y))+0.09*cos(163.0*b.x+9.0*b.y)),bridge);
    rgb = mix(rgb,vec3(0.14,0.07,0.24)+0.28*ice*silk,1.0-smoothstep(0.76,1.12,chin));
    float lip = b.y+.535+.064*sin(10.3*b.x)-.056*act.y*smoothstep(.12,.33,b.x);
    float gap=.068*act.x*(1.-smoothstep(.064,.247,b.x));
    float parted=inside(abs(lip+.5*gap)-.5*gap,.007)*inside(b.x-.235,.021);
    rgb=mix(rgb,vec3(.055,.002,.035)+rose*.74*fall((lip+gap)/.026)*fall(b.x/.123),parted);
    float muzzle = (1.0-smoothstep(0.80,1.23,pad))*smoothstep(-0.022,0.025,lip);
    vec3 cream = mix(vec3(0.48,0.82,1.0),vec3(1.0,0.74,0.46),smoothstep(-0.2,0.2,p.x));
    rgb = mix(rgb,cream*(0.68-0.41*pad+0.09*strand+0.09*silk+0.12*hairs),muzzle);
    rgb *= 1.0 - 0.91*(1.0-smoothstep(0.006,0.018,abs(lip)))*(1.0-smoothstep(0.22,0.34,b.x));
    rgb *= 1.0 - 0.9*(1.0-smoothstep(0.002,0.012,b.x))*smoothstep(-0.55,-0.53,b.y)*(1.0-smoothstep(-0.44,-0.4,b.y));
    float nose = max(b.y+0.328+1.35*b.x*b.x, -b.y-0.484+0.91*b.x);
    vec3 leather = mix(vec3(0.08,0.008,0.078),rose,smoothstep(-0.48,-0.32,b.y));
    leather *= 1.0-0.98*exp(-length((b-vec2(0.078,-0.388))*vec2(46.0,80.0)));
    leather += vec3(0.56,0.38,0.65)*exp(-100.0*abs(b.y+0.347+1.4*b.x*b.x));
    float follicles=length(fract(vec2(14.0*b.x,24.0*(b.y+0.28*b.x*b.x)))-0.5);
    rgb *= 1.0-0.69*trace(follicles,0.19)*muzzle*band(b.x,0.134,0.31,0.021);
    leather += vec3(0.22,0.12,0.28)*bump(b,0.032,-0.36,0.045,0.023);
    rgb = mix(rgb,leather,1.0-smoothstep(-0.008,0.006,nose));

    // Keep the sockets locked to the face even during strong gusts.
    float center = 0.35 + 0.17*(eyeSeparation-0.494);
    vec2 e = b-vec2(center,-0.055);
    float contour = length(vec2(e.x,(e.y-0.25*e.x)*1.54));
    rgb *= 0.13+0.87*smoothstep(0.219,0.329,contour);
    rgb += mix(ice,gold,0.5+0.5*side)*0.54*trace(contour-0.263,0.009);
    float openness=.82+.166*act.z-.19*act.y+.053*act.x;
    rgb=setEye(rgb,e,vec2(.236,.188),side,.25,openness,bands,accent,blink,drop,progress,px);
    // Long, tapered whiskers bend at the free end only.
    rgb *= alpha;
    for (int i=0; i<5; ++i) {
        float k = float(i);
        float u = (b.x - 0.15 - 0.025*sin(4.0*k))/(0.91+0.13*sin(2.0*k));
        float y = -0.415 - 0.029*k + (0.32-0.118*k)*u - 0.24*u*u
                +u*u*(gust*(.032*wave+.054*windDirection*side)+.107*perk-.069*act.x);
        float line = 1.0-smoothstep(0.0,px*1.6+0.003*(1.0-u),abs(b.y-y));
        line *= smoothstep(0.0,0.16,u)*(1.0-smoothstep(0.74,1.0,u));
        rgb = mix(rgb,mix(ice,pearl,0.81),line);
        alpha += (1.0-alpha)*line;
    }
    return vec4(clamp(rgb,0.0,1.0),alpha);
}


vec4 renderFace(vec2 p,vec3 bands,vec2 accent,float blink,float drop,
                float progress,float px) {
    if (faceType==2) return ascent(p*1.42,bands,accent,blink,drop,progress,px*1.42,TIME*1.04719755);
    if (abs(p.x)>1.95 || abs(p.y)>1.17) return vec4(0.0);
    vec2 b = vec2(abs(p.x),p.y);
    float side = p.x<0.0 ? -1.0 : 1.0;
    vec2 center = vec2(0.332,0.019);
    vec2 axes = vec2(0.208,0.165);
    float slope=0.265;
    float openness=0.493;
    if (faceType==0) { center=vec2(0.434,0.265); axes=vec2(0.229,0.228); slope=0.18; openness=0.98; }
    if (faceType==4) { center=vec2(0.33,0.042); axes=vec2(0.194,0.156); slope=-0.064; openness=.73+.12*expression(bands,TIME*1.04719755).z-.10*bands.y; }
    if (faceType==5) { center=vec2(.265,.332); axes=vec2(.146,.154); slope=.04; openness=1.02; }
    center.x+=0.148*(eyeSeparation-0.494);
    vec2 local = b-center;
    float t=TIME*1.04719755;
    vec4 face;
    if (faceType==3) {
        face=axolotl(p,b,side,bands,accent,drop,progress,t,px);
    } else if (faceType==1) {
        face=renderCat(p,bands,accent,blink,drop,progress,px);
    } else {
        Surface surface;
        if (faceType==0) surface=abyss(p,b,local,bands,t);
        else if (faceType==4) surface=oracle(p,b,local,bands,t);
        else surface=octopus(b,local,bands,t,side);
        vec3 rgb=illuminate(surface,p,bands,px);
        float alpha=inside(surface.dist,px);
        if (alpha>0.0) {
            float detail=0.42+0.48*sat(dot(surface.glow,vec3(0.54)))+0.10*sin(35.0*surface.z);
            vec4 bloom=kickPattern(b,length(b)-0.062*surface.z*alpha,bands,px);
            float strength=faceType==5?.48+.52*smoothstep(.20,.62,b.y):1.;
            rgb=glaze(rgb,bloom*strength*smoothstep(.04,.28,length(rgb)),detail);
        }
        rgb=setEye(rgb,local,axes,side,slope,openness,bands,accent,blink,drop,progress,px);
        face=vec4(clamp(rgb,0.0,1.0)*alpha,alpha);
    }
    if (ornaments<=0.0) return face;
    // Composite the three rows front to back before applying the common
    // opacity, so the rear vanes never show through the front ones.
    vec4 wings=vec4(0.0);
    for (int i=0; i<3; ++i) {
        Surface fan=plumage(b,bands,t,float(i),px);
        vec3 fr=illuminate(fan,p,bands,px);
        float coverage=inside(fan.dist,1.32*px);
        wings+=vec4(clamp(fr,0.0,1.0),1.0)*coverage*(1.0-wings.a);
    }
    float spacing = faceType==1 ? 0.78 : 0.62;
    float fade = smoothstep(spacing-0.09,spacing+0.40,length(b*vec2(1.0,0.72)));
    if (faceType==5) fade*=smoothstep(.84,1.54,b.x);
    if (faceType==3) fade*=.55*smoothstep(.91,1.74,b.x);
    float opacity=(faceType==5 || faceType==3)?0.018:0.16;
    return face+wings*ornaments*(1.0-face.a)*mix(opacity,1.0,fade);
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

    if (PASSINDEX == 5) {
        vec4 detector = IMG_NORM_PIXEL(kickState, vec2(0.25,0.5));
        vec4 remaining = IMG_NORM_PIXEL(kickState, vec2(0.75,0.5));
        gl_FragColor = updateKicks(detector, remaining, clamp(TIMEDELTA, 0.001, 0.10));
        return;
    }

    vec2 canvas = isf_FragNormCoord - 0.5 - 0.5 * vec2(positionX, positionY);
    float aspect = RENDERSIZE.x / max(RENDERSIZE.y, 1.0);
    canvas.x *= aspect;
    if (!eyesOnly) {
        float size = 0.44 * eyeScale * min(1.0, aspect / 1.4);
        gl_FragColor = renderFace(canvas / size, visualState.gba, accent.yz, blinkClosure(blink.y),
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
