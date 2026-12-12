# PilMonitor

Kablosuz cihazların pil durumunu tek yerden gösteren Windows 11 sistem tepsisi uygulaması. Üretici uygulamalarını (G HUB, SteelSeries GG, …) açmaya gerek kalmaz.

![Önizleme](onizleme.png)

## Desteklenen cihazlar

**Gerçek cihazda doğrulananlar**

| Cihaz | Bağlantı | Okunan |
|---|---|---|
| Logitech kablosuz fare/klavye (ör. G309 LIGHTSPEED) | Unifying / Bolt / LIGHTSPEED alıcı | yüzde, şarj durumu, pil türü |
| SteelSeries Arctis Nova 7 Gen 2 | kablosuz alıcı | yüzde, şarj durumu |
| Sony DualSense | Bluetooth / USB | seviye, şarj durumu |
| AirPods (Pro 2 doğrulandı; diğer modeller tanınır) | Bluetooth yayını | sol, sağ, kutu, şarj durumu |
| Attack Shark X82 Pro HE | 2,4 GHz alıcı | yüzde |
| Pilini Windows'a bildiren her Bluetooth cihazı (kulaklık, klavye, fare, kalem…) | Bluetooth | yüzde |

**Herkese açık protokol belgelerinden eklenenler (henüz test edilmedi; deneyen olursa geri bildirim çok değerli)**

| Grup | Modeller |
|---|---|
| Oyun kolları | Xbox (Kablosuz Adaptör / Bluetooth), DualShock 4, DualSense Edge, Switch Pro / Joy-Con (yalnız Steam/BetterJoy tam moddayken) |
| Kulaklıklar | SteelSeries Arctis 1 / 7 / 7X / 7P / 7+ / 9 / Pro Wireless, Nova 3 / 4 / 5, Nova 7 ailesi, Nova Pro Wireless · HyperX Cloud II Wireless, Cloud Alpha Wireless · Logitech G533 / G535 / G633 / G635 / G733 / G933 / G935 / G Pro X · Corsair Void ailesi, HS70, Virtuoso XT / SE |
| Fareler ve klavyeler | Razer (Viper, DeathAdder, Basilisk, Naga, Cobra, Orochi V2, BlackWidow / DeathStalker HyperSpeed…) · SteelSeries Aerox 3 / 5 / 9, Prime Wireless, Rival 3 Wireless · eski Logitech pil özellikleri |

Ayrıntılar ve kaynaklar: [docs/PROTOKOLLER.md](docs/PROTOKOLLER.md). Hepsi yalnız okuma sorgusu kullanır; cihaz ayarlarına dokunulmaz.

## Özellikler

- Tepsi simgesi en düşük pili halka olarak gösterir; şarjda şimşek.
- Anlık güncelleme: kablo takılınca / cihaz bağlanınca, Logitech pil bildiriminde ve AirPods yayınında hemen yenilenir; boşta yük yok denecek kadar az (dakikada birkaç on ms CPU).
- Tıklayınca macOS "Piller" tarzı açılır pencere; kapalı cihazın son okunan değeri soluk gösterilir.
- %20 altı düşük pil ve "şarj tamamlandı" bildirimleri.
- Windows ile başlat seçeneği (tepsi menüsü).
- İkinci ekran: Windows tepsi simgelerini yalnız ana ekranda gösterir. Tepsi menüsü → **Görev çubuğunda simge** → istediğiniz ekranı seçin; simge o ekranın görev çubuğuna, saatin soluna yerleşir (sürükleyerek yeri değişir). Pencere her ekranın ölçeğinde keskin açılır.
- Güncelleme: uygulama 6 saatte bir GitHub'daki `surum.txt`'ye bakar; yeni sürüm varsa tepside ve pencerenin altında **Güncelle** çıkar. Tıklayınca kaynak kod indirilir, bu bilgisayarda derlenir ve uygulama yeniden başlar (derleme başarısızsa eski sürüm kalır). Git klonunda `git pull` kullanılır. Komut satırından: `PilMonitor.exe --update`.

## Kurulum

Windows 10/11 (64 bit) yeterli. Yönetici izni, indirme ya da ek program gerekmez; uygulama Windows'la gelen .NET Framework 4 derleyicisiyle yerelde derlenir.

**Yapay zekâ ajanıyla (önerilen):** Depoyu klonlayın, klasörü Claude Code / Codex / Cursor / Copilot / Gemini gibi bir ajanda açın ve **"bunu kur"** deyin. Ajan [AGENTS.md](AGENTS.md)'deki adımları uygular: cihazlarınızı tanır, derler, başlatır, Windows ile başlatmak için size sorar ve pil okumasını doğrular.

**Elle:**

```powershell
git clone https://github.com/alisencerefeturk/pil-monitor.git
cd pil-monitor
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1             # hangi cihazlarınız destekleniyor
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Autostart       # derle, başlat, Windows ile başlat
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\detect.ps1 -Dump       # gerçek pil okuması (~40 sn)
```

Kaldırma: `powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -Uninstall -Purge`, ardından klasörü silin.

> Bu sürümden önce kurduysanız güncelleme düğmesi sizde yok: bir kez elle güncelleyin (klasörde `git pull`, sonra `install.ps1`). Sonrakiler düğmeyle gelir.

## Geliştirme

```powershell
.\build.ps1                               # yalnız derle
.\PilMonitor.exe --dump cikti.txt         # 35 sn dinler, okunan her şeyi ve kaynak başı süreleri yazar
.\PilMonitor.exe --trace olaylar.txt      # normal çalışır; takma/çıkarma, cihaz olayları ve yenilemeleri günlüğe yazar
.\PilMonitor.exe --preview onizleme.png   # örnek verilerle pencereyi çizer
```

Ajan kuralları ve devir notları: [AGENTS.md](AGENTS.md), [docs/](docs/).

## Lisans

[MIT](LICENSE): özgürce kullanabilir, değiştirebilir ve paylaşabilirsiniz; telif satırını koruyun. Yazılım "olduğu gibi" verilir, garanti yoktur.

Apple, AirPods, Logitech, SteelSeries, Sony, DualSense ve diğer marka adları sahiplerinindir; bu proje onlarla bağlantılı değildir.
