# PilMonitor

Kablosuz cihazların pil durumunu tek yerden gösteren Windows 11 sistem tepsisi uygulaması. Üretici uygulamalarını (G HUB, SteelSeries GG, …) açmaya gerek kalmaz.

![Önizleme](onizleme.png)

## Desteklenen cihazlar

| Cihaz | Bağlantı | Okunan |
|---|---|---|
| Logitech G309 LIGHTSPEED | LIGHTSPEED alıcı (HID++ 2.0) | yüzde, şarj durumu, pil türü |
| Attack Shark X82 Pro HE | 2,4 GHz dongle (HID feature) | yüzde |
| SteelSeries Arctis Nova 7 Gen 2 | dongle (HID) | yüzde, şarj durumu |
| Sony DualSense | Bluetooth / USB (HID) | seviye, şarj durumu |
| AirPods Pro 2 | BLE reklamı | sol, sağ, kutu, şarj durumu |
| Diğer Bluetooth cihazlar | Windows pil özelliği (WMI) | yüzde |

Ayrıntılar: [docs/PROTOKOLLER.md](docs/PROTOKOLLER.md).

## Özellikler

- Tepsi simgesi en düşük pili halka olarak gösterir; şarjda şimşek.
- Tıklayınca macOS "Piller" tarzı açılır pencere; kapalı cihazın son okunan değeri soluk gösterilir.
- %20 altı düşük pil ve "şarj tamamlandı" bildirimleri.
- Windows ile başlat seçeneği (tepsi menüsü).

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

## Geliştirme

```powershell
.\build.ps1                               # yalnız derle
.\PilMonitor.exe --dump cikti.txt         # 35 sn dinler, okunan her şeyi yazar
.\PilMonitor.exe --preview onizleme.png   # örnek verilerle pencereyi çizer
```

Ajan kuralları ve devir notları: [AGENTS.md](AGENTS.md), [docs/](docs/).
