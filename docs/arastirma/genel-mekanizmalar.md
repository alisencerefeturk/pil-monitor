# Genel (OS düzeyi) pil mekanizmaları ve oyun dışı çevre birimleri

Araştırma tarihi: 2026-12-12. Kapsam: model başına kod yazmadan en çok cihazı kapsayan yollar.
Güven etiketleri: **[yüksek]** = kaynak kodu/resmî belge ya da bu makinede doğrulandı; **[orta]** = birden çok ikincil kaynak ya da güçlü çıkarım; **[düşük]** = tek kaynak / doğrulanmadı.
"Bu makinede doğrulandı" = 2026-12-12'de depo sahibinin Windows 11 (26300) makinesinde salt okuma betikleriyle (geçici betikler, depoda yok) denendi.

---

## 0. Kısa sonuç

| Sıra | Mekanizma | Ne kazandırır | Risk | Güven |
|---|---|---|---|---|
| 1 | (Var) `WinBattery`: PnP `{104EA319-…} 2` | Windows'un zaten okuduğu bütün BLE (BAS) ve HFP pilleri | Yok | yüksek |
| 2 | Tanımlayıcıya dayalı **genel HID pil tarayıcı** (0x06:0x20, 0x85:0x65/0x66, 0x0D:0x3B) | USB/klasik BT/2.4 GHz cihazlarda Windows'un hiç göstermediği pil; Apple Magic USB kabloyla; bilinmeyen "generic" cihazlar | Düşük (yalnız GET_REPORT; tanımlayıcı taraması I/O yapmaz) | orta |
| 3 | WinRT **GATT Battery Service** okuma/abonelik | BLE pilinin taze değeri ve anlık güncelleme, birden çok BAS örneği (bölünmüş klavye vb.) | Düşük (standart okuma; radyo trafiği) | yüksek (erişim), orta (fayda) |
| 4 | Pil sınıfı (`Windows.Devices.Power.Battery` / `IOCTL_BATTERY_*`) | Yalnız HID UPS (hidbatt) ve sistem pilleri | Düşük; dizüstü pilini ayıklamak gerekir | orta |
| — | Üreticiye özel (Microsoft 2.4 GHz, Dell/HP/Lenovo alıcıları, Wacom) | Belgelenmiş açık protokol yok | Yüksek (deneme komutu gerekir) | düşük |

Bu makinede: `hidbat-scan.ps1` bütün HID koleksiyonlarında 0x06:0x20 / 0x84 / 0x85 / 0x0D:0x3B kullanımı **bulmadı** (Logitech G309 alıcısı, DualSense, Attack Shark, Arctis …). Yani 2. madde bu makinede yeni cihaz getirmez; kazancı başka kullanıcılar içindir.

---

## 1. Genel HID pil kullanımı

### 1.1 Hangi kullanımlar (usage) **[yüksek]**

Linux `drivers/hid/hid-input.c` (`hidinput_configure_usage`, `report_features`) şunları pil olarak kaydeder:

| Sayfa:Kullanım | Ad | Linux nasıl okur | Ölçek |
|---|---|---|---|
| 0x06:0x20 | Generic Device Controls / Battery Strength (`HID_DC_BATTERYSTRENGTH`) | Girdi raporunda gelirse olay; **özellik raporunda** tanımlıysa `report_features` ayrıca bir pil kaydeder (feature ile sorgu) | LogicalMin..Max → 0..100 |
| 0x0D:0x3B | Digitizer / Battery Strength (kalem) | Girdi raporu; kalemde (`physical == HID_DG_STYLUS`) **sorgu yapılmaz**, cihazın kendi göndermesi beklenir | LogicalMin..Max; değer 0 ise yok sayılır |
| 0x85:0x65 | Battery System / AbsoluteStateOfCharge | Girdi raporu, `is_percentage = true` | Doğrudan 0..100 |
| 0x85:0x44 | Battery System / Charging | Girdi raporu, şarj durumu bayrağı | 0/1 |

Diğer ilgili 0x85 kullanımları (HID Usage Tables "Battery System" sayfası; NUT/UPS sürücülerinde kullanılır) **[orta]**: 0x2C CapacityMode (2 = yüzde), 0x45 Discharging, 0x64 RelativeStateOfCharge, 0x66 RemainingCapacity, 0x67 FullChargeCapacity, 0x83 DesignCapacity, 0xD0 ACPresent, 0xD1 BatteryPresent. RemainingCapacity tek başına yüzde değildir; CapacityMode=2 değilse FullChargeCapacity'ye bölünmeli. 0x84 (Power Device) sayfası: 0x04 UPS, 0x12 Battery … — Windows 0x84:0x04 koleksiyonunu UPS pili olarak açar (bkz. 4).

