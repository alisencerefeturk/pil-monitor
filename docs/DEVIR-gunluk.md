# PilMonitor — devir günlüğü

En yeni girdi en üstte. [`DEVIR.md`](DEVIR.md)'den taşınan ayrıntı buraya gelir. Her girdi şunları yazar: ne yapıldı (dosyalar, commit'ler), kim yaptı (model, hesap), kararlar, doğrulama (komut ve sonucu), açık kalanlar.

## 2026-12-05 — depo public yapıldı

- Kullanıcı isteği: public yap, insanlarla paylaşılacak, kişisel veri olmasın.
- Tarama (bütün commit'ler): e-posta, isim, MAC/BT adresi, seri no, token, IP yok; yazar/committer yalnız GitHub noreply kimliği. Güncel belgelerden depo sahibinin yerel klasör yolları, bakım kaydı yolu ve geçici klasör yolu çıkarıldı.
- Eski commit'lerde `C:\Users\pc\…` biçiminde yerel yollar kalıyor; kişisel veri olmadığı için geçmiş yeniden yazılmadı (force push gerekirdi).

## 2026-12-05 00:38 — anlık güncelleme (olay tabanlı + paralel yenileme)

- Kullanıcı isteği: "Apple gibi anlık" olsun, ama uygulamanın verimliliği bozulmasın. Yapan: Claude Opus 5.5, ana hesap.
- `Monitor`: kaynaklar adlı ve **paralel** (`Request(kaynaklar…)` kuyruğu, istekler birleşir, kaybolmaz); HID listesi yalnız takma/çıkarmada ya da 10 dk'da bir yeniden çıkarılır; yavaş kaynak varsa 1,5 sn'de hazır olanlar gösterilir, kalanı gelince yeniden çizilir. Hafıza dosyası yalnız değer değişince (ya da 10 dk'da bir) yazılır.
- Olaylar: `DeviceEvents` (RegisterDeviceNotification, tüm arayüz sınıfları) → 0,7 sn ve 5 sn sonra yenileme; BT cihazı bağlanınca dakikada en çok bir kısa BLE taraması. `HidListeners`: Logitech alıcısında yalnız pil (0x1004 indeksi) ve 0x1D4B / 0x41 bildirimleri, Arctis dongle'ında B0 dışı raporlar → yalnız o kaynağın yenilemesi. Çok konuşan arayüz 30 dk susturulur (5 dk'da 40 olay).
- AirPods: yayın farklı değer taşıyınca liste anında yeniden çizilir (cihaz sorgusu yok). Burst'ler artık birbirini kesmiyor, pencereyi uzatıyor.
- Açık pencere 4 sn'de bir canlı yenilenir; üzerine gelinen hücrenin ayrıntısı yenilemede kaybolmuyor. Tepsi simgesi yalnız değer değişince yeniden çiziliyor.
- Logitech: bilinmeyen yuva yoklaması 500 ms (bilinen yuva 2000 ms). X82 `Updated` alanı yorum satırında kalmıştı, düzeltildi.
- Yeni: `PilMonitor.exe --trace <dosya>` olayları ve yenileme sürelerini yazar; `--dump` kaynak başı süreleri yazar.
- Doğrulama (bu makine): tam tarama 10,2 sn → 2,6 sn; rutin yenileme ~100 ms (çoğu WMI); Logitech olayıyla tek kaynak yenilemesi 5–18 ms. Boşta CPU ~62 → ~16–47 ms/dk, çalışma kümesi 68 → ~52 MB, iş parçacığı 19 → 12. Okunan değerler önceki sürümle aynı.
- Doğrulanmadı: takma/çıkarma ile anlık güncelleme gerçek kabloyla denenmedi (kayıt "cihaz olayları dinleniyor" ile başarılı); Arctis'in kendiliğinden rapor gönderip göndermediği bilinmiyor (2 dk boşta hiç göndermedi).

## 2026-12-05 00:22 — yaygın cihazlar için pil desteği, kullanıcı dostu kurulum akışı

- Kullanıcı isteği: internetten yaygın cihazların pil okuma yöntemlerini araştır, varsayılan olarak ekle; ajan kullanıcıya "şunları buldum" desin, birlikte test etsin, "başka cihaz var mı" diye sorsun.
- Araştırma: 3 paralel alt ajan (oyun kolları; fare/klavye; kulaklıklar). Kaynaklar: Linux sürücüleri, SDL, Microsoft XInput belgeleri, HeadsetControl, openrazer, rivalcfg. Yalnız salt okuma sorguları seçildi; kod kopyalanmadı.
- Yeni `MoreDevices.cs`: Xbox (XInput), DualShock 4, Switch (pasif), SteelSeries kulaklıklar (8 aile) ve fareler, HyperX Cloud II / Alpha, Logitech G kulaklıklar, Corsair Void / Virtuoso XT-SE, Razer fare/klavye. Logitech alıcı okuyucusuna 0x1000/0x1001/0x1F20 ve cihaz türü (0x0005 fn 2) eklendi.
- `tools/detect.ps1`: tek destek tablosu (dogrulandi / test-edilmedi / kismi / desteklenmiyor), `-All` tanınmayan cihazlar (bilinen BT cihazlarının servisleri adresle eleniyor). AGENTS.md A bölümü: hazırlık → "şunları buldum" (3 grup) → birlikte test → "başka cihaz var mı" → başlat + otomatik başlatmayı sor → kapanış; geri bildirim notu biçimi.
- Doğrulama: derleme temiz; kendi cihazlarla `--dump` önceki değerlerle aynı (G309 %70, Arctis %66–67, X82 %68, Game Deck %48), yenileme ~10–11 sn (önceki gibi); temiz klonda PS 5.1 ile `install.ps1 -NoStart` çıkış 0, `detect.ps1 -All -Dump` doğru, Run değeri değişmedi.
- Doğrulanmadı: yeni eklenen okuyucuların hiçbiri gerçek cihazda denenmedi (bu makinede o cihazlar yok).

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
- Proje eski çalışma klasöründen ayrı proje klasörüne taşındı; otomatik başlatma (`HKCU\…\Run\PilMonitor`) yeni yola çevrildi.
- Simgeler Codex `gpt-6.2-sol` ile baştan çizildi (kullanıcı önceki seti "çocuksu" bulup reddetti).
- Git: `main`, ilk commit, GitHub private `alisencerefeturk/pil-monitor`, push edildi.
- Önceki geçmiş (cihaz protokollerinin bulunuşu, tasarım turları): depo sahibinin yerel bakım kaydında.
