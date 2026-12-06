import numpy as np, wave, sys
sr = 44100
P = 2 ** (2 / 12)
def note(f, dur, decay, harm=((1,1.0),(2,0.25),(3,0.08)), attack=0.004):
    t = np.arange(int(sr*dur))/sr
    s = sum(a*np.sin(2*np.pi*f*P*k*t) for k,a in harm)
    env = np.minimum(t/attack,1)*np.exp(-t/decay)
    return s*env
def save(path, x, peak_db):
    x = x/np.max(np.abs(x))*10**(peak_db/20)
    fade = int(sr*0.01); x[-fade:] *= np.linspace(1,0,fade)
    with wave.open(path,'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((x*32767).astype('<i2').tobytes())
out = sys.argv[1]
# Anahtar: G5 -> C6, ikinci nota hafif üst üste biner
g5, c6 = 783.99, 1046.50
a = note(g5, 0.09, 0.05)
b = note(c6, 0.30, 0.10)
x = np.zeros(int(sr*0.36)); x[:len(a)] += a; o = int(sr*0.06); x[o:o+len(b)] += b
save(out+'/sfx_key_pickup.wav', x, -6)
# Ölüm: üçgen dalga A4 -> A3 düşüş + kısa gürültü vuruşu
t = np.arange(int(sr*0.38))/sr
f = 440*P*2**(-t/0.38)
ph = 2*np.pi*np.cumsum(f)/sr
tri = 2/np.pi*np.arcsin(np.sin(ph))
env = np.minimum(t/0.003,1)*np.exp(-t/0.14)
rng = np.random.default_rng(7)
noise = rng.standard_normal(len(t)); k = np.ones(8)/8; noise = np.convolve(noise,k,'same')
nenv = np.exp(-t/0.012)
save(out+'/sfx_death.wav', tri*env + 0.5*noise*nenv, -5)
# Bölüm sonu: D5 F5 A5 D6 hızlı arpej, son nota çınlar (P ile C->D)
notes = [(523.25, 0.00, 0.10), (622.25, 0.07, 0.10), (783.99, 0.14, 0.12), (1046.50, 0.21, 0.40)]
x = np.zeros(int(sr*1.0))
for f0, start, dec in notes:
    n = note(f0, 0.8 - start, dec, harm=((1,1.0),(2,0.3),(3,0.1),(4,0.04)))
    o = int(sr*start); x[o:o+len(n)] += n[:len(x)-o]
x += 0.35*np.pad(note(261.63, 0.79, 0.35), (int(sr*0.21), 0))[:len(x)]  # alt oktav dolgu
save(out+'/sfx_level_complete.wav', x, -6)
# Taş kırılması: alçak gümbürtü + boğuk çatırtı + dökülen küçük parçalar
t = np.arange(int(sr*0.4))/sr
f = 95*2**(-t/0.12)
thump = np.sin(2*np.pi*np.cumsum(f)/sr)*np.minimum(t/0.002,1)*np.exp(-t/0.07)
rng = np.random.default_rng(11)
crunch = np.convolve(rng.standard_normal(len(t)), np.ones(5)/5, 'same')*np.exp(-t/0.05)
x = 0.9*thump + 0.8*crunch
for i, start in enumerate([0.03, 0.07, 0.10, 0.15, 0.21, 0.27]):
    n = int(sr*0.012); o = int(sr*start)
    click = np.diff(rng.standard_normal(n+1))*np.exp(-np.arange(n)/(sr*0.003))
    x[o:o+n] += 0.35*(0.8**i)*click
save(out+'/sfx_stone_break.wav', x, -5)
print('ok')