Linux sorgusu (`hidinput_query_battery_capacity`): `hid_hw_raw_request(report_id, …, report_type, HID_REQ_GET_REPORT)` — yani özellik için GET_REPORT(Feature), girdi için GET_REPORT(Input). Ölçek: `min < max` ve değer aralıktaysa `(v-min)*100/(max-min)`. Olay yolunda aralık dışı değer atılır, 30 sn hız sınırı vardır.

2026-07 düzeltmesi (lkml "HID: input: read battery capacity from its actual report offset"): eski kod kapasiteyi hep `buf[1]`'den okuyordu; Apple Magic Trackpad 2'de önce bayrak baytı (0x03 = present|charging) geldiği için "%3" çıkıyordu. **Windows'ta `HidP_GetUsageValue` alan ofsetini tanımlayıcıdan kendisi bulduğu için bu tuzak yok** — bayt ofseti elle hesaplamayın.

### 1.2 Linux pil tuhaflık listesi (quirk) — tuzaklar **[yüksek]**

`hid_battery_quirks[]` (hid-input.c, güncel master):
- `PERCENT|FEATURE`: Apple Alüminyum kablosuz klavyeler 2009/2011 (BT, 05AC:0239/023A/0255/0256, 022C) — pil özellik raporunda ve doğrudan yüzde.
- `IGNORE`: Apple Magic Trackpad 1 BT (05AC:030E), Elecom BM084 BT fare (056E:0061), Symbol tarayıcı, ASUS T100CHI klavye, Logitech diNovo Edge klavye, Surface Pro 12" Elan dokunmatik — sahte/anlamsız pil bildiriyor.
- `AVOID_QUERY`: XP-Pen Deco L / Deco Pro MW / SW (28BD:0935/0934/0933) — dongle eşleşirken sorgu rastgele yüzde döndürüyor; Magic Trackpad 2 USB-C BT (004C:0324); Elan Chromebook.
- `DYNAMIC`: bütün Elan I2C/USB dokunmatik ekranlar — "pil yok" bildiriyorlar; ancak gerçek veri gelince var say.

Çıkarılacak ders: (a) dokunmatik ekran/kalem koleksiyonlarını sorgulama; (b) ilk okumada 0 ya da aralık dışı değer → "bilinmiyor" say; (c) bir kara liste VID:PID tablosu tut; (d) sorguyu seyrek yap (Linux Apple/Magic için 60 sn).

### 1.3 Windows'ta nasıl okunur (P/Invoke, C# 5) **[yüksek: API'ler; orta: davranış]**

