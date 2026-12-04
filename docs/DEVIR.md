# PilMonitor — devir notu

> Yeni oturum (bu makine, başka makine, Codex, ikinci hesap) **önce bunu okur**, sonra [`AGENTS.md`](../AGENTS.md)'ye uyar. Her anlamlı adımdan sonra güncellenir. Geçmiş: [`DEVIR-gunluk.md`](DEVIR-gunluk.md).

**Son güncelleme:** 2026-12-05 00:38 (Europe/Istanbul) — Claude Opus 5.5, ana hesap, ev PC'si

## ▶ BURADAN DEVAM ET

> Yalnız şu anki durum yazılır; en çok ~25 satır, her seferinde üstüne yazılır. Biten iş günlüğe taşınır.

- **Şu an:** Uygulama çalışır durumda; 6 cihaz kaynağı okunuyor. Simgeler: AirPods kullanıcının kendi çizimi, diğerleri Codex gpt-6.2-sol (kullanıcı "AirPods dışı iyi" dedi). Depo paylaşılan kişilerin ajanlarıyla kurulabilir (AGENTS.md A bölümü: "şunları buldum" → birlikte test → "başka cihaz var mı"). Yaygın cihazlar için okuyucular eklendi (`MoreDevices.cs`), hepsi **test edilmedi**. Güncelleme artık olay tabanlı ve paralel (takma/çıkarma, Logitech pil bildirimi, AirPods yayını anında; açık pencere 4 sn'de bir; arka plan 60 sn).
- **Git:** `main`; anlık güncelleme commit'i yerelde, push kullanıcı onayını bekliyor (GitHub private `alisencerefeturk/pil-monitor`).
- **Sıradaki adım:** Kullanıcıyla kablo tak/çıkar testi (`--trace` günlüğünde "takıldı" → "yenilendi" ~1 sn); sonra push. Ardından paylaşılan kullanıcılardan gelen geri bildirimlerle `test-edilmedi` okuyucuları doğrula.
- **Çalışan işçiler:** yok
- **Kullanıcıdan beklenen:** yok
- **Dikkat:** Arctis "dolu" baytı (`02`) doğrulanmadı; X82 şarj tespiti doğrulanmadı ([`PROTOKOLLER.md`](PROTOKOLLER.md)).

## Sıradaki işler (öncelik sırasıyla)

1. Geri bildirim gelen `test-edilmedi` cihazları doğrula (`tools/detect.ps1` tablosunda `dogrulandi` yap).
2. Arctis şarj dolu olduğunda `00 B0` cevabının `[4]` baytını gözle ve doğrula.
3. X82 Pro HE kabloyla takılıyken hangi PID'in göründüğünü doğrula.

## Kullanıcı tercihleri (onaylı — yeniden sorma)

- Simgeleri Claude çizmez; Codex çizer, model `gpt-6.2-sol`.
- AirPods simgesi (`icons/airpods-pro2.svg`, `earbuds.svg`) kullanıcının kendi çizimidir; değiştirilmez, yeniden çizdirilmez.
- Simge dili Apple SF Symbols ürün simgeleri. "Tombul / çocuksu" çizim istenmez. Kullanıcının sevdiği referans: iki AirPods Pro birbirine doğru eğik, koyu daire üstünde beyaz.
- Her cihaz kendi modeline özgü simgeyle gösterilir (macOS'taki gibi).
- Uygulama Windows ile başlar.

## Geçici (kaybolabilir)

- Codex istemleri ve simge sayfası betiği: `C:\Users\pc\AppData\Local\Temp\claude\s\235887927462\scratchpad\` (`codex-sol.md`, `sheet.ps1`).
