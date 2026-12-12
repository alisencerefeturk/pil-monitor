# Cihaz uyumluluk araştırması — özet ve öncelik sırası

**Tarih:** 2026-12-12. 8 araştırma ajanı herkese açık kaynakları taradı (HeadsetControl, Linux çekirdeği, openrazer, Solaar, SDL, G-Helper, Gadgetbridge, üretici web sürücüleri…). Hiçbiri gerçek cihazda denenmedi; ayrıntı, bayt düzenleri ve kaynaklar aşağıdaki dosyalarda. Ofsetler Windows düzeninde: `b[0]` rapor kimliği.

| Dosya | Kapsam |
|---|---|
| [steelseries-hyperx.md](steelseries-hyperx.md) | SteelSeries (eski Arctis dahil), HyperX |
| [logitech-corsair.md](logitech-corsair.md) | Logitech (HID++ 1.0/2.0, Centurion kulaklıklar, Bluetooth), Astro, Corsair |
| [razer-asus-msi.md](razer-asus-msi.md) | Razer, ASUS ROG, MSI |
| [diger-kulakliklar.md](diger-kulakliklar.md) | Turtle Beach/ROCCAT, Audeze, Sony INZONE/PULSE, JBL Quantum, Jabra, Poly, EPOS… |
| [fare-klavye.md](fare-klavye.md) | Attack Shark, VXE/ATK, Pulsar, Lamzu, Glorious, Keychron, Ajazz… (yonga ailelerine göre) |
| [kollar.md](kollar.md) | Oyun kolları (Sony, Xbox, Nintendo, 8BitDo, Steam, Flydigi…) |
| [bluetooth-ses.md](bluetooth-ses.md) | Bluetooth kulaklık/hoparlör (Beats, Galaxy Buds, Sony, Bose, JBL, Marshall, Fast Pair…) |
| [genel-mekanizmalar.md](genel-mekanizmalar.md) | Windows'un genel yolları: BT pil özelliği, GATT, standart HID pil kullanımları |

**Lisans:** Kaynakların bir kısmı GPL/AGPL (BatteryHub, HaloBattery, GalaxyBudsClient, Gadgetbridge, OpenSCQ30…). PilMonitor MIT: yalnız protokol bilgisi (bayt, ofset) alınır, kod kopyalanmaz.

## 1. Mevcut koddaki hatalar (önce bunlar — düşük risk, yüksek güven)

> **2026-12-12 (sürüm 1.1.0) düzeltildi:** SteelSeries maddelerinin hepsi (+ Arctis Pro Wireless okuyucusu ve eksik SteelSeries PID'leri), Razer (Mamba, bekleme süresi, "00" cevabı, AA pilli fareler, yuvarlama, kablolu klavye PID'leri, Joro), Logitech 0x1000 / 0x1F20 / 0x1001 eğrileri, Corsair Void ve Virtuoso, Xbox 10/40/70/100, aynı modelden iki kol (DS4, Switch), DS4 adaptör etiketi ve Bluetooth `[1]&0x80` denetimi, Switch "dolu", detect.ps1 ASUS/MSI. **Kalan:** Logitech kısa koleksiyon / HID++ 1.0 / doğrudan bağlı cihazlar ve G535 (yeni özellik sayılır), Corsair kablolu Virtuoso PID'leri, iki DualSense'in aynı anahtarı, DualSense/DS4 Bluetooth `0x05` (açık soru).

