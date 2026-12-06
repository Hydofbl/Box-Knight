"""Box Knight ana tema: D Dorian, 100 BPM, 4/4, 40 ölçü (96 s) dikişsiz loop.
Form: A(8) A'(8) B(8) Nefes(4) A''(8) Dönüş(4). Çıktı: SuperCollider NRT score (.scd)."""
import random, sys
random.seed(42)

BPM = 100
BEAT = 60 / BPM
BAR = 4 * BEAT
BARS = 40
OFFSET = 2432 / 48000  # 64 örneklik blok sınırı; d_recv ile aynı zamana düşmesin
TAIL = 6.0             # yankı kuyruğu, başa sarılacak
OUT = sys.argv[1]      # bu klasör (Tools/Music)

events = []

def midicps(m):
    return 440.0 * 2 ** ((m - 69) / 12)

def add(t, inst, **p):
    events.append((OFFSET + t, inst, p))

def hum(t, beat_in_bar, amount=0.006):
    return t if beat_in_bar == 0 else max(0.0, t + random.gauss(0, amount))

def vel(beat_in_bar):
    base = 1.0 if beat_in_bar == 0 else 0.9 if beat_in_bar == 2 else 0.8
    return base * random.uniform(0.92, 1.08)

# --- Akorlar
V = {'Dm': [50, 53, 57], 'C': [48, 52, 55], 'G': [47, 50, 55], 'Am': [45, 48, 52], 'F': [48, 53, 57]}
R = {'Dm': 38, 'C': 36, 'G': 43, 'Am': 45, 'F': 41}

# --- Melodi cümleleri (vuruş, süre, midi), 4 ölçü = 16 vuruş
P1 = [(0,1,62),(1,.5,65),(1.5,.5,69),(2,1.5,67),(3.5,.5,65),
      (4,.5,64),(4.5,.5,65),(5,1,67),(6,2,69),
      (8,1,69),(9,.5,72),(9.5,.5,71),(10,1.5,69),(11.5,.5,67),
      (12,.5,65),(12.5,.5,64),(13,3,62)]
P2_half = [(0,1,69),(1,.5,72),(1.5,.5,76),(2,1.5,74),(3.5,.5,72),
           (4,.5,71),(4.5,.5,72),(5,1,74),(6,2,76),
           (8,1,74),(9,.5,72),(9.5,.5,71),(10,1,69),(11,1,67),
           (12,1,65),(13,1,64),(14,2,69)]
P2_home = P2_half[:-3] + [(12,1,67),(13,1,64),(14,2,62)]
# A' için süslemeli P1: ikinci ölçüde ritim değişir
P1_var = [(0,1,62),(1,.5,65),(1.5,.5,69),(2,1,67),(3,.5,69),(3.5,.5,65),
          (4,.5,64),(4.5,.25,65),(4.75,.25,64),(5,1,62),(6,2,69),
          (8,1,69),(9,.5,72),(9.5,.5,71),(10,1.5,69),(11.5,.5,67),
          (12,.5,65),(12.5,.5,64),(13,3,62)]
B_MEL = [(0,2,69),(2,2,72),(4,3,71),(7,1,67),(8,4,69),(12,1,67),(13,1,69),(14,2,71),
         (16,2,72),(18,2,69),(20,2,67),(22,2,64),(24,1,65),(25,1,67),(26,2,71),(28,4,69)]
TURN_FL = [(0,4,69),(4,4,67),(8,2,67),(10,2,71),(12,4,69)]

def lead(bar0, phrase, shift=0, amp=0.25, inst='pluck', pan=-0.15):
    for b, d, m in phrase:
        t = bar0 * BAR + b * BEAT
        bib = b % 4
        if inst == 'pluck':
            add(hum(t, bib), 'pluck', freq=midicps(m + shift), amp=amp * vel(bib), pan=pan,
                dec=min(2.2, 0.8 + d * BEAT * 1.2), bright=5000, send=0.22)
        else:
            add(hum(t, bib, 0.01), 'flute', freq=midicps(m + shift), amp=amp * random.uniform(0.92, 1.05),
                dur=d * BEAT * 0.95, pan=pan, send=0.35)

