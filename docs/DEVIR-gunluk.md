# PilMonitor — devir günlüğü

En yeni girdi en üstte. [`DEVIR.md`](DEVIR.md)'den taşınan ayrıntı buraya gelir. Her girdi şunları yazar: ne yapıldı (dosyalar, commit'ler), kim yaptı (model, hesap), kararlar, doğrulama (komut ve sonucu), açık kalanlar.

## 2026-12-12 14:52 — okuyucu hata düzeltmeleri, Arctis Pro Wireless (Claude Opus 5.5, ana hesap)

- Kullanıcı: "Evet, hataları düzelt" (araştırma özetinin 1. bölümü).
- SteelSeries (`MoreDevices.cs` `SteelSeriesHeadsets`): Arctis 9 cevabı `[1]=AA [2]=01` ile eşleşiyor (eskiden hiç eşleşmezdi), MI_00 tercih; Arctis 7 ve Arctis 1 ailesi yalnız FF43:0202; Arctis 7 önce `06 14` ile bağlantıyı sorar; Arctis 7+ / Nova 5 bağlı = `[2]==3`; NovaLevel/7+/Nova 5/Nova Pro'da "dolu" ayrıldı. Yeni: Arctis Pro Wireless (`00 41 AA`, `00 40 AA`, numarasız, yankısız), PID'ler 22AB, 12F2/12F6 (Nova 4), 2264, 2269/226D (Nova 3 Wireless), 225D, 12D0/12D2. Pil arayüzü bulunamayan tanınmış kulaklık artık "tanındı, pil arayüzü bulunamadı" diye listelenir.
- Razer: Mamba 0072/0073 düzeltildi; modele göre bekleme (Orochi V2 400 ms); `00` durumunda yeniden okuma; 5 deneme; AA pilli farelerde şarj sorulmaz; yüzde yuvarlanır; şarj `≠0`; kablolu BlackWidow V4 PID'leri 02B9/02D7/02D4 ve Joro 02CD.
- Logitech: 0x1F20 için çekirdeğin ayrı tablosu (`HidUtil.AdcToPct`), Li-ion eğrisi çekirdeğin 0x1001 noktalarına çekildi; 0x1000 şarjda 0 → bilinmiyor, dolu → %100.
- Corsair: Void `[3]==16` kabloda pil yok, `[4]==0` pil bilgisi yok; Virtuoso cevap denetimi (`[1]=01 [2]=02`), durum 3 = dolu.
- Kollar: XInput %10/40/70/100; DS4 ve Switch için aynı modelden ikinci kola `#2` anahtarı (`HidUtil.UniqueKey`); DS4 adaptörü "kablosuz adaptör"; DS4 Bluetooth `[1]&0x80`; Switch şarjda seviye 8 = dolu. DualSense/DS4 Bluetooth `0x05` dokunulmadı (açık soru).
- `tools/detect.ps1`: ASUS/MSI artık `-All`'da görünür (yalnız MSI 7xxx anakart ve ASUS AURA/LED gizli); tabloya yeni SteelSeries/Razer PID'leri; Arctis Pro Wireless `test-edilmedi`.
- Belgeler: PROTOKOLLER (SteelSeries tablosu, asla gönderilmeyecek komutlar, Razer, Logitech eğrileri, Corsair, eklenmeyenler), README, `arastirma/OZET.md` durum notu. `surum.txt` 1.1.0.
- Doğrulama: `build.ps1` uyarısız (1.1.0); `detect.ps1 -All` hatasız; `detect.ps1 -Dump`: G309 %70, X82 %83, DualSense %85, Dynamite Quattro %100, Game Deck %28 (doğrulanmış cihazlar etkilenmedi). Düzeltilen okuyucular gerçek cihazda **denenmedi**.

## 2026-12-12 14:40 — ikinci ekran simgesi, güncelleme düğmesi, uyumluluk araştırması (Claude Opus 5.5, ana hesap)

