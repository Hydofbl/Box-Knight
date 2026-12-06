"""Kayıt + sentez (karma) efektler. Kayıt katmanı vuruşu ve malzemeyi verir; sentez katmanı aynı kayıtla
uyarılan, Re minöre akortlu rezonatörlerdir: iki katman aynı anda başlar, aynı nefesle söner.

Kullanım: python gen_sfx_hybrid.py <AudioSources klasörü> <çıkış klasörü>
  çıkış/       karma sesler (Unity'ye giden)
  çıkış/plain/ aynı kaydın yalnız kesilip temizlenmiş hali (karşılaştırma için)

Kaynaklar: Kenney Impact Sounds, RPG Audio, Interface Sounds, UI Audio (CC0);
taş ezilme dokusu Sonniss GDC 2026, Alexander Kopeikin - 100 kHz Designed Ice (Sonniss EULA: değiştirip oyuna gömmek serbest).
Ham kayıtlar depoya girmez; yalnız işlenmiş sonuç girer.
"""
import os, subprocess, sys, wave
import numpy as np

sr = 44100
SRC, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT + '/plain', exist_ok=True)

D3, F3, A3, D4, F4, A4, D5, F5, A5, D6 = 146.83, 174.61, 220.0, 293.66, 349.23, 440.0, 587.33, 698.46, 880.0, 1174.66


def load(rel):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(SRC, rel), '-ac', '1', '-ar', str(sr), '-f', 's16le', '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, '<i2') / 32768.0


def onset(x, rel=0.1):
    """İlk vuruşun başı: zarf tepesinin %10'unu geçtiği yerden 1 ms önce."""
    env = np.convolve(np.abs(x), np.ones(44) / 44, 'same')
    i = int(np.argmax(env > env.max() * rel))
    return max(i - 44, 0)


def cut(x, start, dur, fade=0.03):
    """Vuruştan itibaren kes; kesik kuyruk tık gibi duyulmasın diye üstel sönümle kapat."""
    y = x[start:start + int(sr * dur)].copy()
    n = min(int(sr * fade), len(y))
    y[-n:] *= np.exp(-np.linspace(0, 6, n))
    return y


def lowpass(x, n):
    return np.convolve(x, np.ones(n) / n, 'same')


def highpass(x, n):
    return x - lowpass(x, n)


def resample(x, ratio):
    """ratio > 1 tizleştirir ve kısaltır."""
    t = np.arange(0, len(x) - 1, ratio)
    return np.interp(t, np.arange(len(x)), x)


def resonate(excite, modes):
    """Kaydın kendisiyle uyarılan rezonatör (Klank benzeri): (frekans, genlik, sönüm sn).
    Uyarı sonrasına çınlama payı eklenir; kuyruk kesilmez."""
    excite = np.pad(excite, (0, int(sr * 4 * max(d for _, _, d in modes))))
    out = np.zeros(len(excite))
    for f, a, decay in modes:
        r = np.exp(-1.0 / (decay * sr))
        c1, c2 = 2 * r * np.cos(2 * np.pi * f / sr), -r * r
        y = np.zeros(len(excite))
        y1 = y2 = 0.0
        e = excite.tolist()
        for i in range(len(e)):
            v = e[i] + c1 * y1 + c2 * y2
            y[i] = v
            y2, y1 = y1, v
        out += a * y / (np.abs(y).max() + 1e-9)
    return out


def biquad(x, b, a):
    b = [v / a[0] for v in b]; a = [v / a[0] for v in a]
    y = np.zeros(len(x)); x1 = x2 = y1 = y2 = 0.0
    xs = x.tolist()
    for i in range(len(xs)):
        v = b[0] * xs[i] + b[1] * x1 + b[2] * x2 - a[1] * y1 - a[2] * y2
        y[i] = v
        x2, x1, y2, y1 = x1, xs[i], y1, v
    return y


