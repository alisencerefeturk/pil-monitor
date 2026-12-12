# PilMonitor — devir notu

> Yeni oturum (bu makine, başka makine, Codex, ikinci hesap) **önce bunu okur**, sonra [`AGENTS.md`](../AGENTS.md)'ye uyar. Her anlamlı adımdan sonra güncellenir. Geçmiş: [`DEVIR-gunluk.md`](DEVIR-gunluk.md).

**Son güncelleme:** 2026-12-12 14:40 (Europe/Istanbul) — Claude Opus 5.5, ana hesap, ev PC'si

## ▶ BURADAN DEVAM ET

> Yalnız şu anki durum yazılır; en çok ~25 satır, her seferinde üstüne yazılır. Biten iş günlüğe taşınır.

- **Şu an:** İkinci ekran görev çubuğu simgesi, Per-Monitor DPI ve **Güncelle** düğmesi yazıldı (sürüm 1.0.0, `surum.txt`). 8 ajanlık cihaz uyumluluk araştırması bitti: [`arastirma/OZET.md`](arastirma/OZET.md). Ayrıntı: [`DEVIR-gunluk.md`](DEVIR-gunluk.md) 2026-12-12.
- **Git:** `main`, `origin/main` ile eşit; **hiçbir şey commit edilmedi** (6 Aralık X82/hoparlör işi + bugünkü iş aynı çalışma ağacında). Commit'ler ayrı tutulmalı: önce X82/hoparlör, sonra simge+güncelleme, sonra araştırma belgeleri.
- **Sıradaki adım:** Kullanıcı ikinci ekranı bağlayınca: sağ tık → "Görev çubuğunda simge" → Ekran 2; yeri ve tıklama denenir. Sonra commit + (kullanıcı isterse) push; push'tan sonra zip kipindeki güncelleme bir git'siz kopyada denenir.
- **Çalışan işçiler:** yok (8 araştırma ajanı bitti). Uygulama `--trace` ile çalışıyor.
- **Kullanıcıdan beklenen:** X82 tak/çıkar denemesi (6 Aralık'tan); ikinci ekran denemesi; arkadaşın SteelSeries kulaklığının `detect.ps1 -All` satırı; KARARLAR'daki 3 açık soru (DualSense BT modu, BT kulaklığa RFCOMM sorgusu, Switch alt komutu).
- **Dikkat:** GitHub'daki eski `build.ps1` çalışan bütün PilMonitor'ları kapatır; güncelleyici ancak yeni kod push edildikten sonra zip kipinde çalışır. Eski kurulumların düğmesi yok: bir kez elle güncellenir. Zip kipi gerçekte **denenmedi** (git kipi geçici klonlarla uçtan uca denendi).

## Sıradaki işler (öncelik sırasıyla)

1. İkinci ekran simgesini kullanıcıyla dene, X82'yi doğrula, commit'le.
2. `arastirma/OZET.md` bölüm 1: mevcut okuyucu hataları (SteelSeries Arctis 7/9, Razer Mamba/Orochi, Logitech 0x1000/0x1F20, Corsair Void).
3. Bölüm 2–3: Arctis Pro Wireless ve eksik SteelSeries/HyperX PID'leri, Beats kimlikleri, Attack Shark/Rongyuan ailesi.
4. Arctis şarj dolu `[4]=02` — araştırma (Linux çekirdeği) "dolu" anlamını doğruluyor; gerçek cihazda gözle.

## Kullanıcı tercihleri (onaylı — yeniden sorma)

- Simgeleri Claude çizmez; Codex çizer, model `gpt-6.2-sol`.
- AirPods simgesi (`icons/airpods-pro2.svg`, `earbuds.svg`) kullanıcının kendi çizimidir; değiştirilmez, yeniden çizdirilmez.
- Simge dili Apple SF Symbols ürün simgeleri. "Tombul / çocuksu" çizim istenmez. Kullanıcının sevdiği referans: iki AirPods Pro birbirine doğru eğik, koyu daire üstünde beyaz.
- Her cihaz kendi modeline özgü simgeyle gösterilir (macOS'taki gibi).
- Uygulama Windows ile başlar.

## Geçici (kaybolabilir)

- (yok)
