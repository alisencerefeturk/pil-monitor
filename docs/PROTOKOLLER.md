# PilMonitor — cihaz protokolleri

Her cihazın pil bilgisini nereden ve nasıl okuduğumuz. Bayt indeksleri, okunan dizinin başındaki rapor kimliği baytı dahil sayılır (aksi yazılmadıkça). "Doğrulanmadı" diye işaretlenenler tahmindir.

## Logitech G309 LIGHTSPEED (HID++ 2.0)

- LIGHTSPEED alıcısı üzerinden, uzun rapor `0x11`, swid `0x0A`. Cevaplar ~1,5 sn gecikebiliyor → zaman aşımı 2000 ms.
- Kök `getFeature` ile özellik dizini bulunur: `0x1004` UNIFIED_BATTERY (G309'da dizin 8), `0x0005` DEVICE_NAME.
- `get_status` cevabı: `[4]` = yüzde (SoC), `[5]` = seviye, `[6]` = şarj (0 deşarj, 1/2 şarj oluyor, 3 dolu).
- `get_capabilities` `[5]` bit0 = şarj edilebilir. G309 `0x26` döner → AA pille çalışıyor, şarj edilemez.
- Boş yuvalar taranınca yenileme uzuyor: bilinen yuva önbelleğe alınır, tam tarama 10 dakikada bir.

## SteelSeries Arctis Nova 7 Gen 2

- Dongle `1038:227E`, arayüz `MI_03` (UsagePage `0xFFC0`). `00 B0` yazılır.
- Cevap: `[2]` = 03 bağlı / 02 kulaklık kapalı, `[3]` = yüzde, `[4]` = 01 şarj oluyor, 03 pilde. `02` = dolu varsayıldı (**doğrulanmadı**).
- Kulaklık kabloyla PC'ye takılıyken ayrıca `1038:227C` olarak görünür; bu da şarj belirtisi sayılır.

## Sony DualSense

- Bluetooth: rapor `0x31`, durum baytı `[54]`. USB: rapor `0x01`, durum baytı `[53]`.
- Alt dört bit = seviye 0–10 (deşarjda `seviye*10+5` gösterilir); üst dört bit 0 deşarj, 1 şarj oluyor, 2 dolu.
- Kol basit moddaysa feature `0x05` okumak tam rapora geçirir.

## AirPods Pro 2 (BLE reklamı)

- Apple üretici kimliği `0x004C`, tür `0x07`, ön ek `0x01`, model `0x2014` (AirPods Pro 2; eşleme tablosu kodda).
- Durum baytındaki `0x20` biti sol/sağın yer değiştirip değiştirmediğini söyler (bit kapalı = ters).
- Kulaklık dört bitleri 0–10 × %10; 15 = bilinmiyor. Şarj bayrakları 7. baytın üst dört bitinde, kutu seviyesi 7. baytın alt dört bitinde.
- Active tarama gerekir. TP-Link BT dongle'ını yormamak için aralıklı: 3 dakikada bir 30 sn, açılır pencere açılınca 20 sn.

## Attack Shark X82 Pro HE

- Dongle `3151:5026`, arayüz `MI_02` (UsagePage `0xFFFF`, Usage 2, feature uzunluğu 65, rapor kimliği yok).
- `SetFeature [0, 0xF7]`, ardından `GetFeature`. Rapor kimliği baytından sonra: `[1]` = klavye yüzdesi, `[3]==0` = çevrimiçi, `[6]` 1/3 = klavye eşli. Örnek: `00-49-64-00-01-01-01-00` → %73.
- Protokolde şarj bilgisi yok. Aynı VID'li başka PID'li kablolu klavye arayüzü varsa "şarjda" sayılır (**doğrulanmadı**).

## Windows Bluetooth pili (Game Deck vb.)

- WMI `Win32_PnPEntity.GetDeviceProperties`: `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2` = pil yüzdesi, `{83DA6326-97A6-4088-9453-A1923F573B29} 15` = bağlı.
- Şarj bilgisi yok (`ChargeKnown = false`).

## Kapalı cihazlar

Kapalı cihaz okunamaz. Son okunan değer `%APPDATA%\PilMonitor\son-durum.txt`'de 7 gün tutulur ve soluk olarak "kapalı / görünmüyor · son okuma SS:dd" diye gösterilir.
