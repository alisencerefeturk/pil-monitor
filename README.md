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

## Derleme

Ek kurulum gerekmez; Windows'ta hazır gelen .NET Framework 4 derleyicisi kullanılır.

```powershell
.\build.ps1
.\PilMonitor.exe
```

Tanı için:

```powershell
.\PilMonitor.exe --dump cikti.txt      # 35 sn dinler, okunan her şeyi yazar
.\PilMonitor.exe --preview onizleme.png # örnek verilerle pencereyi çizer
```