- **SteelSeries:** Arctis 9 cevabı `0x20`'yi yankılamıyor (`[1]=AA`), okuyucu hiç değer döndüremez. Arctis 7 ve Arctis 1 ailesi yanlış koleksiyonu seçebilir (doğrusu `FF43:0202`). Arctis 7+ / Nova 5 bağlı denetimi `[2]==3` olmalı; NovaLevel'de `[4]==2` "dolu", şarj değil (Nova 7 Gen 2'deki "02 = dolu" tahminini de doğrular). Arctis 7 kapalıyken de değer gösteriyor (`06 14` ile bağlantı sorulmalı).
- **Razer:** Mamba Wireless PID'leri ters (0072 alıcı, 0073 kablo). Sabit 60 ms bekleme Orochi V2 için kısa (400 ms gerekir). BlackWidow V4 kablolu PID'leri (02B9, 02D7, 02D4) ve Joro (02CD) eksik.
- **Logitech:** 0x1000 şarjda %0 gösteriyor. 0x1F20 voltajı yanlış eğriyle çevriliyor (3700 mV → %11, doğrusu ~%57). HID++ kısa koleksiyon (`FF00/0001`) açılmıyor: eski HID++ 1.0 cihazlar bu yüzden okunamıyor. Doğrudan bağlı (kablolu mod / Bluetooth) Logitech cihazları hiç okunmuyor.
- **Corsair:** Void'de yalnız `[3]==177 && [4]!=0` iken pil geçerli. Virtuoso cevap denetimi gevşek, "3 = dolu" eşlenmemiş, kablolu PID'ler (0A62, 0A3D) eksik.
- **Kollar:** Xbox XInput seviyeleri Microsoft eşlemesiyle 10/40/70/100 olmalı. Aynı modelden iki kol takılınca anahtarlar çakışıyor. DS4 adaptörü "USB" yazıyor.
- **detect.ps1:** ASUS (0B05) ve MSI (1462) cihazlarını `-All` tanınmayanlar listesinden gizliyor.

## 2. Eski SteelSeries kulaklık (kullanıcının arkadaşı) — en olası sebep

Arkadaşın modeli bilinmiyor ("Pro olabilir, önceki nesil"). Uygulama bir SteelSeries kulaklığı yalnız PID'i tabloda **ve** okuyucusu varsa listeler:
- **Arctis Pro Wireless (1038:1290)** — en olası. Okuyucu yoktu. Protokol artık biliniyor: MI_00, `FF00:0001`, numarasız rapor; `00 40 AA` → `[1]` seviye 0–4, `00 41 AA` → `[1]` 04 bağlı / 02 kapalı. **`09 AA` ve `90 AA` gönderilmez** (kulaklığın belleğine yazar).
- Arctis 1 Cyberpunk (12D0/12D2) PID'leri eksikti. Siberia 800/840 ve H Wireless için kaynak yok. Arctis 9X HID değil, okunamaz.
- Kesinleştirmek için: arkadaştan `tools\detect.ps1 -All` çıktısındaki `VidPid`.

## 3. Yeni cihazlar — önerilen sıra (çok cihaz, düşük risk)

1. **Beats + yeni AirPods** — mevcut AirPods okuyucusuna yalnız model numaraları eklenir (Powerbeats Pro 1/2, Fit Pro, Studio Buds/+, Solo 4, Solo Buds, Flex…; AirPods Pro 3 ikinci kimlik, Max 2). Hiçbir şey gönderilmez.
2. **SteelSeries/HyperX eksikleri** — Arctis Pro Wireless, Nova Elite, Nova Pro Omni, GameBuds, Nova 3P/3X/4, Rival 650; HyperX Cloud Alpha 2, Cloud III S, Cloud Flight, Cloud Stinger 2. (Bölüm 2 ile birlikte.)
3. **Attack Shark / Rongyuan ailesi** — mevcut X82 yöntemi (~90 alıcı: Attack Shark R3, Ajazz, MonsGeek, Akko, VGN); aynı cevapta fare yuvası da var. **Xenta (1D57:FA60/FA65)** — çoğu Attack Shark faresi, alıcı kendiliğinden yayınlar (dinleme, gönderme yok).
4. **Compx/Kysona** (Pulsar, VXE Dragonfly, Redragon M916; Linux çekirdeğinde var) ve **SinoWealth 0x83** (Glorious, Lamzu, WLmouse, G-Wolves). Dikkat: Compx sorgusu Pulsar 1K alıcısını (3710:5402) kilitliyor, o PID'e gönderilmez.
5. **ASUS ROG** fare/klavye/kulaklık (G-Helper'dan, yalnız "get" komutları) ve Omni alıcı.
6. **Logitech Centurion kulaklıklar** (G PRO X 2, G522, PRO X 3, Astro A20 X), **Astro A50** Gen 4/5, **Corsair Bragi kulaklıklar** (salt okuma; "yazılım modu" komutu `01 03 00 02` **asla** gönderilmez).
7. **Sony INZONE** (H5, H9 II, Buds), **JBL Quantum HIDV1** (yalnız özellik okuma), **Airoha RACE** (Audeze Maxwell, Turtle Beach Stealth 600 Gen 2/3), **Razer BlackShark V2 HyperSpeed**, **Jabra/Poly** alıcıları.
8. **Kollar:** 8BitDo Ultimate 2/3, Steam Controller (eski ve yeni), Hori Steam pad — hepsi pasif okuma. Xbox Bluetooth kolu muhtemelen Windows pil özelliğiyle zaten görünüyor (doğrulanmadı).
9. **Genel HID pil okuyucu** (standart "Battery Strength" kullanımları) — model başına kod gerektirmez; Apple Magic klavye/fare USB'de ilk aday. Kalem/sayısallaştırıcı ve UPS hariç tutulur.

## 4. Karar gerektirenler (KARARLAR "Açık sorular"da)

- **DualSense / DualShock 4 Bluetooth:** pili okumak için kullandığımız özellik raporu `0x05` kolu "genişletilmiş rapor" moduna geçiriyor; DirectInput kullanan oyunlar kol yeniden bağlanana kadar girişi görmeyebilir (gerçek cihazda denenmedi). AGENTS.md "mod değiştiren komut yok" kuralıyla çelişiyor.
- **Bluetooth kulaklıklara sorgu göndermek** (Galaxy Buds, Sony WH/WF, Bose, Huawei, Nothing, Soundcore): RFCOMM kanalı açmak gerekir. Galaxy Buds'a hiçbir şey gönderilmez (kendisi yollar), diğerlerine yalnız okuma komutu gider; ama telefonla bağlantıyı etkileyebilir, en az 5 dakikada bir ve yalnız bağlıyken yapılmalı.
- **Switch Pro / Joy-Con:** pil için `0x00`/`0x50` alt komutları (yalnız veri ister, mod değiştirmez) gönderilsin mi?
- **Google Fast Pair yayınları:** pasif ve geniş kapsamlı ama gerçek cihazda tek doğrulama var; hangi kulaklığa ait olduğu tahminle eşleşir.

## 5. Mümkün değil / kaynak yok

MSI kablosuz ürünler; Switch 2 kolları; GameSir kablosuz kollar; Razer Wolverine V3 Pro (hep %10 bildirir); Keychron K/Q/V Max 2.4 GHz (standart yazılımda pil yok); NuPhy Air, Lofree, RK61/RK84; Microsoft/Dell/HP/Lenovo 2.4 GHz alıcılar; UE Boom ailesi; Arctis 9X; Siberia 800/840; Xbox Wireless Headset; Logitech G435, A50 X. Ayrıntı: her dosyanın "mümkün değil" bölümü.

## Asla gönderilmeyecek komutlar (raporlardan)

SteelSeries Arctis Pro `09 AA`/`90 AA`; Corsair `01 03 00 02`; Rongyuan `F6 05`; Zowie `A5 03` dışındakiler; Turtle Beach RACE `0x1101` ve `0x0CCE`; JBL rapor kimlikleri F0/F1/F4–F6/9A; Actions ATS28xx (VID 10D6) `0x55`/`0x41` yazmaları; Audeze Maxwell eski HeadsetControl başlatma paketi (`0x25` parametresine yazma — sol/sağ dengesini kalıcı bozdu); Compx sorgusu Pulsar 1K alıcısına (3710:5402).
