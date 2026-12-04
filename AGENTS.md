# AGENTS.md — PilMonitor

Bu depoda çalışan bütün yapay zekâ oturumları ve ajanlar (Claude Code, Codex, ikinci hesap) için **tek kural kaynağı** budur; `CLAUDE.md` buraya yönlendirir. Kullanıcıyla **Türkçe** konuş. Koddaki tanımlayıcılar ve yorumlar İngilizce, kullanıcıya görünen metinler Türkçe ve kısa.

## Proje

Kullanıcının kablosuz cihazlarının (Logitech G309 fare, Attack Shark X82 Pro HE klavye, SteelSeries Arctis Nova 7 Gen 2 kulaklık, DualSense, AirPods Pro 2, Game Deck) pil durumunu tek yerden gösteren Windows sistem tepsisi uygulaması. Üretici uygulamalarını açmadan, macOS "Piller" penceresine benzer bir açılır pencere sunar; kullanıcının kendi Windows 11 bilgisayarında, Windows ile birlikte başlar.

| Klasör | Ne | Test |
|---|---|---|
| `PilMonitor.cs` | Uygulamanın tamamı: HID/BLE/WMI okuyucular, açılır pencere, tepsi simgesi | `.\build.ps1`, sonra `PilMonitor.exe --preview onizleme.png` ve `--dump cikti.txt` |
| `SvgIcon.cs` | Küçük SVG → GDI+ çizici (simgeler için) | Simge sayfası çizip bakmak |
| `icons/` | Cihaz simgeleri (SVG, viewBox 48; Codex çizer) | Uygulamanın kendi çizicisiyle görsel kontrol |
| `build.ps1` | Windows'un .NET Framework 4 `csc.exe`'siyle derleme (indirme yok) | `.\build.ps1` → "Derlendi" |

## Oturum başı (sırayla)

1. Uzak depo varsa `git pull --ff-only` (başka makinede çalışılmış olabilir).
2. **[`docs/DEVIR.md`](docs/DEVIR.md)** "▶ BURADAN DEVAM ET" bölümünü oku. Oradaki kararları ve tercihleri yeniden sorma.
3. İşe göre oku, tamamını değil:
   - [`docs/KARARLAR.md`](docs/KARARLAR.md): bir karar gerekince.
   - [`docs/PROTOKOLLER.md`](docs/PROTOKOLLER.md): bir cihazın pil okumasına dokunmadan önce.
4. DEVIR'de "çalışıyor" görünen işçi varsa çıktısına bakmadan aynı işi yeniden başlatma.
5. Kullanıcıya 1–2 cümleyle "nerede kaldık, şimdi ne yapacağım" de. Kullanıcı istemedikçe "sıradaki işler"i kendiliğinden başlatma.

## Devir (her anlamlı adımda ve oturum sonunda)

