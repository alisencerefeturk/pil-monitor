# AGENTS.md — PilMonitor

Bu depoda çalışan bütün yapay zekâ ajanları (Claude Code, Codex, Cursor, Copilot, Gemini …) için **tek kural kaynağı** budur; `CLAUDE.md`, `GEMINI.md` ve `.github/copilot-instructions.md` buraya yönlendirir. Kullanıcıyla **onun dilinde** konuş (depo sahibiyle Türkçe). Koddaki tanımlayıcılar ve yorumlar İngilizce, uygulamada kullanıcıya görünen metinler Türkçe ve kısa.

## Proje

Kablosuz cihazların (fare, klavye, kulaklık, oyun kolu, AirPods, Bluetooth cihazlar) pil durumunu tek yerden gösteren **Windows 10/11 sistem tepsisi uygulaması**. Üretici uygulamalarını açmaya gerek bırakmaz; macOS "Piller" penceresine benzer bir açılır pencere sunar. Kurulum yönetici izni ve indirme istemez: Windows'la gelen .NET Framework 4 derleyicisiyle yerelde derlenir.

| Dosya | Ne |
|---|---|
| `install.ps1` | Kurulum/kaldırma: ön koşul denetimi, derleme, isteğe bağlı otomatik başlatma, başlatma |
| `tools/detect.ps1` | Bağlı cihazlardan hangilerinin desteklendiğini listeler; `-Dump` ile gerçek pil okuması yapar (yalnız okur) |
| `PilMonitor.cs` | Uygulamanın tamamı: HID/BLE/WMI okuyucular, açılır pencere, tepsi simgesi |
| `SvgIcon.cs` | Küçük SVG → GDI+ çizici (simgeler için) |
| `icons/` | Cihaz simgeleri (SVG). `PilMonitor.exe`'nin yanında durmalı |
| `build.ps1` | Yalnız derleme |
| `docs/PROTOKOLLER.md` | Her cihazın pilinin nasıl okunduğu |

