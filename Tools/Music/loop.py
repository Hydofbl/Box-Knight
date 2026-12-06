import numpy as np, wave, sys, subprocess, json, re
M = sys.argv[1]
sr = 48000; L = int(round(40 * 4 * 60 / 100 * sr)); off = 2432
w = wave.open(M + '/render.wav'); n = w.getnframes(); raw = w.readframes(n)
b = np.frombuffer(raw, np.uint8).reshape(-1, 3)
x = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int32) << 16))
x = np.where(x >= 1 << 23, x - (1 << 24), x).astype(np.float64) / (1 << 23)
x = x.reshape(-1, 2)
loop = x[off:off + L].copy(); tail = x[off + L:]
loop[:len(tail)] += tail
print('samples', len(loop), 'expected', L, 'raw peak dBFS', round(20 * np.log10(np.abs(loop).max()), 2))
def write(path, y):
    y = np.clip(y, -1, 1); i = np.round(y * (2**23 - 1)).astype(np.int32)
    by = np.stack([(i & 255), (i >> 8) & 255, (i >> 16) & 255], -1).astype(np.uint8)
    with wave.open(path, 'wb') as o:
        o.setnchannels(2); o.setsampwidth(3); o.setframerate(sr); o.writeframes(by.tobytes())
write(M + '/loop_raw.wav', loop)
def lufs(path):
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-i', path, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr
    I = float(re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1]); P = float(re.findall(r'Peak:\s+(-?[\d.]+) dBFS', r)[-1]); return I, P
I, P = lufs(M + '/loop_raw.wav'); print('raw', I, 'LUFS', P, 'dBTP')
g = -19.0 - I
if P + g > -1.0: g = -1.0 - P
y = loop * 10 ** (g / 20)
write(M + '/loop.wav', y)
I2, P2 = lufs(M + '/loop.wav'); print('final', I2, 'LUFS', P2, 'dBTP', 'gain', round(g, 2))
# dikiş: son ve ilk örnekler arası sıçrama, komşu farklarla karşılaştır
d = np.abs(y[0] - y[-1]); typ = np.percentile(np.abs(np.diff(y, axis=0)), 99.9, axis=0)
print('seam jump', np.round(d, 5), 'p99.9 neighbor diff', np.round(typ, 5))
rms = lambda s: 20*np.log10(np.sqrt((s**2).mean())+1e-12)
print('rms last 50ms', round(rms(y[-2400:]),1), 'first 50ms', round(rms(y[:2400]),1))
sec = [round(rms(y[int(a*sr):int(b*sr)]),1) for a,b in [(0,19.2),(19.2,38.4),(38.4,57.6),(57.6,67.2),(67.2,86.4),(86.4,96)]]
print('section rms A,A2,B,breath,A3,turn', sec)
