# PilMonitor — devir günlüğü

En yeni girdi en üstte. [`DEVIR.md`](DEVIR.md)'den taşınan ayrıntı buraya gelir. Her girdi şunları yazar: ne yapıldı (dosyalar, commit'ler), kim yaptı (model, hesap), kararlar, doğrulama (komut ve sonucu), açık kalanlar.

## 2026-12-05 00:04 — paylaşılan kullanıcıların ajanları için otomatik kurulum

- Kullanıcı isteği: depo paylaşılan kişiler kendi AI ajanlarına verdiğinde kurulum ve cihaz tespiti otomatik yapılsın.
- Yeni: `install.ps1` (ön koşul denetimi, derleme, `-Autostart` / `-NoStart` / `-Uninstall` / `-Purge`; Run değeri yalnız `-Autostart` ile yazılır), `tools/detect.ps1` (salt okunur destek tablosu, `-Dump` gerçek okuma, `-Json`), `GEMINI.md`, `.github/copilot-instructions.md`.
- AGENTS.md ikiye bölündü: A. Kurulum (kullanıcının ajanı: adımlar, yapma listesi, sorun giderme) ve B. Geliştirme (eski kurallar). README'ye kurulum bölümü.
- Doğrulama: temiz klonda Windows PowerShell 5.1 ile `install.ps1 -NoStart` (çıkış 0, Run değeri değişmedi), `detect.ps1` (6 cihaz), `-Dump` (G309 %70, X82 %68, Arctis %67, Game Deck %48 okundu), `-Json` geçerli.
- Doğrulanmadı: başka bir bilgisayarda ve başka cihazlarla deneme yapılmadı.

## 2026-12-05 00:0x — Game Deck pili görünmüyordu (düzeltildi)

- Belirti: Game Deck BT ile bağlı, Windows %48 gösteriyor, uygulamada yok.
- Sebep: `WinBattery.Poll` tek `try` içinde dönüyordu. DualSense ve AirPods pil anahtarını boş değerle (tip 0) döndürüyor; `Convert.ToInt32` patlayınca döngü bitiyor, sonraki cihazlar (Game Deck) atlanıyordu. DualSense BT'ye bağlı değilken sorun görünmüyordu.
- Düzeltme: cihaz başına `try/catch`, yalnız sayısal ve 0–100 arası değer kabul.
- Doğrulama: `PilMonitor.exe --dump` → Game Deck %48 bağlı, DualSense %15 şarjda, diğerleri okunuyor.

## 2026-12-04 23:54 — AirPods simgesi, SVG çizici, DualSense teşhisi

- Codex 3 AirPods varyantı çizdi; kullanıcı beğenmedi, kendi SVG'sini verdi → `icons/airpods-pro2.svg` + `earbuds.svg` (commit f4d62f4).
- `SvgIcon.cs`: `<g transform>` artık alt öğelere uygulanıyor (birikimli matris); kökteki beyaz `fill` oyuk değil glif rengi sayılıyor. Diğer simgeler görsel olarak değişmedi (simge sayfası çizilip bakıldı).
- DualSense "şarj olmuyor mu?" sorusu: ham BT raporu `[54]` 23:36'da `0x10` (şarj, seviye 0), 23:52'de `0x11` (şarj, seviye 1) → cihaz şarj oluyor, uygulama doğru okuyor. Arada 23:38–23:52 kumanda BT'den düştü (HID yolu yok, hata 2).

## 2026-12-04 23:24 — proje düzeni kuruldu

- `proje-kur` skill'i (hafif profil), Claude Opus 5.5, ana hesap, ev PC'si: AGENTS.md, CLAUDE.md, README.md, .gitignore, .githooks/commit-msg, docs/DEVIR.md, docs/DEVIR-gunluk.md, docs/KARARLAR.md, docs/PROTOKOLLER.md.
- Proje `C:\Users\pc\Documents\PC Rep\PilMonitor`'dan `C:\Users\pc\Desktop\Projects\PilMonitor`'a taşındı; otomatik başlatma (`HKCU\…\Run\PilMonitor`) yeni yola çevrildi.
- Simgeler Codex `gpt-6.2-sol` ile baştan çizildi (kullanıcı önceki seti "çocuksu" bulup reddetti).
- Git: `main`, ilk commit, GitHub private `alisencerefeturk/pil-monitor`, push edildi.
- Önceki geçmiş (cihaz protokollerinin bulunuşu, tasarım turları): `C:\Users\pc\Documents\PC Rep\KAYITLAR.md` K-014.