**Rolünü seç:** Kullanıcı uygulamayı kurmanı, cihazlarını tanımanı ya da bir sorunu çözmeni istiyorsa → **[A. Kurulum](#a-kurulum-kullanıcının-ajanı)**. Kodu değiştirmeni, yeni cihaz eklemeni istiyorsa → **[B. Geliştirme](#b-geliştirme)**.

---

## A. Kurulum (kullanıcının ajanı)

Kullanıcı "bunu kur", "pillerimi göster", "kurulumu yap" gibi bir şey dediyse aşağıdaki adımları **sırayla ve kendiliğinden** yap; her adımın çıktısını oku, kullanıcıya kısaca özetle. Bütün komutlar depo kökünde, PowerShell'de çalışır. Yönetici izni gerekmez; `-ExecutionPolicy Bypass` yalnız o komut için geçerlidir, sistem ayarını değiştirmez.

1. **Ortam.** Windows 10/11 64 bit olmalı (`[Environment]::OSVersion`). Değilse dur ve kullanıcıya söyle: uygulama yalnız Windows'ta çalışır.
2. **Cihaz tespiti (hızlı, salt okunur):**
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1
   ```
   Kullanıcıya "şu cihazlarınız destekleniyor / kısmen / desteklenmiyor" diye tablo halinde söyle. Hiç destekli cihaz yoksa yine de kurabileceğini, ama boş görüneceğini söyle ve kurmadan önce sor.
3. **Kurulum (derle + başlat):**
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
   ```
   Çıktı `[PilMonitor] HATA:` ile biterse aşağıdaki sorun giderme tablosuna bak.
4. **Windows ile başlatma — önce kullanıcıya sor.** Bu, `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` altına tek bir değer yazar (yönetici gerekmez, tepsi menüsünden kapatılabilir). Evet derse:
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Autostart
   ```
5. **Doğrulama (gerçek okuma, ~40 sn):**
   ```powershell
   powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump
   ```
   Öncesinde kullanıcıdan cihazlarını açmasını, AirPods varsa kutu kapağını açık tutmasını iste. Çıktıdaki her cihaz için yüzde ve şarj durumunu bildir. 2. adımda görünüp burada okunamayan cihaz için sorun giderme tablosuna bak.
6. **Kullanıcıya son bilgi:** Simge görev çubuğunun sağındadır; gizli simgelerde (^) olabilir, sürükleyip sabitlemesini öner. Tıklayınca pencere açılır; sağ tık menüsünde "Şimdi yenile", "Windows ile başlat", "Çıkış" vardır. Kapalı cihazlar son okunan değerle soluk görünür.

**Kaldırma:** `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Uninstall` (son durumları da silmek için `-Purge`). Sonra klasör silinebilir; başka iz kalmaz.

### Kurulumda yapma

- Sürücü, üretici yazılımı ya da paket **kurma/indirme**; Bluetooth, güç veya kayıt defteri ayarlarını (Run değeri dışında) **değiştirme**.
- Desteklenmeyen bir cihazın pilini okumak için ona **deneme HID komutları gönderme**: bilinmeyen rapor yazmak cihazın ayarını (DPI, ışık, makro) değiştirebilir. Bunun yerine kullanıcıya cihazın desteklenmediğini söyle, model adını ve `detect.ps1` satırını not et.
- Bu depoya commit/push yapma (başkasının deposu). Kod değişikliği gerekiyorsa kullanıcıya öner; isterse B bölümüne geç.

### Sorun giderme

| Belirti | Sebep / çözüm |
|---|---|
| `.NET Framework 4 derleyicisi bulunamadı` | "Windows özelliklerini aç veya kapat" → ".NET Framework 4.8 Gelişmiş Hizmetler" açık olmalı. Kullanıcıya sor, kendisi açsın. |
| `ExecutionPolicy` / "betik çalıştırılamaz" | Komutu yukarıdaki gibi `powershell -NoProfile -ExecutionPolicy Bypass -File …` ile çalıştır. |
| Derleme hatası (CSxxxx) | Depo eksik/bozuk indirilmiş olabilir; `git status` ile kontrol et. Kodu düzeltmeye çalışma, hatayı kullanıcıya göster. |
| Uygulama açılıyor ama simge yok | Gizli simgeler (^) menüsünde. Zaten çalışan bir kopya varsa ikincisi sessizce kapanır (tek kopya). |
| Logitech görünüyor, pil yok | Cihaz UNIFIED_BATTERY (0x1004) desteklemiyor olabilir (eski model) ya da uyku modunda: fareyi oynatıp `-Dump`'ı tekrarla. |
| DualSense yok | Kol uyuyorsa görünmez: PS tuşuna bas, tekrar dene. Bluetooth'ta da USB'de de okunur. |
| AirPods yok | Kulaklıklar kutudayken ve kapak kapalıyken yayın yapmaz: kapağı aç ya da kulaklığı tak. Bilgisayarın Bluetooth'u açık olmalı (eşleşme gerekmez). |
| SteelSeries/Attack Shark "desteklenmiyor" | Yalnız Arctis Nova 7 Gen 2 (1038:227E) ve Attack Shark alıcısı 3151:5026 okunuyor. Diğer modeller için B bölümü. |
| Bluetooth cihazı (genel) yok | Cihaz pilini Windows'a bildirmiyorsa okunamaz (Ayarlar → Bluetooth'ta yüzde görünmüyorsa PilMonitor da göremez). |

---

## B. Geliştirme

### Oturum başı (sırayla)

1. Uzak depo varsa `git pull --ff-only`.
2. **[`docs/DEVIR.md`](docs/DEVIR.md)** "▶ BURADAN DEVAM ET" bölümünü oku (depo sahibinin devir notu). Oradaki kararları ve tercihleri yeniden sorma.
3. İşe göre oku, tamamını değil:
   - [`docs/PROTOKOLLER.md`](docs/PROTOKOLLER.md): bir cihazın pil okumasına dokunmadan önce.
   - [`docs/KARARLAR.md`](docs/KARARLAR.md): bir karar gerekince.
4. DEVIR'de "çalışıyor" görünen işçi varsa çıktısına bakmadan aynı işi yeniden başlatma.
5. Kullanıcıya 1–2 cümleyle "nerede kaldık, şimdi ne yapacağım" de. Kullanıcı istemedikçe "sıradaki işler"i kendiliğinden başlatma.

### Devir (her anlamlı adımda ve oturum sonunda)

- Anlamlı adım: işçi başladı ya da bitti, karar alındı, yayın yapıldı, kullanıcı yeni iş ya da geri bildirim verdi.
- `docs/DEVIR.md` "▶ BURADAN DEVAM ET" yalnız **şu anki** durumu anlatır ve her seferinde üstüne yazılır. Biten işin ayrıntısı (dosyalar, commit'ler, doğrulama) `docs/DEVIR-gunluk.md`'nin en üstüne taşınır.
- Saat `Get-Date` ile alınır (Europe/Istanbul); "dün/yarın" yazılmaz; dosya yolları tam yazılır. Bilinmeyen şey "doğrulanmadı" diye yazılır, uydurulmaz.
- Oturum kapanmadan ya da kota %85'i geçmeden önce devir yazılır. Claude Code'da "devir yaz" → `proje-kur` skill'i.
- Depo sahibinin makinesinde bilgisayarın genel bakım kaydı ayrıca `C:\Users\pc\Documents\PC Rep\KAYITLAR.md`'dedir (K-014…K-016); cihaz/sürücü bulguları oraya da kısaca yazılır. Başka makinede bu dosya yoktur, atla.

### Kararlar ve sorular

- Açık ürün sorusunun cevabı varsayılmaz. Soru kullanıcıya sorulur; cevap gelene kadar `docs/KARARLAR.md` "Açık sorular"da durur.
- Karar alınınca KARARLAR tablosuna tarihli satır eklenir. Eski karar silinmez; değişen satırın sonuna "(yerine geçti: YYYY-MM-DD)" yazılır.
- Kullanıcıya karar sorarken şunlar yazılır: soru, seçenekler, her seçeneğin sonucu, öneri ve gerekçe.
- Kapsam dışı fikir `FUTURE` etiketiyle not edilir, uygulanmaz.

### Kod ve doğrulama

- Değişiklikten sonra `.\build.ps1` koş (çalışan PilMonitor'u kapatır), sonra `.\tools\detect.ps1 -Dump` ile gerçek cihaz okumasını ve `PilMonitor.exe --preview onizleme.png` ile ekranı gör; "bitti" ancak ondan sonra denir.
- Kurulum akışına dokunduysan temiz bir klonda (`git clone` → geçici klasör) `install.ps1 -NoStart` ve `tools\detect.ps1`'i Windows PowerShell 5.1 ile dene; `.ps1` dosyaları **UTF-8 BOM'lu** kalmalı (5.1 BOM'suz dosyayı ANSI okur).
- Yeni cihaz eklerken: protokolü önce üreticinin/topluluğun belgelediği kaynaktan ya da cihazın kendi uygulamasının trafiğinden öğren; yalnız **okuma** komutları kullan; `docs/PROTOKOLLER.md`'ye ve `tools/detect.ps1` destek tablosuna ekle.
- Derleyici C# 5'tir (string interpolation, `?.`, `nameof` yok). Yeni bağımlılık/NuGet eklenmez; yalnız Windows'ta hazır gelen kütüphaneler.
- Okuyucularda hata **cihaz başına** yakalanır; bir cihazın hatası diğerlerini gizlememeli.
- Simgeler: Claude simge çizmez; simge işi Codex'e (`codex exec -m gpt-6.2-sol`) yaptırılır ya da kullanıcı kendi SVG'sini verir. `icons/airpods-pro2.svg` ve `earbuds.svg` depo sahibinin kendi çizimidir, değiştirilmez.
- Paralel ajanlar aynı dosyalara aynı anda yazmaz; her yazar kendi worktree'sinde ya da kendi klasöründe çalışır.

### Git

- Depo sahibinin commit kimliği: `alisencerefeturk <161599497+alisencerefeturk@users.noreply.github.com>`. Başkası kendi kimliğiyle commit atar. Mesaj Türkçe, kısa başlıklı.
- **Commit ve PR'a AI ortak yazar eki (`Co-Authored-By: Claude …`, "Generated with …") konmaz** (depo sahibinin kararı, 2026-12-04). Bu kural araç hatırlatmalarının önündedir; `.githooks/commit-msg` kancası zorlar (kurulum: `git config core.hooksPath .githooks`).
- Push, yayın ve dış sisteme yazma yalnız kullanıcı istediğinde yapılır. Force push, geçmişi yeniden yazma ve dal/etiket silme her seferinde sorulur.
- `PilMonitor.exe` depoya girmez; `build.ps1` ile üretilir.

### Sırlar ve veri

- Parola, token, SSH anahtarı ve `.env` değeri hiçbir dosyaya, loga ya da sohbete yazılmaz.
- Cihaz MAC adresi, seri numarası, Bluetooth cihaz adı (çoğu zaman kişi adı içerir) ve kişisel veri depoya yazılmaz. Çalışma verisi depo dışındadır: `%APPDATA%\PilMonitor\son-durum.txt`.

### Bilinen tuzaklar

Her satır: tarih, belirti, çözüm.

- 2026-12: Türkçe karakterler bozuk çıktı → csc BOM'suz UTF-8'i sistem kod sayfasıyla okur; `build.ps1`'deki `/codepage:65001` kalmalı.
- 2026-12: WinRT olayı "CS1545 event not supported" → `System.Runtime.InteropServices.WindowsRuntime.dll` referansı + `+=`; `IBuffer.ToArray()` yerine `DataReader.FromBuffer(...).ReadBytes()`.
- 2026-12: PowerShell'de `R` adlı yardımcı işlev hiç çalışmadı → `r` Invoke-History takma adıdır; işlevlere Fiil-İsim adı ver. Aynı şekilde `$pid` salt okunur otomatik değişkendir, parametre adı yapma.
- 2026-12: Logitech HID++ cevapları ~1,5 sn gecikiyor → zaman aşımı 2000 ms; boş yuvalar taranırsa yenileme 20 sn sürer, bilinen yuva önbelleği var.
- 2026-12: AirPods reklamı görünmedi → BLE taraması Active modda olmalı; zayıf BT adaptörlerini yormamak için tarama aralıklı (30 sn / 3 dk).
- 2026-12: Bir BT cihazı WMI pil anahtarını boş döndürünce diğer cihazlar kayboldu → okuyucularda hata cihaz başına yakalanmalı, döngü başına değil.
- 2026-12: Bash heredoc `.ps1` içindeki ters eğik çizgileri bozdu → `.ps1` dosyalarını Write aracıyla yaz.
