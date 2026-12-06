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
print('ok')
