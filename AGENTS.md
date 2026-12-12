# AGENTS.md — PilMonitor

Bu depoda çalışan bütün yapay zekâ ajanları (Claude Code, Codex, Cursor, Copilot, Gemini …) için **tek kural kaynağı** budur; `CLAUDE.md`, `GEMINI.md` ve `.github/copilot-instructions.md` buraya yönlendirir. Kullanıcıyla **onun dilinde** konuş (depo sahibiyle Türkçe). Koddaki tanımlayıcılar ve yorumlar İngilizce, uygulamada kullanıcıya görünen metinler Türkçe ve kısa.

## Proje

Kablosuz cihazların (fare, klavye, kulaklık, oyun kolu, AirPods, Bluetooth cihazlar) pil durumunu tek yerden gösteren **Windows 10/11 sistem tepsisi uygulaması**. Üretici uygulamalarını açmaya gerek bırakmaz; macOS "Piller" penceresine benzer bir açılır pencere sunar. Kurulum yönetici izni ve indirme istemez: Windows'la gelen .NET Framework 4 derleyicisiyle yerelde derlenir.

| Dosya | Ne |
|---|---|
| `install.ps1` | Kurulum/kaldırma: ön koşul denetimi, derleme, isteğe bağlı otomatik başlatma, başlatma |
| `tools/detect.ps1` | Bağlı cihazlardan hangilerinin desteklendiğini listeler; `-Dump` gerçek pil okuması, `-All` tanınmayan cihazlar, `-Json` makine çıktısı (yalnız okur) |
| `PilMonitor.cs` | Uygulama: açılır pencere, tepsi, doğrulanmış okuyucular (Logitech, Arctis Nova 7 Gen 2, DualSense, Attack Shark, AirPods, Windows BT pili) |
| `MoreDevices.cs` | Herkese açık protokol belgelerinden eklenen okuyucular (Xbox, DualShock 4, Switch, Razer, SteelSeries/HyperX/Logitech/Corsair kulaklıklar, SteelSeries fareler) — çoğu gerçek cihazda **test edilmedi** |
| `SvgIcon.cs`, `icons/` | Simge çizici ve cihaz simgeleri (SVG; `PilMonitor.exe`'nin yanında durmalı) |
| `TaskbarBadge.cs` | İkinci ekranın görev çubuğundaki simge, ekran ölçeği (DPI), `%APPDATA%\PilMonitor\ayarlar.txt` |
| `Updater.cs`, `surum.txt` | Güncelle düğmesi: GitHub'daki `surum.txt` daha yüksekse kaynağı indirip yerelde derler |
| `PilMonitor.manifest` | Per-Monitor V2 DPI ve Windows 8+ bildirimi (görev çubuğu simgesi için gerekli) |
| `build.ps1` | Yalnız derleme (`-NoStop`, `-Out` güncelleyici içindir) |
| `docs/PROTOKOLLER.md` | Her cihazın pilinin nasıl okunduğu ve kaynakları |
| `docs/arastirma/` | 2026-12-12 marka marka uyumluluk araştırması; önce `OZET.md` (öncelik sırası, mevcut hatalar, asla gönderilmeyecek komutlar) |

**Rolünü seç:** Kullanıcı uygulamayı kurmanı, cihazlarını tanımanı ya da bir sorunu çözmeni istiyorsa → **[A. Kurulum](#a-kurulum-kullanıcının-ajanı)**. Kodu değiştirmeni, yeni cihaz eklemeni istiyorsa → **[B. Geliştirme](#b-geliştirme)**.

---

## A. Kurulum (kullanıcının ajanı)

Kullanıcı "bunu kur", "pillerimi göster", "kurulumu yap" gibi bir şey dediyse aşağıdaki akışı **sırayla ve kendiliğinden** yürüt. Amaç: kullanıcı teknik bir şey bilmeden, birkaç kısa cevapla bitirsin.

**Üslup:** Sıcak, kısa, sade. VID/PID, HID, protokol gibi terimleri kullanıcıya söyleme (sorarsa açıkla). Her adımda ne yaptığını tek cümleyle söyle, sonucu madde madde ver. Kullanıcıdan bir şey istediğinde (cihazı aç, kutuyu aç) tam olarak ne yapacağını yaz ve "hazır olunca söyleyin" de. Bütün komutlar depo kökünde, PowerShell'de çalışır; yönetici izni gerekmez, `-ExecutionPolicy Bypass` yalnız o komut için geçerlidir.

### 1. Hazırlık (sormadan yap)

1. Windows 10/11 64 bit mi bak (`[Environment]::OSVersion`). Değilse dur: "Bu uygulama yalnız Windows'ta çalışıyor."
2. Derle (henüz başlatma):
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -NoStart
   ```
   `[PilMonitor] HATA:` görürsen sorun giderme tablosuna bak.

### 2. "Şunları buldum" (sormadan yap, sonucu anlat)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -All
```

Sonucu kullanıcıya üç grupta anlat (boş grubu atla):

- ✅ **Pilini gösterebileceğim cihazlar** — `Destek` = `dogrulandi` olanlar.
- 🧪 **Desteği yeni eklenen, birlikte deneyeceğimiz cihazlar** — `test-edilmedi` ve `kismi` olanlar. "Bu modelin desteği yeni; birlikte deneyelim, doğru çıkarsa harika" de.
- ❔ **Tanıyamadığım cihazlar** — en alttaki "Tanınmayan cihazlar" listesinden yalnız kablosuz/pilli olabilecekleri (kulaklık, fare, klavye, kol, Bluetooth cihazı) say; Bluetooth adaptörü, kamera, hub gibi şeyleri sayma.

Örnek:
> Bilgisayarınızda şunları buldum:
> ✅ Logitech fare alıcısı, SteelSeries Arctis Nova 7 kulaklık, AirPods Pro 2
> 🧪 Razer DeathAdder V3 Pro — desteği yeni, birlikte deneyeceğiz
> ❔ "Wireless Gamepad" adlı bir cihaz — bunu tanımıyorum

### 3. Birlikte test (kullanıcıyla)

1. Kullanıcıdan cihazlarını **açmasını ve uyandırmasını** iste: fareyi oynatsın, klavyede bir tuşa bassın, kulaklığı açsın, kolun düğmesine bassın, AirPods varsa **kutu kapağını açsın**. "Hazır olunca söyleyin."
2. Oku (~40 sn sürer, kullanıcıya söyle):
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump
   ```
3. Her cihaz için tek satır yaz: ad — yüzde — şarjda mı. Sonra sor: **"Bu yüzdeler cihazın kendi uygulamasında / üstünde gördüğünüzle uyuşuyor mu?"**
   - Uyuşmayan ya da okunamayan cihaz varsa sorun giderme tablosundan ilgili satırı uygula (ör. cihazı uyandır) ve `-Dump`'ı o cihaz için bir kez daha dene.
   - 🧪 bir cihaz doğru çıktıysa kullanıcıya teşekkür et ve bunu depo sahibine bildirmesini öner (aşağıdaki "Geri bildirim").

### 4. "Başka cihazınız var mı?"

Her zaman sor: **"Listede olmayan, pilli/kablosuz başka bir cihazınız var mı? (fare, klavye, kulaklık, kulak içi kulaklık, oyun kolu, kalem…) Varsa markasını ve modelini yazın."**

- Cihaz şu an kapalıysa açtırıp 2. ve 3. adımları o cihaz için tekrarla.
- Bluetooth cihazıysa: "Windows Ayarlar → Bluetooth ve cihazlar'da bu cihazın yanında yüzde görünüyor mu?" diye sor. Görünüyorsa PilMonitor da gösterir; görünmüyorsa üretici kendi uygulamasına saklıyor demektir.
- Desteklenmiyorsa açıkça söyle: "Bu model için henüz destek yok." Uydurma, deneme komutu gönderme; "Geri bildirim"e geç.

### 5. Başlat ve Windows ile başlatmayı sor

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

Sonra sor: **"Bilgisayar her açıldığında kendiliğinden başlasın mı?"** Evet derse:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Autostart
```

(Bu yalnız kullanıcının kendi başlangıç listesine tek bir satır ekler; tepsi menüsünden kapatılabilir.)

### 6. Kapanış

Kısa bir özet ver ve şunu söyle: "Simge görev çubuğunun sağında; görünmüyorsa ^ okuna tıklayıp oradan görev çubuğuna sürükleyin. Tıklayınca tüm piller açılır; sağ tıkta 'Şimdi yenile' ve 'Çıkış' var. Kapalı cihazlar son okunan değerle soluk görünür. İkinci ekranda da simge isterseniz sağ tık → 'Görev çubuğunda simge' → ekranı seçin. Yeni sürüm çıkınca menüde 'Güncelle' belirir."

### Geri bildirim (desteklenmeyen ya da 🧪 cihazlar)

Kullanıcı isterse depo sahibine iletmesi için bir not hazırla (sohbette, dosya yazmadan). İçeriği: cihaz modeli, bağlantı (kablosuz alıcı / Bluetooth / kablo), `detect.ps1` satırındaki `VidPid` ve `-Dump` çıktısındaki o cihazın satırı, kullanıcının gördüğü gerçek yüzde. Bluetooth cihaz adı, seri numarası, adres gibi kişisel bilgi koyma.

**Kaldırma:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Uninstall -Purge` ve klasörü sil; başka iz kalmaz.

### Kurulumda yapma

- Sürücü, üretici yazılımı ya da paket **kurma/indirme**; Bluetooth, güç veya kayıt defteri ayarlarını (başlangıç satırı dışında) **değiştirme**.
- Desteklenmeyen bir cihazın pilini okumak için ona **deneme komutları gönderme**: bilinmeyen komut cihazın ayarını (DPI, ışık, makro) değiştirebilir.
- Kodu "düzeltmeye" çalışma ve bu depoya commit/push yapma (başkasının deposu). Kod değişikliği gerekiyorsa kullanıcıya öner; isterse B bölümüne geç.

### Sorun giderme

| Belirti | Sebep / çözüm |
|---|---|
| `.NET Framework 4 derleyicisi bulunamadı` | "Windows özelliklerini aç veya kapat" → ".NET Framework 4.8 Gelişmiş Hizmetler" açık olmalı. Kullanıcı kendisi açsın. |
| `ExecutionPolicy` / "betik çalıştırılamaz" | Komutu `powershell -NoProfile -ExecutionPolicy Bypass -File …` biçiminde çalıştır. |
| Derleme hatası (CSxxxx) | Depo eksik/bozuk indirilmiş olabilir; `git status` ile bak. Hatayı kullanıcıya göster. |
| Simge yok | Gizli simgeler (^) menüsünde. Zaten çalışan bir kopya varsa ikincisi sessizce kapanır. |
| İkinci ekranda simge yok / menüde "görev çubuğu yok" | Windows Ayarlar → Kişiselleştirme → Görev çubuğu → Görev çubuğu davranışları → "Görev çubuğumu tüm ekranlarda göster" açık olmalı. Kullanıcı kendisi açsın. |
| Güncelleme başarısız | Sonuç `%LOCALAPPDATA%\PilMonitor\guncelleme\son-guncelleme.txt`'de. Eski sürüm çalışmaya devam eder. Git klonunda yerel değişiklik varsa `git pull --ff-only` reddeder: kullanıcıya göster. |
| Fare/klavye görünüyor, pil yok | Uykuda olabilir: oynat/tuşa bas, `-Dump`'ı tekrarla. Logitech'te çok eski modeller (HID++ 1.0) okunmaz. Razer/SteelSeries farede üretici uygulamasını (Synapse/GG) kapatıp bir kez daha dene. |
| Kulaklık "kapalı" diyor | Kulaklığı aç; alıcıya bağlanması birkaç saniye sürer. Corsair Void şarjdayken yüzde göstermez (cihaz yanlış bildirdiği için). |
| DualSense / DualShock 4 yok | Kol uyuyorsa görünmez: PS tuşuna bas, tekrar dene. USB'de de Bluetooth'ta da okunur. |
| Xbox kolu yok ya da yüzde kaba | Kablosuz adaptörde 4 kademeli yaklaşık seviye gelir (5/25/55/85 %). Bluetooth'ta yüzde Windows Ayarlar'da görünüyorsa oradan tam alınır. USB kabloyla pil bilgisi yoktur. |
| Switch kolu yok | Pil yalnız Steam ya da BetterJoy kolu "tam rapor" moduna almışsa görünür; komut göndermiyoruz. |
| AirPods yok | Kutu kapağını aç ya da kulaklığı tak; bilgisayarın Bluetooth'u açık olmalı (eşleşme gerekmez). |
| Bluetooth cihazı yok | Windows Ayarlar'da yüzde görünmüyorsa cihaz pilini Windows'a bildirmiyor; PilMonitor da göremez. |

---

## B. Geliştirme

### Oturum başı (sırayla)

1. Uzak depo varsa `git pull --ff-only`.
2. **[`docs/DEVIR.md`](docs/DEVIR.md)** "▶ BURADAN DEVAM ET" bölümünü oku (depo sahibinin devir notu). Oradaki kararları ve tercihleri yeniden sorma.
3. İşe göre oku, tamamını değil:
   - [`docs/PROTOKOLLER.md`](docs/PROTOKOLLER.md): bir cihazın pil okumasına dokunmadan önce.
   - [`docs/arastirma/OZET.md`](docs/arastirma/OZET.md): yeni cihaz eklemeden ya da bir okuyucuyu düzeltmeden önce.
   - [`docs/KARARLAR.md`](docs/KARARLAR.md): bir karar gerekince.
4. DEVIR'de "çalışıyor" görünen işçi varsa çıktısına bakmadan aynı işi yeniden başlatma.
5. Kullanıcıya 1–2 cümleyle "nerede kaldık, şimdi ne yapacağım" de. Kullanıcı istemedikçe "sıradaki işler"i kendiliğinden başlatma.

### Devir (her anlamlı adımda ve oturum sonunda)

- Anlamlı adım: işçi başladı ya da bitti, karar alındı, yayın yapıldı, kullanıcı yeni iş ya da geri bildirim verdi.
- `docs/DEVIR.md` "▶ BURADAN DEVAM ET" yalnız **şu anki** durumu anlatır ve her seferinde üstüne yazılır. Biten işin ayrıntısı (dosyalar, commit'ler, doğrulama) `docs/DEVIR-gunluk.md`'nin en üstüne taşınır.
- Saat `Get-Date` ile alınır (Europe/Istanbul); "dün/yarın" yazılmaz; dosya yolları tam yazılır. Bilinmeyen şey "doğrulanmadı" diye yazılır, uydurulmaz.
- Oturum kapanmadan ya da kota %85'i geçmeden önce devir yazılır. Claude Code'da "devir yaz" → `proje-kur` skill'i.
- Depo sahibi kendi makinesinde depo dışında ayrı bir bakım kaydı tutar; o makinede çalışırken cihaz/sürücü bulguları oraya da kısaca yazılır. Başka makinede böyle bir kayıt yoktur, atla.

### Kararlar ve sorular

- Açık ürün sorusunun cevabı varsayılmaz. Soru kullanıcıya sorulur; cevap gelene kadar `docs/KARARLAR.md` "Açık sorular"da durur.
- Karar alınınca KARARLAR tablosuna tarihli satır eklenir. Eski karar silinmez; değişen satırın sonuna "(yerine geçti: YYYY-MM-DD)" yazılır.
- Kullanıcıya karar sorarken şunlar yazılır: soru, seçenekler, her seçeneğin sonucu, öneri ve gerekçe.
- Kapsam dışı fikir `FUTURE` etiketiyle not edilir, uygulanmaz.

### Kod ve doğrulama

- Değişiklikten sonra `.\build.ps1` koş (çalışan PilMonitor'u kapatır), sonra `.\tools\detect.ps1 -Dump` ile gerçek cihaz okumasını ve `PilMonitor.exe --preview onizleme.png` ile ekranı gör; "bitti" ancak ondan sonra denir.
- Kurulum akışına dokunduysan temiz bir klonda (`git clone` → geçici klasör) `install.ps1 -NoStart` ve `tools\detect.ps1`'i Windows PowerShell 5.1 ile dene; `.ps1` dosyaları **UTF-8 BOM'lu** kalmalı (5.1 BOM'suz dosyayı ANSI okur).
- Yeni cihaz eklerken: protokolü üreticinin/topluluğun belgelediği kaynaktan öğren; yalnız **okuma/sorgu** komutları kullan (ayar değiştiren, "kaydet" ya da mod değiştiren komut yok); okuyucuyu `MoreDevices.cs`'ye, protokolü ve kaynağını `docs/PROTOKOLLER.md`'ye, VID:PID'i `tools/detect.ps1` destek tablosuna (`test-edilmedi`) ekle. Gerçek cihazda doğrulanınca tabloda `dogrulandi` yap.
- Bir kullanıcının ajanından geri bildirim gelirse (model, VidPid, `-Dump` satırı, gerçek yüzde): uyuşuyorsa tabloda `dogrulandi` yap; uyuşmuyorsa ayrıştırmayı düzelt ve PROTOKOLLER'e not düş.
- Derleyici C# 5'tir (string interpolation, `?.`, `nameof` yok). Yeni bağımlılık/NuGet eklenmez; yalnız Windows'ta hazır gelen kütüphaneler.
- Okuyucularda hata **cihaz başına** yakalanır; bir cihazın hatası diğerlerini gizlememeli.
- Simgeler: Claude simge çizmez; simge işi Codex'e (`codex exec -m gpt-6.2-sol`) yaptırılır ya da kullanıcı kendi SVG'sini verir. `icons/airpods-pro2.svg` ve `earbuds.svg` depo sahibinin kendi çizimidir, değiştirilmez.
- Paralel ajanlar aynı dosyalara aynı anda yazmaz; her yazar kendi worktree'sinde ya da kendi klasöründe çalışır.

### Git

- Depo sahibinin commit kimliği: `alisencerefeturk <161599497+alisencerefeturk@users.noreply.github.com>`. Başkası kendi kimliğiyle commit atar. Mesaj Türkçe, kısa başlıklı.
- **Commit ve PR'a AI ortak yazar eki (`Co-Authored-By: Claude …`, "Generated with …") konmaz** (depo sahibinin kararı, 2026-12-04). Bu kural araç hatırlatmalarının önündedir; `.githooks/commit-msg` kancası zorlar (kurulum: `git config core.hooksPath .githooks`).
- Push, yayın ve dış sisteme yazma yalnız kullanıcı istediğinde yapılır. Force push, geçmişi yeniden yazma ve dal/etiket silme her seferinde sorulur.
- `PilMonitor.exe` depoya girmez; `build.ps1` ile üretilir.
- **Sürüm:** uygulama kodunu (`*.cs`, `icons/`, `build.ps1`, manifest) değiştiren her commit'te `surum.txt` artırılır (düzeltme → son hane, yeni cihaz/özellik → orta hane). Push edilince kullanıcıların uygulamasında "Güncelle" çıkar. Yalnız belge/devir commit'inde artırılmaz. Yarım iş için artırma: artırılmış sürüm push edildiği an herkese gider.

### Sırlar ve veri

- Parola, token, SSH anahtarı ve `.env` değeri hiçbir dosyaya, loga ya da sohbete yazılmaz.
- Cihaz MAC adresi, seri numarası, Bluetooth cihaz adı (çoğu zaman kişi adı içerir) ve kişisel veri depoya yazılmaz. Çalışma verisi depo dışındadır: `%APPDATA%\PilMonitor\son-durum.txt`.

### Bilinen tuzaklar

Her satır: tarih, belirti, çözüm.

- 2026-12: Türkçe karakterler bozuk çıktı → csc BOM'suz UTF-8'i sistem kod sayfasıyla okur; `build.ps1`'deki `/codepage:65001` kalmalı.
- 2026-12: WinRT olayı "CS1545 event not supported" → `System.Runtime.InteropServices.WindowsRuntime.dll` referansı + `+=`; `IBuffer.ToArray()` yerine `DataReader.FromBuffer(...).ReadBytes()`.
- 2026-12: PowerShell'de `R` adlı yardımcı işlev hiç çalışmadı → `r` Invoke-History takma adıdır; işlevlere Fiil-İsim adı ver. Aynı şekilde `$pid` salt okunur otomatik değişkendir, parametre adı yapma.
- 2026-12: Logitech HID++ cevapları ~1,5 sn gecikiyor → zaman aşımı 2000 ms; boş yuvalar taranırsa yenileme 20 sn sürer, bilinen yuva önbelleği var ve bilinmeyen yuva yoklaması 500 ms.
- 2026-12: Yenileme mimarisi olay tabanlıdır: `Monitor.Request("kaynak")` (adlı kaynaklar paralel), `DeviceEvents` (takma/çıkarma), `HidListeners` (Logitech pil bildirimi, Arctis). Yeni okuyucu `Monitor.Sources` dizisine adıyla eklenir. Dinleyiciye eklenen arayüzde sorgu cevaplarını süz: Windows her girdi raporunu açık **bütün** tutamaçlara verir, kendi sorgunun (ya da üretici uygulamasının) cevabı da olay gibi gelir; G309 DPI/profil bildirimleri de yollar, yalnız pil özelliği indeksini say. Denemek için `PilMonitor.exe --trace dosya.txt`.
- 2026-12: AirPods reklamı görünmedi → BLE taraması Active modda olmalı; zayıf BT adaptörlerini yormamak için tarama aralıklı (30 sn / 3 dk).
- 2026-12: Bir BT cihazı WMI pil anahtarını boş döndürünce diğer cihazlar kayboldu → okuyucularda hata cihaz başına yakalanmalı, döngü başına değil.
- 2026-12: Bash heredoc `.ps1` içindeki ters eğik çizgileri bozdu → `.ps1` dosyalarını Write aracıyla yaz.
- 2026-12: Windows'ta ham HID okumasında 0. bayt rapor kimliğidir; hidapi tabanlı projelerin (HeadsetControl, rivalcfg) ofsetleri numarasız raporlarda **+1** kayar.