def accomp(bar, chord, style):
    t0 = bar * BAR
    v = V[chord]; r = R[chord]
    if style == 'strum':
        for beat in (0, 2):
            for i, m in enumerate(v):
                add(t0 + beat * BEAT + i * 0.018, 'pluck', freq=midicps(m), amp=0.07 * vel(beat),
                    pan=0.3, dec=1.6, bright=3000, send=0.25)
    elif style == 'arp':
        notes = v + [v[0] + 12]
        for i, idx in enumerate([0, 2, 1, 3, 2, 1, 3, 2]):
            beat = i * 0.5
            add(hum(t0 + beat * BEAT, beat), 'pluck', freq=midicps(notes[idx]),
                amp=(0.075 if i % 2 == 0 else 0.055) * random.uniform(0.9, 1.1),
                pan=0.3, dec=1.1, bright=3200, send=0.25)
    elif style == 'sparse':
        for i, m in enumerate(v + [v[0] + 12]):
            add(hum(t0 + i * BEAT, i), 'pluck', freq=midicps(m), amp=0.05 * random.uniform(0.9, 1.1),
                pan=0.35, dec=1.8, bright=1800, send=0.35)

def bass(bar, chord, style):
    t0 = bar * BAR; r = R[chord]
    pats = {'A': [(0, 1.5, 0), (1.5, .5, 0), (2, 2, 7)],
            'full': [(0, 1.5, 0), (1.5, .5, 0), (2, 1, 7), (3, 1, 12)],
            'drone': [(0, 4, 0)],
            'turn': [(0, 2, 0), (2, 2, 7)]}
    for b, d, iv in pats[style]:
        add(hum(t0 + b * BEAT, b), 'bass', freq=midicps(r + iv), amp=0.16 * vel(b), dur=d * BEAT)

def pad(bar, chord, amp=0.03):
    for m in V[chord]:
        add(bar * BAR, 'pad', freq=midicps(m + 12), amp=amp, dur=BAR, pan=random.uniform(-0.5, 0.5))

def drums(bar, style):
    t0 = bar * BAR
    hits = {'A': [(0, 0.35), (2, 0.25)],
            'B': [(0, 0.3)],
            'full': [(0, 0.38), (1.5, 0.12), (2, 0.26), (3.5, 0.14)],
            'fill': [(0, 0.35), (2, 0.25), (3, 0.18), (3.5, 0.24)]}
    for b, a in hits.get(style, []):
        add(hum(t0 + b * BEAT, b), 'drum', amp=a * random.uniform(0.9, 1.1))

def shaker(bar, style):
    t0 = bar * BAR
    if style == 'eighths':
        for i in range(8):
            a = 0.05 if i % 2 else 0.035
            add(hum(t0 + i * 0.5 * BEAT, i * 0.5, 0.008), 'shaker', amp=a * random.uniform(0.8, 1.2),
                pan=0.4, len=0.05 if i % 2 else 0.035)
    elif style == 'offbeat':
        for i in range(4):
            add(hum(t0 + (i + 0.5) * BEAT, 1, 0.008), 'shaker', amp=0.04 * random.uniform(0.8, 1.2),
                pan=0.4, len=0.06)

# --- Form
A_CH = ['Dm', 'C', 'Dm', 'G', 'Dm', 'C', 'G', 'Am']
A2_CH = ['Dm', 'C', 'Dm', 'G', 'Dm', 'C', 'G', 'Dm']
B_CH = ['F', 'C', 'Dm', 'G', 'F', 'C', 'G', 'G']
BR_CH = ['Dm', 'C', 'Dm', 'Dm']
TURN_CH = ['Dm', 'C', 'G', 'Am']

# A (0-7): seyrek, motif tanıtılır
lead(0, P1); lead(4, P2_half)
for i, c in enumerate(A_CH):
    accomp(i, c, 'strum'); bass(i, c, 'A')
    if i >= 4: shaker(i, 'offbeat')

