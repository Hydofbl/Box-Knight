# Box Knight müzik ve SFX kaynakları

Ana tema (`Assets/Audios/mus_main_theme_loop_100bpm_Dm.wav`) ve iki efekt sesi bu dosyalardan üretilir.
Gerekenler: Python 3 + numpy, ffmpeg, SuperCollider 3.14.

## Ana tema
1. `python compose.py <bu klasörün tam yolu>` – notaları ve formu `render.scd` olarak yazar.
2. SuperCollider'da: `"<bu klasör>/render.scd".load;` – sessiz (NRT) render, bitince `done.txt` oluşur.
3. `python loop.py <bu klasör>` – yankı kuyruğunu başa sarar, -19 LUFS'a getirir, `loop.wav` yazar.
4. `loop.wav` dosyasını `Assets/Audios/mus_main_theme_loop_100bpm_Dm.wav` üzerine kopyala.

Form, tempo ve akorlar `compose.py` içinde; enstrümanlar `synthdefs.scd` içinde.

## Efektler
`python gen_sfx.py <Assets/Audios yolu>` – `sfx_key_pickup.wav` ve `sfx_death.wav` (Re tonuna akortlu).