- Kullanıcı: "uygulamayı çift monitörler arası taşınabilir ve güncelleme alabilir hale getir"; "eski bir SteelSeries kulaklığı algılamadı"; "kaç ajan gerekiyorsa çalıştır, popüler markaların her cihazı için uyumluluk araştırsın".
- **İkinci ekran** (`TaskbarBadge.cs`): seçilen ekranın görev çubuğuna (`Shell_TrayWnd` / `Shell_SecondaryTrayWnd`) katmanlı alt pencere; Windows 11'in XAML katmanının üstünde tutulur (yoksa görünmüyordu). Sol tık pencereyi o ekranda simgenin üstünde açar, sağ tık tepsi menüsü, sürükleme yerini değiştirir. Ayar `%APPDATA%\PilMonitor\ayarlar.txt` (`rozet=\\.\DISPLAY2:0`). Menü: "Görev çubuğunda simge" → ekran listesi. Tepsi simgesi çizimi `TrayApp.DrawIcon`'a ayrıldı.
- **DPI:** `PilMonitor.manifest` (Per-Monitor V2 + Windows 8/10 bildirimi; katmanlı alt pencere bunu ister). Açılır pencere mantıksal 96-dpi birimlerle çizilir, açıldığı ekranın ölçeğiyle büyütülür; yazı tipleri piksel birimine çevrildi (önizleme aynı).
- **Güncelleme** (`Updater.cs`, `surum.txt`): açılıştan 30 sn sonra ve 6 saatte bir `raw.githubusercontent.com/.../main/surum.txt`; yeni sürümde menüde "Güncelle → sürüm X", balon ve pencerenin altında "Güncelle ↑". Git klonunda `git pull --ff-only` + `build.ps1 -NoStop -Out`, değilse `codeload` zip + `build.ps1 -NoStop`; yeni exe `--apply-update` ile eskinin kapanmasını bekleyip dosyaları kopyalar ve yeniden başlatır. Komut satırı: `PilMonitor.exe --update [force]`. Sürüm `build.ps1`'de `surum.txt`'den exe'ye gömülür (`BuildInfo.Version`). `install.ps1 -Purge` artık `%LOCALAPPDATA%\PilMonitor`'u da siler.
- **Araştırma:** 8 ajan; raporlar `docs/arastirma/*.md`, özet `docs/arastirma/OZET.md`. Kodda hiçbir okuyucu değiştirilmedi. Eski SteelSeries için en olası sebep: Arctis Pro Wireless (1290) okuyucusu yoktu (protokol artık biliniyor).
- Kararlar: KARARLAR'a 2 satır (güncelleme, ikinci ekran simgesi) ve 3 açık soru. AGENTS.md: dosya tablosu, `surum.txt` artırma kuralı, sorun giderme satırları.
- Doğrulama: `build.ps1` uyarısız; `--preview` değişmedi; ana ekranda simge görev çubuğunda görüldü, tıklama mesajıyla pencere simgenin üstünde açıldı (ekran görüntüsü). Git kipi güncelleme geçici iki klonla uçtan uca: 1.0.0 → 1.0.1, eski tepsi kapandı, yenisi aynı yoldan başladı. Temiz kopyada PS 5.1 `install.ps1 -NoStart` ve `detect.ps1` çalıştı; `.ps1` BOM'ları duruyor. `detect.ps1 -Dump` normal. Push sonrası zip kipi gerçek GitHub'dan denendi: git'siz 0.9.0 kopya `--update` ile 1.0.0'a geçti. Commit'ler: `700e110`, `a22625d`, `7b71b31` (PilMonitor.cs'deki X82 parçaları satır bazında ayrıldı, ayrı derlenip doğrulandı). **Doğrulanmadı:** ikinci ekran (şu an tek ekran bağlı), farklı ölçekli ekran, Explorer yeniden başlayınca simgenin geri gelmesi.

## 2026-12-06 00:16 — X82 şarj/USB modu, Bluetooth hoparlör (Claude Opus 5.5, ana hesap)

- Kullanıcı: "klavye şarj oluyor ama görmüyor; USB moduna alınca pasif oluyor", sonra "bağlı Bluetooth hoparlörü de ekleyelim".
- X82 (`PilMonitor.cs` `AttackShark`): alıcı cevabında şarj bayrağı yok (kablo tak/çıkar kayıtlarında `[7]` hep `FF`, `COL05` rapor yok). Kablo takılınca yüzde ~25 puan sıçrıyor; ≥10 puan değişim bir sonraki okumayla doğrulanınca şarj durumu değişir. `0` okuması (USB'den dönüşte ~15 sn) yok sayılır. Durum `son-durum.txt`'den 3 saate kadar geri yüklenir. USB modunda klavye `3151:5030` olarak görünür, `F7`'ye pil vermez; bağlı + şarjda + son değer gösterilir. `tools/detect.ps1`'e `5030` eklendi.
- İlk sürümde USB'den dönüşteki `0 → 74` "takıldı" sanıldı (kullanıcı bildirdi); doğrulama adımı ve 0 süzgeci bununla eklendi.
- Bluetooth (`WinBattery`): özellikler tek tek istenir (biri boşsa bütün çağrı "Not found" veriyordu). HFP "Hands-Free AG" düğümündeki pil adres eşleşmesiyle alınır; yeni tür `speaker` (sınıf kodu alt sınıf 5 ya da ad). Simge `icons/speaker.svg`: Codex `gpt-6.2-sol`. `tools/detect.ps1` de HF düğümüne bakıyor (PS 5.1 ile denendi: hoparlör %80 listelendi).
- Doğrulama: `build.ps1` temiz; `--dump`: Dynamite Quattro %80 (Windows özelliği %80), Game Deck %100, X82 %65; `--preview` hoparlör simgesiyle doğru. X82 şarj ⚡ ilk sürümde takınca yandı (%73 → %97); 2. düzeltme kullanıcıyla **doğrulanmadı**. Temiz klon + PS 5.1 kurulum denemesi yapılmadı (kurulum akışı değişmedi; `detect.ps1` yalnız tabloya satır).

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
