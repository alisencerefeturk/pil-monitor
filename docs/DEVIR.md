# PilMonitor — devir notu

> Yeni oturum (bu makine, başka makine, Codex, ikinci hesap) **önce bunu okur**, sonra [`AGENTS.md`](../AGENTS.md)'ye uyar. Her anlamlı adımdan sonra güncellenir. Geçmiş: [`DEVIR-gunluk.md`](DEVIR-gunluk.md).

**Son güncelleme:** 2026-12-04 23:24 (Europe/Istanbul) — Claude Opus 5.5, ana hesap, ev PC'si

## ▶ BURADAN DEVAM ET

> Yalnız şu anki durum yazılır; en çok ~25 satır, her seferinde üstüne yazılır. Biten iş günlüğe taşınır.

- **Şu an:** Uygulama çalışır durumda; 6 cihaz kaynağı okunuyor. Simgeler Codex `gpt-6.2-sol` ile SF Symbols diline göre yeniden çizildi; kullanıcının beğenisi **doğrulanmadı**.
- **Git:** `main`, ilk commit atıldı, GitHub'da private `alisencerefeturk/pil-monitor`'a push edildi.
- **Sıradaki adım:** Kullanıcıya yeni simgeleri göster; beğenmezse geri bildirimini Codex istemine ekleyip yeniden çizdir.
- **Çalışan işçiler:** yok
- **Kullanıcıdan beklenen:** Yeni simgeler hakkında görüş.
- **Dikkat:** Arctis "dolu" baytı (`02`) doğrulanmadı; X82 şarj tespiti doğrulanmadı ([`PROTOKOLLER.md`](PROTOKOLLER.md)).

## Sıradaki işler (öncelik sırasıyla)

1. Kullanıcıya yeni simgeleri göster; beğenmezse geri bildirimini Codex istemine ekleyip yeniden çizdir.
2. Arctis şarj dolu olduğunda `00 B0` cevabının `[4]` baytını gözle ve doğrula.
3. X82 Pro HE kabloyla takılıyken hangi PID'in göründüğünü doğrula.

## Kullanıcı tercihleri (onaylı — yeniden sorma)

- Simgeleri Claude çizmez; Codex çizer, model `gpt-6.2-sol`.
- Simge dili Apple SF Symbols ürün simgeleri. "Tombul / çocuksu" çizim istenmez. Kullanıcının sevdiği referans: iki AirPods Pro birbirine doğru eğik, koyu daire üstünde beyaz.
- Her cihaz kendi modeline özgü simgeyle gösterilir (macOS'taki gibi).
- Uygulama Windows ile başlar.

## Geçici (kaybolabilir)

- Codex istemleri ve simge sayfası betiği: `C:\Users\pc\AppData\Local\Temp\claude\s\235887927462\scratchpad\` (`codex-sol.md`, `sheet.ps1`).
