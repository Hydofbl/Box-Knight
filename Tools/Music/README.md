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
Hepsi tohumlu ya da sabit kaynaklı: aynı kod aynı dosyayı verir. Önce geçici bir klasöre üret,
yalnız değişen dosyaları `Assets/Audios` içine kopyala; .meta'ları koru (GUID'ler sahnelere ve SfxBank'e bağlı).

- `python gen_sfx.py <çıkış>` – sentez: `sfx_key_pickup`, `sfx_death`, `sfx_level_complete` (Re tonuna akortlu).
- `python gen_sfx_hybrid.py <AudioSources klasörü> <çıkış>` – kayıt + sentez: kutu gir/çık, iniş, adım, merdiven,
  taşa çarpma, taş kırılması, arayüz, düşman adım ve sesleri (Chort, Swampy), diken, mağara ortamı döngüsü (`amb_cave_loop`, 24 sn). Kayıt vuruşu ve malzemeyi verir; sentez katmanı aynı kayıtla uyarılan,
  Re minöre akortlu rezonatörlerdir. `<çıkış>/plain/` aynı kayıtların yalnız temizlenmiş halidir (karşılaştırma için).
  Kaynak klasör depoda değil: Kenney Impact/RPG/Interface/UI/Sci-Fi Audio (CC0) ve Sonniss GDC 2026 (Kopeikin Designed Ice,
  ESM Halloween, SoundBits Vox Bestiae, InMotionAudio Chimney Wind, 344 Audio Elemental Palette).

Oyun içi küçük sesler `Assets/Resources/SfxBank.asset` üzerinden çalınır. Karma sesler ve taş kırılması Unity'de
**normalize kapalı** içe aktarılır: seviye, en yüksek 50 ms penceresine göre betikte ayarlanır ve oyundaki önem
sırasıdır (taş kırılması -10, iniş -15.5, onay -18, kutu -18/-19.5, taşa çarpma -21.5, gezinme -26.5, merdiven -27, adım -32 dBFS).