def dering(x, min_db=20, q=6):
    """Kazma kaydındaki metal çınlamayı siler: vuruştan 60 ms sonraki kuyrukta medyanın min_db üstündeki
    ton çizgilerini bulur ve her birine iki kat çentik uygular. Taşın gürültülü gövdesi kalır."""
    o = onset(x)
    tail = x[o + int(sr * 0.06):o + int(sr * 0.3)]
    X = 20 * np.log10(np.abs(np.fft.rfft(tail * np.hanning(len(tail)), 2 ** 16)) + 1e-9)
    fr = np.fft.rfftfreq(2 ** 16, 1 / sr)
    band = (fr > 300) & (fr < 12000)
    med = np.median(X[band])
    lines = []
    for i in np.argsort(np.where(band, X, -1e9))[::-1][:2000]:
        if X[i] - med < min_db:
            break
        if all(abs(fr[i] - f) > fr[i] / q for f in lines):
            lines.append(fr[i])
    for f in lines:
        w = 2 * np.pi * f / sr
        alpha = np.sin(w) / (2 * q)
        for _ in range(2):
            x = biquad(x, [1, -2 * np.cos(w), 1], [1 + alpha, -2 * np.cos(w), 1 - alpha])
    return x


def sweep(f0, f1, dur, decay):
    t = np.arange(int(sr * dur)) / sr
    f = f0 * (f1 / f0) ** (t / dur)
    return np.sin(2 * np.pi * np.cumsum(f) / sr) * np.minimum(t / 0.003, 1) * np.exp(-t / decay)


def mix(*parts):
    n = max(int(sr * s) + len(p) for s, p in parts)
    x = np.zeros(n)
    for s, p in parts:
        o = int(sr * s)
        x[o:o + len(p)] += p
    return x


def loud_db(x, win=0.05):
    """En yüksek 50 ms'lik pencerenin RMS'i: uzun kuyruk ya da sessizlik ölçüyü bozmaz."""
    n = int(sr * win)
    e = np.convolve(x ** 2, np.ones(n) / n, 'valid') if len(x) > n else np.array([np.mean(x ** 2)])
    return 10 * np.log10(e.max() + 1e-12)