Akış (I/O yapmadan önce yalnız tanımlayıcı taranır):
1. Mevcut `Hid.Enumerate()` → her koleksiyon için `CreateFile(path, 0, FILE_SHARE_READ|WRITE, …, OPEN_EXISTING, 0)` (**sıfır erişim**: fare/klavye gibi Windows'un özel açtığı koleksiyonlarda da çalışır).
2. `HidD_GetPreparsedData` → `HidP_GetCaps` → `NumberFeatureValueCaps`/`NumberInputValueCaps` > 0 ise `HidP_GetValueCaps(HidP_Feature|HidP_Input, …)`; aranan kullanımlar için `HidP_GetSpecificValueCaps` de kullanılabilir.
3. Eşleşen her `HIDP_VALUE_CAPS` için `ReportID`, `LogicalMin/Max`, `BitSize`, `LinkCollection` sakla.
4. Okuma:
   - Feature: `buf = new byte[caps.FeatureReportByteLength]; buf[0] = ReportID; HidD_GetFeature(h, buf, buf.Length)`.
   - Input: `buf = new byte[caps.InputReportByteLength]; buf[0] = ReportID; HidD_GetInputReport(h, buf, buf.Length)` (GET_REPORT(Input) — Linux'taki sorgunun karşılığı).
   - Sonra `HidP_GetUsageValue(type, page, linkCollection, usage, out val, pp, buf, buf.Length)`; `HIDP_STATUS_SUCCESS = 0x00110000`.
   - Paylaşımlı (shared) koleksiyonda ayrıca pasif dinleme yapılabilir (mevcut `HidListeners` gibi); 1-bit "Charging" alanları Windows ayrıştırıcısında **düğme** olarak görünür → `HidP_GetButtonCaps` / `HidP_GetUsages` ile oku **[orta]**.
5. Ölçek: `LogicalMax < LogicalMin` ise tanımlayıcı işaretsiz bir aralığı işaretli kodlamıştır (bu makinede görüldü: 26CE:01A2 koleksiyonunda 8 bitlik alan `logical=0..-1`). `max = (1<<BitSize)-1` ile düzelt. Sonra `(v-min)*100/(max-min)`; 0x85:0x65 için ölçeksiz yüzde.

P/Invoke imzaları (hid.dll, Windows'la gelir):

```csharp
// HIDP_REPORT_TYPE: 0 = Input, 1 = Output, 2 = Feature
[StructLayout(LayoutKind.Sequential, Size = 72)]
struct HIDP_VALUE_CAPS {
    public ushort UsagePage; public byte ReportID; public byte IsAlias;
    public ushort BitField, LinkCollection, LinkUsage, LinkUsagePage;
    public byte IsRange, IsStringRange, IsDesignatorRange, IsAbsolute, HasNull, Reserved;
    public ushort BitSize, ReportCount;
    public ushort R0, R1, R2, R3, R4;            // Reserved2[5]
    public uint UnitsExp, Units;
    public int LogicalMin, LogicalMax, PhysicalMin, PhysicalMax;
    public ushort UsageMin, UsageMax;            // NotRange: Usage, Reserved1
    public ushort StringMin, StringMax, DesignatorMin, DesignatorMax, DataIndexMin, DataIndexMax;
}
[StructLayout(LayoutKind.Sequential, Size = 72)]
struct HIDP_BUTTON_CAPS {
    public ushort UsagePage; public byte ReportID; public byte IsAlias;
    public ushort BitField, LinkCollection, LinkUsage, LinkUsagePage;
    public byte IsRange, IsStringRange, IsDesignatorRange, IsAbsolute;
    public ushort ReportCount, Reserved2;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 9)] public uint[] Reserved;
    public ushort UsageMin, UsageMax, StringMin, StringMax, DesignatorMin, DesignatorMax, DataIndexMin, DataIndexMax;
}
[DllImport("hid.dll")] static extern int HidP_GetValueCaps(int reportType, [Out] HIDP_VALUE_CAPS[] caps, ref ushort len, IntPtr pp);
[DllImport("hid.dll")] static extern int HidP_GetSpecificValueCaps(int reportType, ushort usagePage, ushort linkCollection, ushort usage, [Out] HIDP_VALUE_CAPS[] caps, ref ushort len, IntPtr pp);
[DllImport("hid.dll")] static extern int HidP_GetButtonCaps(int reportType, [Out] HIDP_BUTTON_CAPS[] caps, ref ushort len, IntPtr pp);
[DllImport("hid.dll")] static extern int HidP_GetUsageValue(int reportType, ushort usagePage, ushort linkCollection, ushort usage, out uint value, IntPtr pp, byte[] report, int reportLen);
[DllImport("hid.dll")] static extern int HidP_GetUsages(int reportType, ushort usagePage, ushort linkCollection, [Out] ushort[] usages, ref int len, IntPtr pp, byte[] report, int reportLen);
[DllImport("hid.dll", SetLastError = true)] static extern bool HidD_GetInputReport(SafeFileHandle h, byte[] buf, int len);
// HidD_GetFeature zaten Hid sınıfında var.
```

Mevcut `HIDP_CAPS` yapısındaki `a..j` alanları sırasıyla: NumberLinkCollectionNodes, NumberInputButtonCaps, **NumberInputValueCaps (c)**, NumberInputDataIndices, NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices, NumberFeatureButtonCaps, **NumberFeatureValueCaps (i)**, NumberFeatureDataIndices. Yukarıdaki yapı boyutları (72 bayt) `hidbat-scan.ps1` ile bu makinede çalıştırıldı ve doğru alanları döndürdü (X ekseni kontrolü).

### 1.4 Erişim ve güvenlik

- Windows'un sistem için **özel (exclusive)** açtığı koleksiyonlar: fare 0x01:0x01–02, klavye 0x01:0x06–07, kalem 0x0D:0x01/02, dokunmatik ekran 0x0D:0x04, PTP 0x0D:0x05. UPS 0x84:0x04, oyun kolu, tüketici kontrolleri paylaşımlı. (Microsoft Learn "Top-level collections opened by Windows for system use") **[yüksek]**
- Özel koleksiyonlar okuma/yazma ile açılamaz ama **sıfır erişimle açılıp özellik raporu alınabilir**: hidapi `windows/hid.c` yorumu — "System devices, such as keyboards and mice, cannot be opened in read-write mode … However, feature reports can still be sent and received." **[yüksek]**. Aynı tutamaçla `HidD_GetInputReport`'un çalışıp çalışmadığı **doğrulanmadı** (IOCTL erişim maskesi FILE_ANY_ACCESS olduğundan muhtemel; [düşük]). Özel koleksiyonda girdi raporu **dinlenemez** (ReadFile için okuma erişimi gerekir).
- GET_REPORT (Feature/Input) HID tanımında bir okuma isteğidir; durum değiştirmez. Risk yalnız üreticinin "özellik raporunu komut gibi kullandığı" vendor sayfalarında olur → **yalnız standart pil kullanımı tanımlanmış raporları** sorgula, vendor sayfası (0xFF00+) raporlarını değil. [orta]
- `HidD_GetFeature/GetInputReport` eşzamanlıdır; BT klasik cihaz uyurken birkaç saniye bloke olabilir → mevcut paralel kaynak modelinde kendi kaynağında çalıştır, cihaz başına try/catch. [orta]
- Kalem/dokunmatik koleksiyonlarında (0x0D sayfası) sorgu yapma: Linux da yapmıyor (kalem yokken anlamsız). [yüksek]

### 1.5 Hangi gerçek cihazlar bu yoldan pil verir

- **Apple Magic Keyboard (2015/2021/2024, USB kabloyla)**: pil, **vendor koleksiyonu 0xFF00:0x0B** içinde 0x84/0x85 kullanımlarıyla tanımlı (Linux `hid-apple.c` `apple_report_fixup`: 83 baytlık tanımlayıcıda `rdesc[46]==0x84 && rdesc[58]==0x85` ise koleksiyonu Klavye yapar; `APPLE_RDESC_BATTERY` yalnız USB kimliklerinde). Linux 60 sn'de bir GET_REPORT ile sorgular. Windows'ta bu koleksiyon 0xFF00:0x0B olarak ayrı ve **paylaşımlı** görünmeli → genel tarayıcı bulur. [orta — Apple donanımında denenmedi]
- **Apple Magic Mouse 2 / Trackpad 2 (USB)**: aynı vendor-koleksiyon düzeni (`hid-magicmouse.c` `report_fixup`, aynı 0x84/0x85 kontrolü). 2026-07 yamaları: pil **girdi raporu 0x90**, düzen `[90 03 64]` = rapor kimliği, bayrak (0x03 present|charging), AbsoluteStateOfCharge; Trackpad 2'de ayrıca rapor 0x9B. 2. nesil cihazlar pili kendiliğinden göndermez → GET_REPORT(Input 0x90) gerekir. [orta]
- **Apple cihazları Bluetooth'ta**: Linux 2026-07 yaması (Alec Hall, "HID: magicmouse: report battery over Bluetooth"): Magic Mouse 2 / Trackpad 2 / Magic Keyboard 2021 BT'de de GET_REPORT 0x90'a cevap veriyor; Trackpad 2 yalnız şarjdayken kendiliğinden gönderiyor. Windows'ta BT tanımlayıcısında pil koleksiyonunun özel (klavye/fare) mi paylaşımlı mı olduğu **doğrulanmadı** [düşük]. Windows'un kendi Ayarlar'ı Apple Magic cihazlarında pil göstermez (klasik BT HID; BAS değil) [orta].
- **Apple Alüminyum kablosuz klavye (2009/2011)**: BT, pil özellik raporunda yüzde. [yüksek: Linux quirk]
- **Genel BT klasik klavye/fareler, bazı 2.4 GHz alıcılar**: bazıları 0x06:0x20 tanımlar; liste yok, tanımlayıcı taramasıyla bulunur. Elecom BM084 gibi sahte değer verenler var. [düşük]
- **XP-Pen Deco LW / Deco Pro MW/SW, Elan dokunmatik**: Linux'ta pil var ama sorgu güvenilmez; Windows'ta koleksiyon özel (kalem) → pasif dinlenemez. Kapsam dışı bırak. [orta]
- **USI/AES kalemler (0x0D:0x3B)**: pil dokunmatik ekran girdi raporunda, yalnız kalem yakınken; koleksiyon Windows'a özel. Uygulamadan okunamaz. [orta]

---

## 2. Windows'un Bluetooth pil özelliği ve GATT

### 2.1 PnP özelliği `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2` **[yüksek — bu makinede doğrulandı]**

- Tür `Byte` (0..100). Bu makinede:
  - **BLE HID (HOGP) cihaz** "Game Deck": değer **`BTHLE\DEV_<adres>` cihaz düğümünde** (69). Aynı cihazın `BTHLEDevice\{0000180F-…}` (Battery Service) düğümünde pil değeri yok; o düğümün sürücüsü `UmPass` (genel GATT hizmeti), `{00001812}` HID hizmet düğümü HIDClass.
  - **Klasik BT hoparlör**: değer `{0000111E}` Hands-Free AG düğümünde (mevcut kodun yaptığı gibi).
  - **Klasik BT HID (DualSense BT)**: hiçbir düğümde değer yok — Windows klasik HID pil kullanımlarını okumaz.
- **Bayat değer**: Game Deck **bağlı değilken** de 69 duruyordu → bağlı bayrağı (`{83DA6326-…} 15`) kontrolü şart (mevcut kod yapıyor).
- Windows, BLE cihazlarda BAS'ı bağlantıda okuyor; değişiklik bildirimine **abone olmadığı** iddia ediliyor (BleBatterySubscribe README: "Windows doesn't ask BLE devices to notify it when their battery levels change") → Ayarlar'daki değer güncellenmeyebilir. [orta — tek kaynak]
- Sonuç: LE HID cihazların (Surface/Microsoft BT fareler, Logitech BT/MX, ZMK/QMK BLE klavyeler, BLE oyun kolları, Surface kalemleri BT eşleşmişken) pili **zaten mevcut WinBattery yolundan** gelir; bunun için ek kod gerekmez. [orta: cihaz bazında; yüksek: mekanizma]

### 2.2 WinRT GATT Battery Service okuma **[yüksek — bu makinede doğrulandı]**

Bu makinede, eşleşmiş HOGP cihazda (Game Deck, bağlantısız):
- `GetGattServicesForUuidAsync(GattServiceUuids.Battery, Cached)` → Success, 1 hizmet; `DeviceAccessInformation.CurrentStatus = Allowed`.
- BatteryLevel (0x2A19) özelliği: `Read, Notify`; önbellekten okuma Success; önbelleksiz okuma `Unreachable` (cihaz kapalı).
- **HID hizmeti 0x1812**: hizmet nesnesi döner ama `GetCharacteristicsAsync` → **AccessDenied**, `DeviceAccessInformation = DeniedBySystem`. Yani Windows HID hizmetini saklar, **Battery Service'i saklamaz**. (Nordic DevZone ve Microsoft "Bluetooth device capabilities" belgesi 0x1812'nin uygulamalara kapalı olduğunu söylüyor.)
- BleBatterySubscribe (MIT, .NET) aynı yolu kullanır: `BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(Connected)` → `DeviceInformation.CreateWatcher` → `BluetoothLEDevice.FromIdAsync` → `GetGattServicesForUuidAsync(GattServiceUuids.Battery)` → BatteryLevel için CCCD Notify yazımı.

C# 5 / .NET 4 + Windows.winmd ile (PilMonitor'da AirPods için zaten WinRT var):
```
selector  = BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected)
           (ya da GetDeviceSelectorFromPairingState(true) + ConnectionStatus kontrolü)
dev       = await BluetoothLEDevice.FromIdAsync(id)
svcs      = await dev.GetGattServicesForUuidAsync(GattServiceUuids.Battery, BluetoothCacheMode.Uncached)  // 0x180F
chars     = await svc.GetCharacteristicsForUuidAsync(GattCharacteristicUuids.BatteryLevel, BluetoothCacheMode.Uncached) // 0x2A19
r         = await ch.ReadValueAsync(BluetoothCacheMode.Uncached)  // r.Status == Success → DataReader.FromBuffer(r.Value).ReadByte()
abonelik  = ch.WriteClientCharacteristicConfigurationDescriptorAsync(GattClientCharacteristicConfigurationDescriptorValue.Notify) + ValueChanged
```
Tuzaklar:
- CCCD yazmak bir **yazma** işlemidir (yalnız abonelik tanımlayıcısı, cihaz ayarı değil); standart ve zararsız ama proje kuralı "yalnız okuma" diyorsa okuma + periyodik yoklama ile yetin. [kural kararı]
- Önbelleksiz okuma radyo trafiği yaratır ve cihaz yoksa ~saniyeler sürer; yalnız `ConnectionStatus == Connected` cihazlarda ve seyrek (≥60 sn) yap.
- Bir cihazda **birden çok BAS örneği** olabilir (BAS spesifikasyonu çoklu örneğe izin verir; ZMK bölünmüş klavyeler yan yarımın pilini ikinci BAS olarak "proxy" edebilir — [orta]); örnekleri `Characteristic User Description` (0x2901) tanımlayıcısıyla ayırmak gerekir. Windows Ayarlar yalnız birini gösterir [düşük].
- BAS 1.1 "Battery Level Status" (0x2BED) şarj bayrağı taşır; neredeyse hiçbir cihaz uygulamıyor [düşük].
- PowerShell'de `DataReader.FromBuffer` IBuffer dönüştürme hatası verdi; C# derlemesinde sorun beklenmez (AGENTS "bilinen tuzaklar" zaten `DataReader` öneriyor).
- GATT nesnelerini `Dispose` et; açık `GattDeviceService` bağlantıyı canlı tutabilir. [orta]

Değer: Windows zaten aynı BAS değerini PnP özelliğine yazıyor; GATT okumasının kazancı **tazelik/anlık güncelleme** ve çoklu BAS. Yeni cihaz türü getirmez.

---

## 3. Pil sınıfı: `Windows.Devices.Power.Battery` ve `IOCTL_BATTERY_*`

- `Battery.GetDeviceSelector()` bu makinede şu AQS'yi döndürdü **[yüksek]**:
  `System.Devices.InterfaceClassGuid:="{72631E54-78A4-11D0-BCF7-00AA00B7B32A}" AND System.Devices.InterfaceEnabled:=…True`
  = `GUID_DEVICE_BATTERY` arayüzü. Yani yalnız **pil sınıfı sürücüsüne (battc + miniclass) bağlı** cihazları listeler: ACPI sistem pili (CmBatt), HID UPS (`hidbatt.sys`), üretici pil miniclass sürücüleri. Bu masaüstünde hiç yok.
- `hidbatt.sys`: Microsoft "HID battery miniport … supported for USB-attached UPS devices, not used for system batteries". 0x84:0x04 (UPS) koleksiyonunu paylaşımlı açar. [yüksek]
- Bluetooth/HID fare-klavye pilleri bu sınıfta **görünmez**; Windows onları PnP özelliğiyle verir. [orta — Microsoft belgelerinde çevre birimi için pil sınıfı bahsi yok; bu makinede LE cihazın pil sınıfı düğümü yok]
- Okuma (WinRT): `Battery.FromIdAsync(id)` → `GetReport()` → `RemainingCapacityInMilliwattHours`, `FullChargeCapacityInMilliwattHours`, `Status` (Charging/Discharging/Idle/NotPresent). Yüzde = kalan/tam.
- Okuma (Win32): `SetupDiGetClassDevs(GUID_DEVICE_BATTERY, DIGCF_PRESENT|DIGCF_DEVICEINTERFACE)` → `CreateFile(GENERIC_READ)` → `DeviceIoControl`:
  - `IOCTL_BATTERY_QUERY_TAG` = 0x294040, `IOCTL_BATTERY_QUERY_INFORMATION` = 0x294044 (`BatteryInformation` → `Capabilities`, `FullChargedCapacity`; `BATTERY_CAPACITY_RELATIVE` = 0x40000000 ise birim yüzde), `IOCTL_BATTERY_QUERY_STATUS` = 0x29404C (`BATTERY_STATUS { ULONG PowerState; ULONG Capacity; ULONG Voltage; LONG Rate; }`, PowerState: 1 online, 2 discharging, 4 charging, 8 critical). Kodlar `CTL_CODE(FILE_DEVICE_BATTERY=0x29, 0x10/0x11/0x13, METHOD_BUFFERED, FILE_READ_ACCESS)`'ten hesaplandı [orta — başlık dosyasıyla karşılaştırılmadı].
- En kolay yol WMI `Win32_Battery` (EstimatedChargeRemaining) ama dizüstü dahili pilini de verir; UPS'i ayırmak için WinRT `DeviceInformation` → üst cihaz `HID\…` / `USB\VID_…` kontrolü gerekir.
- Tuzak: hidbatt'ın bazı UPS'lerde alanları eksik okuduğu bildirilmiş (OSR forumu). [düşük]
- Kapsam: APC/CyberPower/Eaton USB UPS'ler. PilMonitor'un hedef kitlesi için düşük öncelik.

---

## 4. Oyun dışı çevre birimleri — cihaz tablosu

| Cihaz | Bağlantı | Kimlik (VID:PID) | Pil yolu | Ek kod gerekir mi | Güven |
|---|---|---|---|---|---|
| Apple Magic Keyboard 2015/2021/2024 (+Touch ID, +sayısal) | USB kablo | 05AC:0267, 026C, 029C, 029A, 029F, 0320, 0321, 0322 | Vendor koleksiyonu 0xFF00:0x0B, 0x85:0x65, GET_REPORT | Evet: genel HID tarayıcı (madde 1) | orta |
| aynı klavyeler | Bluetooth (klasik) | 004C:aynı PID'ler | GET_REPORT 0x90 (Linux 2026-07 yaması); Windows'ta koleksiyonun erişilebilirliği bilinmiyor | Genel tarayıcı + donanım testi | düşük |
| Apple Magic Mouse 2 (Lightning / USB-C) | USB kablo / BT | 05AC/004C:0269, 0323 | Girdi raporu 0x90 `[id, bayrak, yüzde]`; USB'de vendor koleksiyonu | Genel tarayıcı; BT doğrulanmadı | orta (USB) / düşük (BT) |
| Apple Magic Trackpad 2 (Lightning / USB-C) | USB / BT | 0265, 0324 | 0x90 ve 0x9B raporları, AbsoluteStateOfCharge 2. bayt | Aynı | orta / düşük |
| Apple Magic Mouse 1 / Trackpad 1 | BT | 030D, 030E | Pili kendiliğinden gönderir; Trackpad 1'de Linux pil yok sayar | — | düşük |
| Apple Alüminyum kablosuz klavye 2009/2011 | BT | 05AC:0239/023A/023B/0255/0256/0257, 022C/022D/022E | Özellik raporu, yüzde | Genel tarayıcı | orta |
| Microsoft Surface Arc / Precision / Mobile mouse, Surface Keyboard, Designer Compact, Bluetooth Ergonomic, Modern Mobile | BLE | — | BAS → Windows PnP özelliği | Hayır (mevcut WinBattery) | orta |
| Surface Pen / Slim Pen (eşleşmiş) | BLE | — | Windows Ayarlar'da yüzde (Microsoft destek sayfası) → PnP özelliği | Hayır | orta |
| USI/AES kalemler (eşleşmemiş) | Dokunmatik ekran | — | 0x0D:0x3B özel koleksiyonda | Okunamaz | orta |
| Microsoft 2.4 GHz masaüstü setleri (Wireless Desktop, Sculpt) | Alıcı 045E:… | — | Mouse and Keyboard Center gösteriyor; protokol belgelenmemiş | Kapsam dışı | düşük |
| Logitech BLE (MX, K380, Pebble) | BLE | — | BAS → PnP özelliği; ayrıca HID++ (başka ajanın kapsamı) | Hayır | orta |
| ZMK/QMK/Keychron BLE klavyeler | BLE | — | BAS → PnP; bölünmüşlerde ikinci BAS GATT'tan | Çoklu BAS için GATT | orta |
| Dell Universal Pairing / Premier (KM7321W, MS5320W, WK717) | Dell alıcısı 413C:… | — | Yalnız Dell Peripheral Manager / Universal Receiver Control Panel; açık protokol bulunamadı | Kapsam dışı | düşük |
| Lenovo / HP 2.4 GHz | Alıcı | — | Açık protokol bulunamadı; BT modlu olanlar BAS ile PnP'den | BT modu: hayır | düşük |
| Wacom kablosuz Intuos / Intuos Pro | BT / kit | 056A:… | Wacom vendor raporları (Linux wacom.ko), Windows'ta Wacom sürücüsü cihazı tutar | Kapsam dışı | düşük |
| XP-Pen Deco LW / Pro MW / SW | 2.4 GHz alıcı | 28BD:0935/0934/0933 | Linux'ta pil, ama sorgu güvenilmez; kalem koleksiyonu özel | Kapsam dışı | orta |
| Elecom BM084 | BT | 056E:0061 | Sahte pil — kara liste | Kara liste | yüksek |
| USB UPS (APC, CyberPower, Eaton) | USB HID | — | 0x84:0x04 → hidbatt → pil sınıfı | İsteğe bağlı (madde 3) | yüksek |

---

## 5. Öneri: önce ne yapılmalı (en çok kapsama / en az risk)

1. **Hiçbir şey kırmadan mevcut yolu koru** (WinBattery). BLE HID'lerin büyük çoğunluğu (Microsoft, Logitech BLE, klavyeler, kalemler) zaten buradan geliyor; bayat değer için bağlı bayrağı kontrolü zaten var.
2. **Genel HID pil tarayıcı (yeni kaynak, ör. `"hidbat"`)**:
   - Önce yalnız tanımlayıcı tara (I/O yok, `tools/detect.ps1 -All` çıktısında "genel pil kullanımı var" diye gösterilebilir).
   - Okuma sırası: Feature 0x06:0x20 → `HidD_GetFeature`; Input 0x85:0x65 / 0x06:0x20 paylaşımlı koleksiyonda → önce pasif dinleme, yoksa `HidD_GetInputReport`; 0x0D sayfası ve dokunmatik/kalem koleksiyonları **hariç**; vendor sayfası raporları hariç.
   - Kara liste (Linux IGNORE/AVOID_QUERY tablosu), ≥60 sn aralık, aralık dışı/0 değeri "bilinmiyor" say, `LogicalMax<LogicalMin` düzeltmesi, `HidP_GetUsageValue` ile ofset bağımsız okuma.
   - Diğer okuyucuların sahiplendiği VID:PID'leri (Logitech, SteelSeries …) atla ki çift kayıt olmasın.
   - Durumu `test-edilmedi`; Apple USB kablolu klavye/fare ile ilk doğrulama yapılmalı.
3. **GATT BAS (isteğe bağlı)**: yalnız bağlı LE cihazlarda, PnP değerini tazelemek ve bölünmüş klavyelerin ikinci BAS'ı için. CCCD aboneliği proje "yalnız okuma" kuralına takılırsa periyodik `ReadValueAsync(Uncached)` ile yetin.
4. **UPS / pil sınıfı**: talep olursa; WinRT `Battery` + dizüstü pilini ayıklama.
5. Üreticiye özel 2.4 GHz alıcılar (Microsoft, Dell, HP, Lenovo): açık belge yok → `FUTURE`, deneme komutu gönderilmez.

---

## Kaynaklar

- Linux `drivers/hid/hid-input.c` (master; `hid_battery_quirks`, `hidinput_setup_battery`, `hidinput_query_battery_capacity`, `report_features`) — https://github.com/torvalds/linux/blob/master/drivers/hid/hid-input.c
- Linux `drivers/hid/hid-apple.c` (`apple_report_fixup`, `APPLE_RDESC_BATTERY`, `apple_fetch_battery`) ve `hid-magicmouse.c`, `hid-ids.h` (Apple PID'leri)
- lkml 2026-07: "HID: input: read battery capacity from its actual report offset" — https://lkml.iu.edu/2607.3/08911.html ; "HID: magicmouse: report battery over Bluetooth" — https://lkml.iu.edu/2607.1/12929.html ; "HID: magicmouse: fix battery reporting for Bluetooth Magic Trackpad USB-C" — https://lkml.iu.edu/2607.0/11399.html
- XP-Pen AVOID_QUERY gerekçesi — https://lore.kernel.org/linux-input/20221029161240.15548-2-jose.exposito89@gmail.com/
- hidapi `windows/hid.c` (sıfır erişimle açma yorumu) — https://github.com/libusb/hidapi/blob/master/windows/hid.c
- Microsoft Learn: Top-level collections opened by Windows for system use — https://learn.microsoft.com/en-us/windows-hardware/drivers/hid/top-level-collections-opened-by-windows-for-system-use
- Microsoft Learn: Battery.GetDeviceSelector — https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.battery.getdeviceselector ; Power and charging subsystem implementation (hidbatt UPS) — https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/power-and-charging-subsystem-implementation
- Microsoft Learn: GATT client — https://learn.microsoft.com/en-us/windows/apps/develop/devices-sensors/gatt-client ; Bluetooth device capabilities (0x1812 desteklenmez) — https://learn.microsoft.com/en-us/uwp/schemas/appxpackage/how-to-specify-device-capabilities-for-bluetooth
- BleBatterySubscribe (MIT) — https://github.com/joelspadin/BleBatterySubscribe
- Nordic DevZone: HID service characteristics access denied on Windows — https://devzone.nordicsemi.com/f/nordic-q-a/41530/characteristics-in-hid-service-access-denied-on-windows-app
- OSR: HidBatt desteği — https://community.osr.com/t/documentation-on-what-hidbatt-support-nut-bridge/59730
- Dell Universal Receiver yazılımı — https://www.dell.com/support/kbdoc/000132057
- Microsoft destek: Surface Pen sorun giderme (pil Ayarlar/Surface uygulamasında) — https://support.microsoft.com/surface/pen/troubleshoot-your-surface-pen

## Doğrulanmayanlar (açıkça)

- Apple Magic cihazlarının Windows'taki HID koleksiyon düzeni (özellikle BT) ve `HidD_GetInputReport`'un sıfır erişimli tutamaçta çalışması.
- Windows'un BLE BAS bildirimlerine abone olmadığı iddiası (tek kaynak).
- Microsoft/Surface/Logitech BLE modellerinin tek tek Windows Ayarlar'da yüzde gösterdiği (genel mekanizma doğrulandı, model listesi değil).
- IOCTL sayısal değerleri başlık dosyasından değil formülden hesaplandı.
- Dell/HP/Lenovo/Microsoft 2.4 GHz alıcıları için hiçbir açık protokol bulunamadı.