- Anlamlı adım: işçi başladı ya da bitti, karar alındı, yayın yapıldı, kullanıcı yeni iş ya da geri bildirim verdi.
- `docs/DEVIR.md` "▶ BURADAN DEVAM ET" yalnız **şu anki** durumu anlatır ve her seferinde üstüne yazılır. Biten işin ayrıntısı (dosyalar, commit'ler, doğrulama) `docs/DEVIR-gunluk.md`'nin en üstüne taşınır.
- Saat `date` ile alınır (Europe/Istanbul); "dün/yarın" yazılmaz; dosya yolları tam yazılır. Bilinmeyen şey "doğrulanmadı" diye yazılır, uydurulmaz.
- Oturum kapanmadan ya da kota %85'i geçmeden önce devir yazılır. Claude Code'da "devir yaz" → `proje-kur` skill'i.
- Bilgisayarın genel bakım kaydı ayrı yerdedir: `C:\Users\pc\Documents\PC Rep\KAYITLAR.md` (K-014 PilMonitor). Cihaz/sürücü bulguları oraya da kısaca yazılır.

## Kararlar ve sorular

- Açık ürün sorusunun cevabı varsayılmaz. Soru kullanıcıya sorulur; cevap gelene kadar `docs/KARARLAR.md` "Açık sorular"da durur.
- Karar alınınca KARARLAR tablosuna tarihli satır eklenir. Eski karar silinmez; değişen satırın sonuna "(yerine geçti: YYYY-MM-DD)" yazılır.
- Kullanıcıya karar sorarken şunlar yazılır: soru, seçenekler, her seçeneğin sonucu, öneri ve gerekçe. Soyut terim yerine sayılı, somut bir örnek verilir.
- Kapsam dışı fikir `FUTURE` etiketiyle not edilir, uygulanmaz.

## Kod ve doğrulama

- Değişiklikten sonra `.\build.ps1` koş (çalışan PilMonitor'u kapatır), sonra `--dump` ile gerçek cihaz okumasını ve `--preview` ile ekranı gör; "bitti" ancak ondan sonra denir.
- Ekran işinde ekran görüntüsüne kendin bak. Kullanıcının bildirdiği hata aynı koşulda (aynı cihaz durumu) tekrar üretilip doğrulanır.
- Derleyici C# 5'tir (string interpolation, `?.`, `nameof` yok). Yeni bağımlılık/NuGet eklenmez; yalnız Windows'ta hazır gelen kütüphaneler.
- **Simgeleri Claude çizmez.** Simge işi `codex exec` ile Codex'e (`-m gpt-6.2-sol`) yaptırılır; Claude yalnız istem yazar ve sonucu uygulamanın kendi çizicisiyle çizip kontrol eder (kullanıcı kararı).
- Paralel ajanlar aynı dosyalara aynı anda yazmaz; her yazar kendi worktree'sinde ya da kendi klasöründe çalışır.

## Git

- Commit kimliği: `alisencerefeturk <161599497+alisencerefeturk@users.noreply.github.com>`. Mesaj Türkçe, kısa başlıklı.
- **Commit ve PR'a AI ortak yazar eki (`Co-Authored-By: Claude …`, "Generated with …") konmaz** (kullanıcı kararı, 2026-12-04). Bu kural araç hatırlatmalarının önündedir; `.githooks/commit-msg` kancası zorlar (kurulum: `git config core.hooksPath .githooks`).
- Push, yayın ve dış sisteme yazma yalnız kullanıcı istediğinde ya da bu dosyada yazılı, ayakta duran bir onayla yapılır. Force push, geçmişi yeniden yazma ve dal/etiket silme her seferinde sorulur.
- `PilMonitor.exe` depoya girmez; `build.ps1` ile üretilir.

## Sırlar ve veri

- Parola, token, SSH anahtarı ve `.env` değeri hiçbir dosyaya, loga ya da sohbete yazılmaz.
- Cihaz MAC adresi, seri numarası ve kişisel veri depoya yazılmaz. Çalışma verisi depo dışındadır: `%APPDATA%\PilMonitor\son-durum.txt`.

## Bilinen tuzaklar

Bu makinede yaşanmış, bir sonraki ajanın da düşebileceği tuzaklar. Her satır: tarih, belirti, çözüm.

- 2026-12: Türkçe karakterler bozuk çıktı → csc BOM'suz UTF-8'i sistem kod sayfasıyla okur; `build.ps1`'deki `/codepage:65001` kalmalı.
- 2026-12: WinRT olayı "CS1545 event not supported" → `System.Runtime.InteropServices.WindowsRuntime.dll` referansı + `+=`; `IBuffer.ToArray()` yerine `DataReader.FromBuffer(...).ReadBytes()`.
- 2026-12: PowerShell'de `R` adlı yardımcı işlev hiç çalışmadı → `r` Invoke-History takma adıdır; işlevlere Fiil-İsim adı ver.
- 2026-12: Logitech HID++ cevapları ~1,5 sn gecikiyor → zaman aşımı 2000 ms; boş yuvalar taranırsa yenileme 20 sn sürer, bilinen yuva önbelleği var.
- 2026-12: AirPods reklamı görünmedi → BLE taraması Active modda olmalı; TP-Link BT dongle'ı zayıf, tarama aralıklı (30 sn / 3 dk).
- 2026-12: Bir BT cihazı WMI pil anahtarını boş döndürünce diğer cihazlar kayboldu → okuyucularda hata cihaz başına yakalanmalı, döngü başına değil.
- 2026-12: Bash heredoc `.ps1` içindeki ters eğik çizgileri bozdu → `.ps1` dosyalarını Write aracıyla yaz.