def save(name, x, level, peak_cap=-3.0, folder=''):
    """Seviye en yüksek 50 ms penceresine göre ayarlanır (oyundaki önem sırası), tepe tavanı aşılırsa kısılır.
    Sondaki -60 dBFS altı kuyruk kırpılır."""
    x = x - np.mean(x)
    x = x * 10 ** ((level - loud_db(x)) / 20)
    pk = 20 * np.log10(np.abs(x).max())
    if pk > peak_cap:
        x *= 10 ** ((peak_cap - pk) / 20)
    env = np.convolve(np.abs(x), np.ones(220) / 220, 'same')
    loud = np.where(env > 10 ** (-60 / 20))[0]
    x = x[:loud[-1] + 1] if len(loud) else x
    n = int(sr * 0.0005)
    x[:n] *= np.linspace(0, 1, n)
    n = int(sr * 0.004)
    x[-n:] *= np.linspace(1, 0, n)
    with wave.open(os.path.join(OUT, folder, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


def pair(name, plain, hybrid, level, peak_cap=-3.0):
    save(name, plain, level, peak_cap, folder='plain')
    save(name, hybrid, level, peak_cap)


K = 'kenney_impact-sounds/Audio/'
R = 'kenney_rpg-audio/Audio/'
I = 'kenney_interface-sounds/Audio/'
U = 'kenney_ui-audio/Audio/'

# ---- Kutuya gir / çık: tahta kutu vuruşu + kumaş; rezonatör girerken La4-Re6, çıkarken Re4-La4 ----
w = load(K + 'impactWood_light_003.ogg'); w = cut(w, onset(w), 0.16)
cl = load(R + 'cloth3.ogg'); cl = cut(cl, onset(cl), 0.12, 0.05)
ring = resonate(highpass(w, 8), [(A4, 1.0, 0.035), (D6, 0.35, 0.018)])
pair('sfx_box_in', mix((0, w), (0, 0.25 * cl)),
     mix((0, w), (0, 0.25 * cl), (0, 0.22 * ring)), -18)

w = load(K + 'impactWood_light_000.ogg'); w = resample(cut(w, onset(w), 0.16), 1.12)
cl = load(R + 'cloth1.ogg'); cl = cut(cl, onset(cl, 0.3), 0.16, 0.06)
ring = resonate(highpass(w, 8), [(D4, 1.0, 0.04), (A4, 0.3, 0.02)])
pair('sfx_box_out', mix((0, 0.7 * w), (0, 0.6 * cl)),
     mix((0, 0.7 * w), (0, 0.6 * cl), (0, 0.2 * ring)), -19.5)

# ---- İniş: ağır tahta vuruşu + kaydın zarfını izleyen alçak gümleme (ağırlık) ----
for i, f in enumerate(['impactWood_heavy_000', 'impactWood_heavy_001', 'impactWood_heavy_004']):
    w = load(K + f + '.ogg'); w = cut(w, onset(w), 0.22, 0.06)
    env = np.convolve(np.abs(w), np.ones(220) / 220, 'same'); env /= env.max()
    sub = sweep(105, 50, len(w) / sr, 0.06)[:len(w)] * env ** 0.5
    pair(f'sfx_land_0{i + 1}', w, mix((0, w), (0, 0.45 * sub)), -15.5)

# ---- Adım: gerçek bot kaydı, topuk + parmak (sentez yok). Beton + sentez zırh tınısı ve tek vuruşlu bot
# denendi; kulakta en çok adıma benzeyen bu oldu. Karma = düz. ----
for i, f in enumerate(['footstep00', 'footstep01', 'footstep02', 'footstep06']):
    s = load(R + f + '.ogg'); s = cut(s, onset(s), 0.15, 0.03)
    pair(f'sfx_step_0{i + 1}', s, s, -32)

# ---- Merdiven: tahta kalas vuruşu (alçak gövde kesilir) + basamak perdesi Re-Fa-La ----
for i, (f, p) in enumerate([('impactPlank_medium_000', D4 * 1.5), ('impactPlank_medium_002', F4 * 1.5), ('impactPlank_medium_003', A4)]):
    s = load(K + f + '.ogg'); s = highpass(cut(s, onset(s), 0.12, 0.04), 40)
    ring = resonate(highpass(s, 6), [(p, 1.0, 0.035), (p * 2.4, 0.3, 0.012)])
    pair(f'sfx_ladder_0{i + 1}', s, mix((0, s), (0, 0.12 * ring)), -27)

# ---- Taş: kazma-kaya vuruşu; kırılmada buz ezilme dokusu taş kırıntısı olarak, ikisinde de alçak gümleme ----
m = load(K + 'impactMining_002.ogg'); m = resample(dering(cut(m, onset(m), 0.2, 0.06)), 0.9)
env = np.convolve(np.abs(m), np.ones(220) / 220, 'same'); env /= env.max()
pair('sfx_stone_bump', m, mix((0, m), (0, 0.5 * sweep(120, 75, len(m) / sr, 0.04)[:len(m)] * env ** 0.5)), -21.5)

m = load(K + 'impactMining_001.ogg'); m = resample(dering(cut(m, onset(m), 0.3, 0.08)), 0.85)
ice = load('_selected/10_break_gravestone_stone/ice_block_crushed_heavy.wav')
grit = resample(lowpass(cut(ice, onset(ice), 0.5, 0.2), 4), 0.8)
grit *= np.exp(-np.arange(len(grit)) / (sr * 0.12))
pair('sfx_stone_break', mix((0, m), (0.01, 0.55 * grit)),
     mix((0, m), (0.01, 0.55 * grit), (0, 0.55 * sweep(95, 45, 0.35, 0.07))), -10, -1)

# ---- Arayüz: gerçek düğme tıkları; perdeyi tıkın kendisiyle uyarılan tahta tokmak tınısı verir ----
c = load(U + 'switch14.ogg'); c = cut(c, onset(c), 0.06, 0.02)
pair('sfx_ui_move', c, mix((0, 0.8 * c), (0, 0.2 * resonate(c, [(A5, 1.0, 0.014), (A5 * 3.9, 0.15, 0.005)]))), -26.5)

c = load(U + 'click3.ogg'); c = cut(c, onset(c), 0.07, 0.02)
lo = resonate(c, [(D5, 1.0, 0.025), (D5 * 3.9, 0.12, 0.008)])
hi = resonate(c, [(A5, 1.0, 0.035), (A5 * 3.9, 0.12, 0.01)])
plain = mix((0, c), (0.045, 0.7 * c))
pair('sfx_ui_confirm', plain, mix((0, 0.8 * c), (0.045, 0.6 * c), (0, 0.22 * lo), (0.045, 0.25 * hi)), -18)

c = load(U + 'click2.ogg'); c = cut(c, onset(c), 0.05, 0.02)
hi = resonate(c, [(A5, 1.0, 0.02), (A5 * 3.9, 0.1, 0.006)])
lo = resonate(c, [(D5, 1.0, 0.03), (D5 * 3.9, 0.1, 0.008)])
plain = mix((0, c), (0.045, 0.7 * c))
pair('sfx_ui_back', plain, mix((0, 0.8 * c), (0.045, 0.6 * c), (0, 0.2 * hi), (0.045, 0.22 * lo)), -20)
# ======== Düşmanlar, diken, mağara ortamı ========
S1 = 'Sonniss.com-GDC2026-GameAudioBundle1of5/'
S2 = 'Sonniss.com-GDC2026-GameAudioBundle2of5/'
S3 = 'Sonniss.com-GDC2026-GameAudioBundle3of5/'
S5 = 'Sonniss.com-GDC2026-GameAudioBundle5of5/'


def piece(x, start, dur, fade_in=0.01, fade_out=0.08):
    """Uzun kayıttan parça: yumuşak giriş, üstel çıkış."""
    y = x[int(sr * start):int(sr * (start + dur))].copy()
    a, b = int(sr * fade_in), int(sr * fade_out)
    y[:a] *= np.linspace(0, 1, a)
    y[-b:] *= np.exp(-np.linspace(0, 6, b))
    return y


def onsets(x, rel=0.35, gap=0.12):
    env = np.convolve(np.abs(x), np.ones(220) / 220, 'same')
    thr = env.max() * rel
    up = np.where((env[1:] > thr) & (env[:-1] <= thr))[0]
    out = []
    for u in up:
        if not out or u - out[-1] > sr * gap:
            out.append(u)
    return out


def fftconv(x, h):
    n = len(x) + len(h) - 1
    m = 1 << (n - 1).bit_length()
    return np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(h, m), m)[:n]


def cave_ir(seconds=1.4, seed=5):
    """Mağara yankısı: üstel sönen, tizleri hızlı kaybeden gürültü yanıtı (erken yansımalar seyrek)."""
    rng = np.random.default_rng(seed)
    t = np.arange(int(sr * seconds)) / sr
    ir = rng.standard_normal(len(t)) * np.exp(-t / 0.35)
    ir = 0.6 * lowpass(ir, 6) + 0.4 * lowpass(ir, 2) * np.exp(-t / 0.12)
    ir[:int(sr * 0.012)] = 0
    for d, g in [(0.017, 0.5), (0.029, 0.35), (0.043, 0.25)]:
        ir[int(sr * d)] += g
    return ir / np.abs(ir).sum() * 40


def save_raw(name, x, level_rms):
    """Uzun döngüler için: toplam RMS'e göre seviye, kırpma yok."""
    x = x - np.mean(x)
    x = x * 10 ** ((level_rms - 20 * np.log10(np.sqrt(np.mean(x ** 2)))) / 20)
    with wave.open(os.path.join(OUT, name + '.wav'), 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype('<i2').tobytes())


# ---- Chort: küçük iblis. Adım: beton adımı tizleştirilmiş (toynak tıkırtısı); ses: kurt adam hırlaması 1.7x tiz ----
for i, f in enumerate(['footstep_concrete_000', 'footstep_concrete_002', 'footstep_concrete_004']):
    s = load(K + f + '.ogg'); s = resample(cut(s, onset(s), 0.1, 0.03), 1.6)
    pair(f'sfx_chort_step_0{i + 1}', s, s, -35)
g = load(S2 + 'Epic Stock Media - Halloween Game - Haunted House and Horror Audio Scare Kit/'
         'CREABeast_Creature Werewolf Growl Menacing Monstrous 06_ESM_HALG.wav')
for i, start in enumerate([0.35, 1.6, 3.1]):
    v = resample(piece(g, start, 0.9, 0.02, 0.25), 1.7)
    pair(f'sfx_chort_growl_0{i + 1}', v, v, -24)

# ---- Swampy: bataklık yaratığı. Adım: slime kaydındaki tek tek ıslak şapırtılar + yumuşak gövde; ses: su yaratığı gurultusu ----
sl = load('kenney_sci-fi-sounds/Audio/slime_001.ogg')
soft = load(K + 'impactSoft_medium_002.ogg'); soft = cut(soft, onset(soft), 0.1, 0.04)
ons = onsets(sl)
picks = [ons[k] for k in (2, 6, 11) if k < len(ons)]
for i, o in enumerate(picks):
    w = resample(cut(sl, max(o - 44, 0), 0.16, 0.06), 0.85)
    pair(f'sfx_swampy_step_0{i + 1}', w, mix((0, w), (0, 0.4 * soft)), -35)
gu = load(S5 + 'SoundBits - Vox Bestiae - Source Elements/CREAAqua_Aquatic Creature Gurgling 2_SNDBTS_VB-SE.wav')
for i, start in enumerate([0.1, 1.35, 2.55]):
    v = resample(piece(gu, start, 0.75, 0.02, 0.2), 0.9)
    pair(f'sfx_swampy_gurgle_0{i + 1}', v, v, -24)

# ---- Diken: bıçak saplanması + hafif metal vuruş; ölüm sesiyle birlikte çalar ----
kn = load(R + 'knifeSlice.ogg'); kn = cut(kn, onset(kn), 0.25, 0.08)
mt = load(K + 'impactMetal_light_002.ogg'); mt = cut(mt, onset(mt), 0.2, 0.08)
pair('sfx_spike_hit', kn, mix((0, kn), (0, 0.5 * mt)), -14, -1)

# ---- Mağara ortamı: 24 sn dikişsiz döngü. Baca rüzgârının sakin bölümü (alçak, yumuşak) + ara ara damla ----
L = 24.0
wind = load(S3 + 'InMotionAudio - Chimney Wind/WINDInt_ChimneyWind05_InMotionAudio_ChimneyWind.wav')
seg = lowpass(wind[int(sr * 30):int(sr * (30 + L + 2))], 5)
n, X = int(sr * L), int(sr * 2)
bed = seg[:n].copy()
ramp = np.linspace(0, 1, X)
bed[:X] = seg[:X] * np.sqrt(ramp) + seg[n:n + X] * np.sqrt(1 - ramp)  # son -> baş geçişi: dikiş yok

splash = load(S1 + '344 Audio - Elemental Palette Designed Vol. 1/'
              'WATRMisc_Water, Liquid Impact, Bubble, Sci Fi, Hit 04_344 Audio_Elemental Palette Designed Vol 1.wav')
splash = lowpass(cut(splash, onset(splash), 0.05, 0.03), 3)


def drop(f):
    """Damla: gerçek su vuruşu + yükselen kısa damla tınısı (rezonans balonun perdesi)."""
    t = np.arange(int(sr * 0.12)) / sr
    ping = np.sin(2 * np.pi * np.cumsum(f * (1 + 0.5 * (1 - np.exp(-t / 0.01)))) / sr) * np.exp(-t / 0.03)
    return mix((0, 0.5 * splash), (0.002, 0.6 * ping))


drops = np.zeros(n + sr * 2)
for at, f, g_ in [(2.1, D6, 1.0), (7.8, A5, 0.7), (9.05, F5 * 2, 0.5), (15.4, D6, 0.8), (20.7, 1046.5, 0.6)]:  # Re minör: Re6 La5 Fa6 Re6 Do6
    d = drop(f) * g_
    o = int(sr * at)
    drops[o:o + len(d)] += d
wet = fftconv(drops, cave_ir())[:len(drops)]
drops = 0.5 * drops + wet
drops[:len(drops) - n] += drops[n:]  # yankı kuyruğu döngünün başına sarılır
bed /= np.sqrt(np.mean(bed ** 2))
loop = bed + 6 * drops[:n] / np.abs(drops).max()  # damla tepesi rüzgârın RMS'inin ~15 dB üstünde
save_raw('amb_cave_loop', loop, -36)
print('ok')
