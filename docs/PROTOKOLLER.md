# PilMonitor — cihaz protokolleri

Her cihazın pil bilgisini nereden ve nasıl okuduğumuz. Bayt indeksleri, okunan dizinin başındaki rapor kimliği baytı dahil sayılır (aksi yazılmadıkça). "Doğrulanmadı" diye işaretlenenler tahmindir.

## Logitech G309 LIGHTSPEED (HID++ 2.0)

- LIGHTSPEED alıcısı üzerinden, uzun rapor `0x11`, swid `0x0A`. Cevaplar ~1,5 sn gecikebiliyor → zaman aşımı 2000 ms.
- Kök `getFeature` ile özellik dizini bulunur: `0x1004` UNIFIED_BATTERY (G309'da dizin 8), `0x0005` DEVICE_NAME.
- `get_status` cevabı: `[4]` = yüzde (SoC), `[5]` = seviye, `[6]` = şarj (0 deşarj, 1/2 şarj oluyor, 3 dolu).
- `get_capabilities` `[5]` bit0 = şarj edilebilir. G309 `0x26` döner → AA pille çalışıyor, şarj edilemez.
- Boş yuvalar taranınca yenileme uzuyor: bilinen yuva önbelleğe alınır, tam tarama 10 dakikada bir; LIGHTSPEED alıcısında boş yuva hiç cevap vermiyor, bu yüzden bilinmeyen yuva 500 ms beklenir.
- Kendiliğinden gelen raporlar (yazılım kimliği 0): G309 pil özelliği indeksi 0x08, 0x1D4B indeksi 0x04. Ayrıca indeks 0x0C fonksiyon 1'den tek baytlık (00/01/03/04) bildirimler geliyor (DPI/profil olduğu sanılıyor); pil için yok sayılır.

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
- Active tarama gerekir. Zayıf BT adaptörlerini yormamak için aralıklı: 3 dakikada bir 30 sn, açılır pencere açılınca 20 sn, bir BT cihazı bağlanınca 15 sn (dakikada en çok bir). Yayın farklı değer taşıyınca liste cihaz sorgusu olmadan hemen yeniden çizilir.

## Attack Shark X82 Pro HE

- Dongle `3151:5026`, arayüz `MI_02` (UsagePage `0xFFFF`, Usage 2, feature uzunluğu 65, rapor kimliği yok).
- `SetFeature [0, 0xF7]`, ardından `GetFeature`. Rapor kimliği baytından sonra: `[1]` = klavye yüzdesi, `[3]==0` = çevrimiçi, `[6]` 1/3 = klavye eşli. Örnek: `00-49-64-00-01-01-01-00` → %73.
- Cevapta şarj bayrağı yok (2026-12-05, kablo tak/çıkar denemesi): `[7]` hep `FF` kaldı, `MI_01&COL05` girdi arayüzü hiç rapor göndermedi.
- Kablo takılınca `[1]` ~25 puan sıçrıyor (ör. %69 → %94), çıkarınca geri düşüyor (%95 → %72). Şarjdayken okunan yüzde gerçekten yüksektir. PilMonitor iki okuma arasında ≥10 puan artışı "şarjda", ≥10 puan düşüşü "şarjda değil" sayar; durum `son-durum.txt`'den (3 saate kadar) geri yüklenir. Sınır: uygulama ilk kez şarj sırasında açılırsa ya da pil neredeyse doluyken takılırsa sıçrama görülmez.
- USB modu: klavye kendi başına `3151:5030` olarak görünür (`MI_00` klavye, `MI_02` 65 baytlık özellik raporu), alıcı `[3]=1` (çevrimdışı) der. `5030`'un `MI_02`'si `F7`'ye yalnız komutu geri yansıtır (`00-F7-00…`), pil vermez. Bu modda alıcının son değeri gösterilir, cihaz "şarjda · USB modunda" sayılır.

## Windows Bluetooth pili (Game Deck, ttec Dynamite Quattro vb.)

- WMI `Win32_PnPEntity.GetDeviceProperties`: `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2` = pil yüzdesi, `{83DA6326-97A6-4088-9453-A1923F573B29} 15` = bağlı.
- Her özellik **ayrı çağrıyla** istenir: istenen anahtarlardan biri boşsa (cihaz düğümünde pil yok, BLE cihazda sınıf yok) bütün çağrı "Not found" ile düşer ve "bağlı" bilgisi de kaybolur (2026-12-06).
- Klasik Bluetooth hoparlör/kulaklıkların çoğu pilini eller serbest (HFP) profiliyle bildirir. Windows bu değeri cihaz düğümünde (`BTHENUM\DEV_<adres>`) değil, "Hands-Free AG" düğümünde tutar: `BTHENUM\{0000111E-…}…\…&<adres>_C…`. Cihaz düğümünde pil yoksa aynı adresli HF düğümündeki değer alınır. Apple (`VID&0001004C`) atlanır, AirPods BLE'den okunur. ttec Dynamite Quattro'da doğrulandı (Windows %70/%80 = PilMonitor).
- Tür: sınıf kodu (`DEVPKEY_Bluetooth_ClassOfDevice`, `{2BD67D8B-8BEB-48D5-87E0-6CDA3428040A} 10`) ses/görüntü ise kulaklık; alt sınıf 5 (hoparlör) ya da adında hoparlör geçerse `speaker`. Mikrofonlu hoparlörler kendini kulaklık (alt sınıf 1) diye tanıtır: Dynamite Quattro `0x240404`.
- Şarj bilgisi yok (`ChargeKnown = false`).

## Kapalı cihazlar

Kapalı cihaz okunamaz. Son okunan değer `%APPDATA%\PilMonitor\son-durum.txt`'de 7 gün tutulur ve soluk olarak "kapalı / görünmüyor · son okuma SS:dd" diye gösterilir.

---

# Herkese açık belgelerden eklenenler (2026-12-05, `MoreDevices.cs`)

Aşağıdakiler gerçek cihazda **denenmedi** (`tools/detect.ps1`'de `test-edilmedi`). Hepsi yalnız sorgu ("get") ya da pasif okuma; hiçbiri ayar değiştirmez. Kod kaynaklardan kopyalanmadı, protokol bilgisi kendi sözlerimizle uygulandı. Windows ham HID tamponunda 0. bayt rapor kimliğidir; hidapi tabanlı projelerde (HeadsetControl, rivalcfg) numarasız raporlarda ofsetler **+1** kayar — aşağıdaki ofsetler Windows tamponuna göredir.

## Xbox kumandaları (XInput)

- `xinput1_4.dll` `XInputGetBatteryInformation(index 0–3, tür 0 kol / 1 kulaklık)`. Tür: 0 bağlı değil, 1 kablolu (pil bilgisi yok), 2 alkalin, 3 NiMH. Seviye 0–3 → yaklaşık %5 / 25 / 55 / 85.
- Xbox Kablosuz Adaptör'de güvenilir; Bluetooth'ta güvenilmez (Windows pil özelliği varsa o kullanılır, XInput kaydı atılır). USB'de "kablolu" döner, gösterilmez.
- Kaynak: learn.microsoft.com XInputGetBatteryInformation / XINPUT_BATTERY_INFORMATION; devdocs.xbox.com.

## Sony DualShock 4 (054C:05C4, 09CC; adaptör 0BA0)

- USB rapor 0x01 bayt 30; Bluetooth tam rapor 0x11 bayt 32. Alt dört bit seviye, bit 4 (0x10) kablo takılı.
- Kablo yok: seviye ≥10 → %100, değilse seviye×10+5. Kablo var: <10 şarj oluyor (seviye×10+5), 10 → %100 şarjda, 11 → dolu.
- BT basit rapordaysa özellik raporu 0x05 okunur (tam rapora geçer; Steam/SDL de böyle yapar). Adaptörde bayt 31 & 0x04 → kol bağlı değil.
- Kaynak: Linux `drivers/hid/hid-playstation.c`, SDL `SDL_hidapi_ps4.c`.

## Nintendo Switch Pro / Joy-Con (057E:2009, 2006, 2007, 200E) — yalnız pasif

- Pil yalnız tam rapor 0x30/0x21'in 2. baytında: üst dört bit seviye (8 dolu, 6 orta, 4 düşük, 2 kritik, 0 boş), bit 4 şarj.
- Tam rapora geçmek bir alt komut (yazma) ister; göndermiyoruz. Steam/BetterJoy kolu zaten bu moda aldıysa okunur.
- Kaynak: dekuNukem Nintendo_Switch_Reverse_Engineering `bluetooth_hid_notes.md`, Linux `hid-nintendo.c`.

## Logitech, eski pil özellikleri (alıcı üzerinden, HID++ 2.0)

- 0x1000 BATTERY_STATUS fonksiyon 0: [4] %, [6] durum (0 boşalıyor, 1 şarj, 2 neredeyse dolu, 3 dolu, 4 yavaş şarj, 5–7 hata).
- 0x1001 BATTERY_VOLTAGE fonksiyon 0: [4..5] mV (büyük uçlu), [6] bayrak: bit7 açıksa bit0–2 = 0 şarj, 1 dolu, 2 şarj olmuyor.
- 0x1F20 ADC_MEASUREMENT fonksiyon 0: [4..5] mV, [6] 0x01 boşalıyor, 0x03 şarj, 0x07 dolu.
- Gerilim → yüzde: genel Li-ion eğrisi (yaklaşık). Cihaz türü: 0x0005 fonksiyon 2 (0 klavye, 3 fare, 8 kulaklık …).
- HID++ 1.0 (çok eski Unifying, kısa rapor 0x10, register 0x07/0x0D) **eklenmedi**: kısa rapor ayrı HID koleksiyonunda.
- Kaynak: Linux `hid-logitech-hidpp.c`, Solaar.

## Logitech G kulaklıklar (kendi alıcısı, cihaz indeksi 0xFF)

- Kök getFeature ile 0x1F20 dizini bulunur → fonksiyon 0: [4..5] mV, [6] 0x01/0x03/0x07. Yoksa 0x1004 fonksiyon 1.
- Model eğrileri (mV → %): G533 4200/3850/3790/3750/3680/3330 → 100/50/30/20/5/0; G535 4175/3817/3766/3730/3664/3310; G633/G635/G933/G935/G733 4100…3150 (100…0, 8 nokta); G Pro X 4150/3830/3780/3740/3670/3320.
- G Pro X 2 (0AF7) farklı protokol: eklenmedi.
- Kaynak: HeadsetControl `lib/devices/logitech_*.hpp`, `protocols/logitech_calibrations.hpp`; Linux `hid-logitech-hidpp.c`.

## SteelSeries kulaklıklar (1038)

| Model (PID) | Arayüz | Yaz | Ayrıştır |
|---|---|---|---|
| Nova 7 ailesi, yeni yazılım (22A1, 22A9, 22A5, 22A7, 2298, 2258, 229E, 22AD) | UsagePage FFC0 | `00 B0` | Gen 2 ile aynı: [2]=03 bağlı, [3] %, [4] 01 şarj / 02 dolu |
| Nova 7 ilk yazılım (2202, 2206, 220A, 223A, 227A, 22A4) | FFC0 | `00 B0` | [3] seviye 0–4 (×25), [4] 00 kapalı, 01/02 şarj |
| Arctis 7+ (220E, 2212, 2216, 2236) | FFC0 | `00 B0` | [2]=01 kapalı, [3] 0–4 (×25), [4]=01 şarj |
| Nova 5 (2232, 2253) | FFC0 | `00 B0` | [2]=02 kapalı, [4] %, [5]=01 şarj |
| Nova Pro Wireless (12E0, 12E5) | MI_04 | `06 B0` | [6] 0–8 (×12,5), [15] 01 kapalı, 02 şarj, 08 açık |
| Arctis 1 / 7X / 7P (12B3, 12B6, 12D7, 12D5) | MI_03 | `06 12` | [2]=01 kapalı, [3] % (şarj bilgisi yok) |
| Arctis 7 (1260, 12AD) | MI_05 | `06 18` | [2] % |
| Arctis 9 (12C2, 12C4) | ilk satıcı arayüzü | `00 20` | [4] ham 0x64–0x9A → 0–100, [5]=01 şarj |

- Arctis Pro Wireless (1290): rapor kimlikleri belirsiz, eklenmedi. "Kaydet" (`06 09`) gibi komutlar asla gönderilmez.
- Kaynak: HeadsetControl `lib/devices/steelseries_*.hpp`.

## HyperX

- Cloud II Wireless (HP 03F0:0696, 018B), UsagePage FF90: `06 FF BB 02` → yanıt aynı dört baytla başlar, [7] %; `06 FF BB 03` → [4]=01 şarj.
- Cloud Alpha Wireless (03F0:098D): `21 BB 03` → [3]=01 kapalı; `21 BB 0B` → [3] %; `21 BB 0C` → [3]=01 şarj.
- Eski Kingston Cloud II (0951:1718) ve Cloud Flight (16C4, 1723): eklenmedi (çerçeve/arayüz belirsiz).
- Kaynak: HeadsetControl `hyperx_cloud_2_wireless.hpp`, `hyperx_cloud_alpha_wireless.hpp`.

## Corsair kulaklıklar (1B1C)

- Void / Void Pro / Void Elite Wireless, HS70 (0A0C, 0A2B, 1B23, 1B25, 1B27, 0A14, 0A16, 0A1A, 0A51, 0A55, 0A75, 0A38, 0A4F), UsagePage FFC5: çıkış raporu `C9 64` → giriş 0x64: [2] bit0–6 %, [3] 177 bağlı / 16 kablolu, [4] 4 dolu, 5 şarj. Şarjdayken yüzde ~54 puan yüksek gelir → gösterilmez.
- Virtuoso XT (0A64) / SE (0A3E), UsagePage FF42: `02 09 02 0F 00` → rapor 01, [3]=00 ise [4..5] küçük uçlu 0–1000 (÷10); `02 09 02 10 00` → [4]=1 şarj.
- Yeni "Bragi" cihazlar (Void V2, Virtuoso MAX, HS80 MAX) uyandırma el sıkışması istediği için eklenmedi. Corsair fare/klavye: belgelenmiş salt okuma sorgusu yok.
- Kaynak: Linux `hid-corsair-void.c`, HeadsetControl `corsair_*.hpp`.

## Razer fare ve klavyeler (1532)

- 90 baytlık özellik raporu (Windows'ta rapor kimliği 0 ile 91): [1] durum, [2] işlem kimliği, [6] veri boyu 0x02, [7] sınıf 0x07, [8] komut 0x80 (pil) / 0x84 (şarj), [89] = [3..88] XOR.
- SetFeature → ~60 ms bekle → GetFeature. [1]: 02 tamam, 01 meşgul (tekrar), 04 zaman aşımı (uykuda), 05 desteklenmiyor. [7]/[8] yankısı kontrol edilir; değer [10]: pil 0–255 → ×100/255, şarj 1.
- İşlem kimliği modele göre: 0xFF (Viper Ultimate, Basilisk X), 0x3F (DeathAdder V2 Pro, Mamba Wireless, BlackWidow V3 Pro kablolu), 0x1F (yeni fareler), 0x9F (kablosuz klavyeler). PID listesi `MoreDevices.cs`'de.
- Kaynak: openrazer `driver/razercommon.*`, `razermouse_driver.*`, `razerkbd_driver.*`; uchroma protokol notları.

## SteelSeries kablosuz fareler (1038, MI_03)

- Aerox 3/5/9 Wireless, Prime (Mini) Wireless: alıcıdayken `00 D2`, kabloluyken `00 92` → [2]: bit7 şarj, ((b & 0x7F) − 1) × 5 = %.
- Rival 3 Wireless (1830, 1872): `00 AA 01` → [1] %, [3] ≠ 0 şarj.
- Yanıtın komutu yankılayıp yankılamadığı belirsiz; 0–100 dışı değerler atılır.
- Kaynak: rivalcfg `rivalcfg/devices/*.py`.

## Eklenmeyenler

Razer kulaklıklar (BlackShark V2 Pro, Barracuda X: belgelenmiş/salt okuma yolu yok), Switch kollarını tam rapora alma (yazma ister), Corsair Bragi cihazları ve fare/klavyeleri, Kingston Cloud II, Cloud Flight, G Pro X 2, Arctis Pro Wireless, Logitech HID++ 1.0. Bluetooth kulaklık/kulak içi kulaklıkların çoğu (Sony, Bose, Jabra, Samsung …) pilini Windows'a bildirir (çoğu eller serbest profiliyle) ve genel yoldan görünür.