# A' (8-15): arpej, davul, flüt karşı ezgi
lead(8, P1_var); lead(12, P2_home)
for i, c in enumerate(A2_CH):
    bar = 8 + i
    accomp(bar, c, 'arp'); bass(bar, c, 'full'); drums(bar, 'A'); shaker(bar, 'eighths')
    third = V[c][1] + 12
    add(bar * BAR, 'flute', freq=midicps(third), amp=0.06, dur=BAR * 0.95, pan=0.25, send=0.4)

# B (16-23): flüt melodisi, açık doku
lead(16, B_MEL, inst='flute', amp=0.13, pan=0.15)
for i, c in enumerate(B_CH):
    bar = 16 + i
    accomp(bar, c, 'arp'); bass(bar, c, 'A'); pad(bar, c, 0.02); drums(bar, 'B'); shaker(bar, 'offbeat')

# Nefes (24-27): davul yok, uzun notalar
for i, c in enumerate(BR_CH):
    bar = 24 + i
    accomp(bar, c, 'sparse'); bass(bar, c, 'drone'); pad(bar, c, 0.025)
add(26 * BAR, 'flute', freq=midicps(74), amp=0.08, dur=BAR * 1.9, pan=0.2, send=0.5)

# A'' (28-35): motif oktav yukarı, flüt eşlik, tam groove
lead(28, P1, shift=12, amp=0.24); lead(28, P1, inst='flute', amp=0.13, pan=0.2)
lead(32, P2_home, amp=0.28); lead(32, P2_home, inst='flute', amp=0.08, pan=0.2)
for i, c in enumerate(A2_CH):
    bar = 28 + i
    accomp(bar, c, 'arp'); bass(bar, c, 'full'); drums(bar, 'full'); shaker(bar, 'eighths')
    pad(bar, c, 0.03)

# Dönüş (36-39): başa bağlanır
lead(36, TURN_FL, inst='flute', amp=0.09, pan=0.2)
for i, c in enumerate(TURN_CH):
    bar = 36 + i
    accomp(bar, c, 'arp'); bass(bar, c, 'turn')
    drums(bar, 'fill' if i == 3 else 'A'); shaker(bar, 'eighths' if i >= 2 else 'offbeat')

TOTAL = OFFSET + BARS * BAR + TAIL

def fmt(v):
    return repr(round(v, 6)) if isinstance(v, float) else str(v)

lines = []
for t, inst, p in sorted(events, key=lambda e: e[0]):
    args = ', '.join(f'\\{k}, {fmt(float(v))}' for k, v in p.items())
    lines.append(f"[{t:.6f}, ['/s_new', \\{inst}, -1, 0, 0, {args}]]")

defs = open(OUT + '/synthdefs.scd', encoding='utf-8').read()
out_wav = (OUT + '/render.wav').replace('\\', '/')
done = (OUT + '/done.txt').replace('\\', '/')
scd = f"""(
var defs, events, score, opts;
{defs}
events = defs.collect {{ |d| [0.0, ['/d_recv', d.asBytes]] }};
events = events ++ [[0.0, ['/s_new', \\verb, 1000, 1, 0]]];
events = events ++ [
{(','+chr(10)).join(lines)}
];
events = events ++ [[{TOTAL:.6f}, ['/c_set', 0, 0]]];
score = Score(events);
score.sort;
opts = ServerOptions.new.numOutputBusChannels_(2).sampleRate_(48000).memSize_(65536).maxNodes_(4096);
score.recordNRT(nil, "{out_wav}", headerFormat: "WAV", sampleFormat: "int24", options: opts, duration: {TOTAL:.6f},
    action: {{ File.use("{done}", "w", {{ |f| f.write("ok") }}) }});
"render started".postln;
)
"""
open(OUT + '/render.scd', 'w', encoding='utf-8').write(scd)
print('events', len(events), 'loop seconds', BARS * BAR, 'total', round(TOTAL, 3))
