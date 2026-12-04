# PilMonitor — devir günlüğü

En yeni girdi en üstte. [`DEVIR.md`](DEVIR.md)'den taşınan ayrıntı buraya gelir. Her girdi şunları yazar: ne yapıldı (dosyalar, commit'ler), kim yaptı (model, hesap), kararlar, doğrulama (komut ve sonucu), açık kalanlar.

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
