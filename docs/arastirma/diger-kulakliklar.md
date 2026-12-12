# Diğer markaların kablosuz kulaklıkları — pil okuma araştırması

Tarih: 2026-12-12. Kapsam: Turtle Beach, ROCCAT (kulaklık), JBL Quantum, Sony INZONE / PULSE, EPOS-Sennheiser,
Audeze, Cooler Master, Plantronics/Poly, Jabra, Lenovo, ucuz 2.4 GHz çip aileleri (FIFINE, AULA, MCHOSE, ATK,
Havit, Onikuma…), Xbox Wireless Headset, Nacon RIG, Edifier + genel HID "Battery Strength".
SteelSeries, HyperX, Logitech, Astro, Corsair, Razer, ASUS, MSI **kapsam dışı** (başka ajanlar).

## Ofset kuralı (ÖNEMLİ)

Bu belgede **bütün bayt ofsetleri Windows ham HID tamponuna göredir: `buf[0]` = rapor kimliği.**
- Kaynakların neredeyse hepsi **numaralı** rapor kullanıyor (Sony 0x02, PULSE 0xB0, Jabra 0x05, Poly 0x07,
  EPOS 0x01, Airoha 0x06/0x07, Lenovo 0x24/0x27, JBL 0x49/0x68/0x88/0x86, FIFINE/AULA 0x55, PS Link 0x82/A0/B0).
  hidapi'de numaralı raporlarda `buf[0]` zaten rapor kimliğidir → kaynak ofsetleri **olduğu gibi** geçerli.
- **Numarasız** rapor kullanan tek cihaz: ROCCAT Syn Max Air (`8A 07 06 01`). Windows'ta yazarken başa `00`
  eklenir, ReadFile cevabında `buf[0]=00` olur → kaynaktaki ofsetler **+1** kayar. Aşağıda Windows ofsetiyle yazıldı.
- "GetInputReport" = `HidD_GetInputReport` (kontrol hattı GET_REPORT). Airoha çipli alıcılarda cevap **yalnız**
  bu yolla gelir; ReadFile ile beklenirse hiçbir şey gelmez.

## Kaynak notu (lisans)

Ana kaynaklar: **Sapd/HeadsetControl** (`lib/devices/*.hpp`, GPL-3.0), **krisgfx9/Wireless-Device-Battery-Monitor**
(`src/drivers/*.cpp`, GPL-3.0, Windows tepsi uygulaması), **HeyOkay/HaloBattery** (`docs/protocols.md`,
C#, GPL-3.0). PilMonitor MIT; bu projelerden **kod kopyalanmamalı**, yalnız protokol gerçekleri (bayt dizileri,
ofsetler) kullanılmalı — PROTOKOLLER.md'de kaynak olarak anılır. Son iki proje 2026'da açılmış, hızlı büyüyen
(muhtemelen yapay zekâ destekli) depolar; bilgileri HeadsetControl ya da bağımsız ikinci kaynakla çakıştığında
"yüksek", tek kaynakta "orta/düşük" güven verdim.

---

## 1. Cihaz tablosu

Güven: Y = yüksek (≥2 bağımsız kaynak ve gerçek cihazda doğrulanmış), O = orta, D = düşük.
"Salt okuma": ✅ yalnız sorgu/GET; ⚠️ oturum/abonelik açan ama ayar değiştirmeyen istek; ❌ kaçınılacak.

| Marka / model | Bağlantı | VID:PID | Koleksiyon (page:usage) | Yöntem (özet) | % / kademe | Şarj | Salt okuma | Güven |
|---|---|---|---|---|---|---|---|---|
| Sony INZONE H5 (WH-G500) | 2.4 GHz alıcı | 054C:0EBF | FF04:0001/0002, MI_05 | Sony HCI, out 0x02 → in 0x02, event 04 | % | var | ✅ | Y |
| Sony INZONE H9 II | 2.4 GHz alıcı | 054C:0FA8 | FF04:0001, MI_05 | aynı Sony HCI | % | var | ✅ | Y |
| Sony INZONE Buds (WF-G700N) | 2.4 GHz alıcı | 054C:0EC2 | FF04 | aynı HCI (GET) ya da pasif rapor 0x02 `12 04` | % ×3 (L,R,kutu) | yok | ✅ | Y |
| Sony INZONE H9 / H7 (1. nesil) | 2.4 GHz alıcı | 054C:0E53 | HID değil: **USB seri port (CDC, MI_06)** | aynı HCI çerçeveleri COM portta | % | var | ✅ | O |
| Sony PULSE 3D (CFI-ZWH1) | 2.4 GHz alıcı | 054C:0D5E | FF01:0020, MI_03 | **sorgu yok**; pasif in 0xB0 | 10'luk adım, 0x80=şarjda | var | ✅ (hiç yazılmaz) | O |
| Sony PS Gold / Platinum | 2.4 GHz alıcı | 12BA:0035 / 12BA:0050 | FF01:0020 | PULSE 3D ile aynı B0 | aynı | var | ✅ | D |
| Sony PULSE Elite | PS Link adaptörü | 054C:0ECC | FF01:0020, MI_03 | GetFeature 0x82 (bayt 3, 0..15) | 16 kademe | yok | ✅ | O |
| Sony PULSE Explore | PS Link adaptörü | 054C:0ECC | FF01:0020, MI_03 | GetFeature 0xB0 bayt 55 (iki nibble) | 16 kademe ×2 | yok | ✅ | D |
| Audeze Maxwell | 2.4 GHz alıcı / USB-C | 3329:4B19, 4B18 (Xbox alıcı), 4B1E (Xbox kablo), 4B1A (kablo) | FF13:0001 | Airoha RACE `0CD6` | % | yok (kablo = şarj) | ✅ (tek paket!) | Y |
| Audeze Maxwell 2 | 2.4 GHz alıcı | 3329:4B29 (PS/PC), 4B28 (Xbox), 4BA9 (ANC) | FF13:0001, MI_05 | Airoha RACE `0CD6` | % | yok | ✅ | O |
| Turtle Beach Stealth 600 Gen 2 USB | 2.4 GHz verici / USB-C | 10F5:004B (PC), 004C (Xbox), 0049 (kablo) | FF13:0001 | Airoha RACE `0CD6` (rcpt 0x80) | % | yok | ✅ | O |
| Turtle Beach Stealth 600 Gen 3 PC | 2.4 GHz verici | 10F5:224C | FF13:0001 | RACE `0CD6` ya da CoAP GET /GSI → "240" | % | "250" | ✅/⚠️ | O |
| Turtle Beach Stealth 600X Gen 3 | verici | 10F5:2232 | FF13:0001 | doğrulanmadı (HaloBattery bilerek kapalı tutuyor) | — | — | — | D |
| Turtle Beach Stealth 700 Gen 3 (X/PS/PC) | verici / kablo | 10F5:2250, 2251, 2262 (PC), 2253 (kablo) | FF13:0001, MI_03 | RACE `9942` + CoAP GET /GSI → "240" | % | "250" güvenilmez | ⚠️ | Y |
| Turtle Beach Stealth Pro II | dock / verici / kablo | 10F5:2283, 2284, 229B, 229C (dock); 2285, 229F, 229D, 22A0, 2288 (verici); 2287 (PC dock); 2286, 229E, 2289 (kablo) | FF13:0001 | CoAP GET SInf / GSI (Observe) → "240" | % | "250" | ⚠️ | O (2283 test) |
| Turtle Beach Atlas Air | verici | 10F5:225E | FF13:0001 | CoAP SInf/GSI → "240" | % | var | ⚠️ | O |
| ROCCAT Syn Max Air | 2.4 GHz alıcı | 1E7D:3A3F | FF00:0001, MI_00, numarasız 64 B | out `00 8A 07 06 01` | 0..5 kademe + mV | var | ✅ | O |
| ROCCAT Elo 7.1 Air | 2.4 GHz alıcı | 1E7D:3A37 | — | **pil komutu bilinmiyor** | — | — | — | — |
| JBL Quantum 350 / 360 / 610 / 800 / 810 / 910 ("HIDV1") | 2.4 GHz alıcı | 0ECB:206B (350; ayrıca 2047, 20B2), 2115 (360), 205C (610), 203E/1F47 (800), 2069 (810), 2088 (910) | MI_03 (350) / MI_05 (diğerleri); 350/360: 0001:0000/0001; 810/910: FF13:0001; 800: FF00:0001 | GetFeature **0x68** (bağlantı) + **0x49** (pil) | % (350'de 5'lik adım) | yok | ✅ | O-Y (810/610/650 gerçek cihaz) |
| JBL Quantum 520 / 650 / 850 / 950 (+X) ("HIDV3") | alıcı / kablo | 0ECB: 218D/218E, 21A7/21A9, 2125/2126, 213B/213D, 219A/219B, 2127/2128, 213E/2140 | FF12 | SetFeature 0x88 "get device info" (özellik 0x000D) → in 0x86 | % (bit0-6) | bit 7 | ✅ (sorgu) | O |
| Jabra (Link 380 / 390 + Evolve2/3, Engage değil) | BT dongle / USB | 0B0E:24C7-24CA (Link 380), 2E50/2E51/2E56/2E57 (Link 390), 2517-2519 (Evolve2 65 Flex kablo), 2546-2548 (Evolve3 75 kablo) | FF00:0005 (390, Evolve3) / FF00:0001 (380, Evolve2), MI_03 | GNP out/in 0x05, GET 12/02 | % | bit0 | ✅ | Y |
| Poly Voyager 8200 UC (BT600) / Voyager Focus 2 (BT700) | BT dongle | 047F:02EE (+02F7), 047F:02E6 | FFA2:0003, MI_03 | rapor 0x07; HELLO oturumu + GET 0A/1A | kademe/sayı → % | var | ⚠️ (HELLO) | Y |
| EPOS H3PRO Hybrid | 2.4 GHz alıcı / kablo | 1395:0303 (alıcı), 1395:0101 (kablo) | FFFF:0001, MI_03 | rapor 0x01 çerçevesi, CRC-8, GET 12/03 | % (20'lik adım) | yok | ✅ | O |
| EPOS / Sennheiser GSP 370 | 2.4 GHz alıcı | 1395:009A | HID yalnız medya tuşu; **CDC seri port (MI_04)** | seri `01 9C FC 00` | % | yok | ✅ | O (yalnız Linux'ta test) |
| Lenovo Wireless VoIP Headset | 2.4 GHz alıcı | 17EF:A07D | FF07:0222, MI_03 | SetFeature 0x24 `01` → in 0x27, bayt 7 | % | yok | ✅ (muhtemel) | O |
| FIFINE HT6 | 2.4 GHz alıcı | 3142:00C3 | FF90:0001 | out `55 65 01 00` → in `55 65 LL SS` | % | SS=3 | ✅ | O |
| AULA A7Pro | 2.4 GHz alıcı | 38A6:0001 (ürün dizesi "AULA-A7Pro"; A700 aynı PID) | FF90:0001, MI_00 | `55 65 01` → `55 65 LL PP` | % | PP=00 kablo | ✅ | O |
| MCHOSE V9 Pro 2 | 2.4 GHz alıcı | 3837:6011 | FF07:0222, rapor 0x55 | `55 AA 01 00 01 00 01 0B 00…` | % (bit0-6) | bit 7 | ✅ | O |
| MCHOSE X9 / V9 Turbo+ | 2.4 GHz alıcı | 3837:6045 / 3837:600A | FF90:0001 | `55 65 01 00` | % | SS | ✅ | O |
| ATK N9 V2 Ultimate/PRO/Ultra | 2.4 GHz alıcı | 373B:1262 / 12D4 / 12D6 | FF90:0001 | `55 65 01 00` | % | SS | ✅ | D-O |
| XIBERIA T7/K06S/K03S/T10 | 2.4 GHz alıcı | 36F9:F008/F002/F016/F001 | FF90/FF82/FF00:0001 | `55 65 00 00` ya da `55 10 01` | % | yok | ✅ | D |
| Alienware AW920H (bonus) | 2.4 GHz alıcı | 413C:A515 | FF13:0001, MI_05 | out `06 C0 0A 00…` | % | var | ✅ | D |
| Fractal Design Scape (bonus) | alıcı / kablo | 36BC:0001 / 36BC:2001 | FF00:0001 | rapor 0x02 GET_DEVICE_STATE 0x21 | % | kablo | ✅ | D |
| AKG N9 Hybrid / Skullcandy PLYR / Endorfy Viro (bonus) | alıcı | 0ECB:20D9 / 34F0:3210, 34F0:5310 / 3738:0072 | FF13:0001 | Airoha RACE `0CD6` | % | yok | ✅ | D-O |
| VGN OMNISOUND (bonus) | alıcı | 372E:10BB | 000C:0001, rapor 0x55 | `55 65 01` | % | yok | ✅ | D |
| Havit H2039BG, VXE V1 | alıcı (Actions 10D6) | 10D6:B011, 10D6:0016 | FF90:0001 | `55 65` — **TEHLİKELİ aile** (bkz. §6) | — | — | ❌ | D |

---

## 2. Protokol aileleri

### 2.1 Airoha RACE over HID (Audeze Maxwell/Maxwell 2, Turtle Beach Stealth 600 Gen 2 USB ve Gen 3 PC, AKG N9, Skullcandy PLYR, Endorfy Viro)

En değerli ekleme: **tek okuyucu birçok marka**yı kapsıyor. Hepsi Airoha AB156x çipi.

- Koleksiyon: usage page **0xFF13**, usage **0x0001** (arayüz numarasına göre değil, page/usage'a göre seç).
  Raporlar 62 bayt (rapor kimliği dahil). Çıkış rapor 0x06, giriş rapor 0x07.
- Yazma (WriteFile, 62 bayt, sıfır dolgulu):
  `06 <race_len> <rcpt> <RACE baytları…>`
  - `rcpt` = **0x80** → alıcı isteği kulaklığa iletir; 0x00 → alıcının kendisi / kabloyla bağlı kulaklık.
  - Turtle Beach Gen 3 belgelerinde 2. ve 3. bayt `len_lo len_hi` diye anlatılıyor; 3. bayt 0x80 "relay" bayrağı
    olarak da kullanılıyor (tb-stealth600: "len_hi or 0x80 = OTA/relay"). Uygulamada aynı şey.
- Okuma: **`HidD_GetInputReport` ile rapor 0x07** (ReadFile değil). `buf[1]` = bu rapordaki yeni RACE bayt sayısı;
  **0 ise "henüz yeni bir şey yok"** — geri kalan baytlar eski artıklardır, yok sayılmalı. RACE akışı `buf[3]`'ten başlar;
  bir rapor birden çok paket, bir paket birden çok rapor taşıyabilir. Kulaklık ~60–120 ms'de cevaplar; 50–60 ms
  aralıkla ~1–1,5 sn yokla.
- RACE paketi: `05 <tip> <len16 LE> <id16 LE> <yük>`; tip 5A=istek, 5B=cevap, 5C=bildirim, 5D=asenkron sonuç;
  len = id (2) + yük.
- **Pil isteği (salt okuma):** RACE `05 5A 03 00 D6 0C 00` → tam rapor:
  `06 07 80 05 5A 03 00 D6 0C 00` + sıfır dolgu.
- Cevap: önce onay `05 5B 03 00 D6 0C <durum>` (durum 00 = tamam; bu **yüzde değildir**, 0 % sanılmasın), sonra
  `05 5D 05 00 D6 0C 00 00 <yüzde>` → yüzde, RACE paketinin 8. baytı (0..100).
- Kapalı kulaklık: cevap gelmez (zaman aşımı) → kapalı. **Audeze tuzağı:** kulaklık bağlı değilken alıcı eski
  değeri döndürmeye devam eder; HaloBattery alıcının ürün dizesine bakıyor: `"Audeze Maxwell Dongle"` = kulaklık
  yok, `"Audeze Maxwell HID"` = bağlı (Xbox: `"Audeze Maxwell XBOX Dongle"`).
- **Takılı alıcı:** bazen alıcı her isteğe boş çerçeve (`07 00 80 00 …`) döner; çıkarıp takmadan düzelmez
  (HeadsetControl #573, #460). "Uyku" ile karıştırma.
- Şarj bilgisi yok; Maxwell'de kabloyla (4B1A/4B1E) cevap gelmesi = şarjda.
- Turtle Beach Stealth 700 Gen 3'te `0CD6` **durum 02** döndü (PaulRichez); o modelde CoAP yolu (2.2) gerekli.
  Stealth 600 Gen 3 PC'de (224C) `0CD6` + rcpt 0x80 çalışıyor (tb-stealth600 `info()`: `b[6]==0` ise `b[8]`).
- Kaynaklar: HeadsetControl `audeze_maxwell_device.hpp`, `audeze_maxwell.hpp`, `audeze_maxwell2.hpp`
  (https://github.com/Sapd/HeadsetControl/tree/master/lib/devices); Mysterion0713/Turtle-Audio-Hub README
  (Stealth 600 Gen 2 USB tablosu); Jcbeleno/tb-stealth600 `tb600.py`; HaloBattery `docs/protocols.md`
  (AKG, Endorfy, Skullcandy, Audeze); krisgfx9 `src/drivers/audeze.cpp`. Güven: Maxwell **Y**, diğerleri O/D.

**ASLA gönderme (Airoha/Turtle Beach):**
- Eski HeadsetControl Maxwell başlatma dizisindeki `… 5A 05 00 00 09 25 00 7A` paketi = **parametre 0x25'e 0x7A
  yazma**; Maxwell'in sol/sağ dengesini kalıcı bozdu, yalnız fabrika ayarına dönüşle düzeldi (HeadsetControl
  #561, #577). Yalnız tek `0CD6` sorgusu yeterli.
- `05 5A … 00 09 …` (write key), `82 2C …` (write parameter) — ayar yazar.
- RACE `0x1101` = uygulama tuşu: 25 = **yeniden başlat**, 149 = **fabrika ayarı** (tb-stealth600).
- RACE `0x0CCE` HID uç noktasını kilitliyor (Turtle-Audio-Hub). `0x04xx` (depolama), `0x1Cxx` (yazılım güncelleme)
  komutları; verici "slot" temel anahtarlarına yazmak kulaklığın eşleşmesini siliyor (stealthbar).
- Turtle-Audio-Hub'ın Xbox GIP alıcıyı (10F5:004C) HID moduna geçiren WinRT komutu (`0x1B`, `01 02 03 04 09`) bir
  **mod değişikliği**dir — gönderme.

### 2.2 Turtle Beach CoAP-over-RACE (Stealth 700 Gen 3, Stealth Pro II, Atlas Air, Stealth 600 Gen 3)

Aynı taşıma (2.1), ama pil RACE `0x9902` içinde tünellenen **CoAP** (RFC 7252) kaynağından okunur.

- Stealth 700 Gen 3 (2250/2251/2253/2262) — Swarm II'nin her yoklamada yaptığı:
  1. CoAP istemcisini aç: RACE `05 5A 02 00 42 99` → rapor `06 06 00 05 5A 02 00 42 99`. **⚠️ Bu bir çalışma
     zamanı modu açar**; kalıcı ayar değil, Swarm II her yoklamada gönderiyor (PaulRichez: "nothing on the device
     is written or reconfigured"). ~300 ms bekle, kuyruğu boşalt.
  2. `GET /GSI`: RACE `05 5A 0A 00 02 99 40 01 00 01 B3 47 53 49` (CoAP: ver1 CON, TKL 0, GET, msgid 0001,
     Uri-Path "GSI").
  3. Cevaplar (birden çok `05 5B/5D … 02 99` parçası) birleştirilir; `0xFF` işaretinden sonra JSON:
     `{"OR":"GSI","KVP":{… "230":"1", "240":"<yüzde>", "250":"0" …}}`.
     - `"240"` = pil %, **255 = bilinmiyor** (pil yeni değiştirildiyse). `"230"` = kulaklık bağlı. `"250"` = şarj —
       Stealth 700 Gen 3'te kabloda da "0" kaldı (güvenilmez), Pro II'de çalışıyor.
     - `"220"` = kullanıcının verdiği kulaklık adı → **kişisel veri, depoya/loga yazma.**
- Stealth Pro II / Atlas Air / Stealth 600 Gen 3: istemci açma yok; doğrudan Observe'lu GET:
  - HaloBattery `AskGsi`: `06 18 00 05 5A 14 00 02 99 48 01 44 14 04 00 00 00 00 00 00 00 61 00 53 47 53 49` +
    dolgu (CoAP TKL=8, GET, Observe=0, Uri-Path "GSI"). Önce aynı biçimde `SInf` istiyor (`… 53 49 6E 66`).
  - **⚠️ Observe=0 bir abonelik kaydıdır**: kulaklık değişiklikleri sonra kendiliğinden itmeye başlar; ayar
    değiştirmez. Kulaklık yeniden başlayınca abonelik düşer.
  - Stealth 600 Gen 3'te pil anahtarı için çelişki var: tb-stealth600 `"240"`, Ennosuke/stealth600_soc `"2a0"`
    diyor; stealthbar'a göre `"2a0"` = **sistem ses düzeyi**. `"240"` doğru görünüyor; 224C için zaten RACE `0CD6`
    daha basit.
- Stealth 600X Gen 3 (2232): HaloBattery bilerek kapattı (değişimin cevap verdiği doğrulanmadı).
- Kaynaklar: https://github.com/PaulRichez/halobattery-stealth700/blob/HEAD/docs/protocol.md,
  krisgfx9 `src/drivers/turtlebeach.cpp`, HaloBattery `TurtleBeachProvider.Tables.cs`,
  https://github.com/Ronll/stealthbar (README, Pro II PID listesi), Jcbeleno/tb-stealth600 `tb600.py`.
  Güven: 700 Gen 3 **Y**, Pro II O (yalnız 2283 test), Atlas Air O (bir kullanıcı doğruladı).

### 2.3 Sony INZONE "HCI-over-HID" (H5, H9 II, Buds) ve seri (H9/H7 1. nesil)

- Koleksiyon: page **0xFF04** (H9 II: usage 0x0001, MI_05; H5: HeadsetControl 0x0002 der, kris/Halo 0x0001,
  MI_05 der → page FF04 ve OutputReportByteLength ≥ 64 ile seç). Rapor 0x02, 64 bayt.
- Pil isteği (WriteFile, 64 bayt):
  `02 0C 01 00 FC 08 96 C3 41 04 01 <tid_lo> <tid_hi> <sum>` + sıfır dolgu
  - `41` = adres (hedef 4 = kulaklık, kaynak 1 = PC); `04` = EID_BATTERY_INFO; `01` = GET.
  - `sum` = `buf[6]..buf[12]` toplamının düşük baytı. Örnek tid=0x0001 → `A0`.
  - tid 0 ve 1 kullanma: alıcının kendi itmeleri tid=1 taşır.
- Cevap (ReadFile): `02 0E 04 FF 0B 00 96 C3 14 04 10 <tid_lo> <tid_hi> <şarj> <yüzde> <sum>`
  - `buf[13]` = şarj (0 pil, 1 şarjda), `buf[14]` = % (0..100; **0xFF = kulaklık kapalı**), `buf[15]` = toplam
    (`buf[5]..buf[14]`). tid ve toplam eşleşmeli: INZONE Hub açıksa onun cevapları da aynı kanala düşer.
  - Gerçek örnek (HaloBattery, H5): `02 0e 04 ff 0b 00 96 c3 14 04 10 02 01 00 32 b6` → %50, pilde.
- H9 II için ikinci yol (HaloBattery/zoneout): `02 0C 01 00 FC 08 96 C3 41 06 01 01 00 A2` → cevapta bayt 9 = 0x06,
  bayt 14 = şarj, bayt 15 = %. HeadsetControl H9 II'de de EID 0x04 kullanıyor; tek yol yeterli.
- **Buds (0EC2):** aynı GET; cevap yükü `[durum][%]` ×3. HeadsetControl pasif dinliyor: rapor `02` ve
  `buf[1]=0x12, buf[2]=0x04` olan raporda `buf[14]`, `buf[16]` kulaklıklar, `buf[18]` kutu (0..100). **Sol/sağ
  sırası çelişkili** (HeadsetControl: 14=sağ; kris + iki Buds tepsi projesi: sol önce). 0xFF = tomurcuk kutuda; iki
  tomurcuk da kutudaysa alıcı cevap vermez. Gösterilecek değer = ikisinin küçüğü, bu yüzden sıra önemsiz.
- **H9 / H7 1. nesil (054C:0E53):** HID yok; alıcının **USB CDC seri portu** (MI_06, `usbser.sys` → COMx).
  Aynı çerçeveler rapor kimliği/uzunluk öneki olmadan: başlatma `01 00 FC 08 96 C3 21 01 01 01 00 7D`,
  `01 00 FC 08 96 C3 41 02 01 01 00 9E` (ikisi de GET), sonra `01 00 FC 08 96 C3 41 04 01 01 00 A0`; cevap 14 bayt
  `04 FF 0B 00 96 C3 14 04 …`, bayt 11 = şarj, bayt 12 = %. DTR/RTS açık. Baud çelişkili: janit88/InZoneH9Tray
  115200, kris 460800 (CDC'de çoğu zaman önemsiz). **INZONE Hub açıkken port meşgul.** .NET Framework
  `System.IO.Ports.SerialPort` ile yapılabilir (NuGet gerekmez). H7'nin aynı PID'i kullandığı **doğrulanmadı**.
- Ayar yazan EID'ler (SET, tip 02): 0x21/22/23/24 ses, 0x41/42/43 ANC, 0x63, 0x81, 0x84 — **gönderme.**
- Kaynaklar: HeadsetControl `protocols/sony_inzone_protocol.hpp`, `sony_inzone_h5.hpp`, `sony_inzone_h9_ii.hpp`,
  `sony_inzone_buds.hpp`; https://github.com/Cinnabarz/InzoneBattery (`src/InzoneHid.cs`, MIT, H5'te doğrulanmış);
  https://github.com/janit88/InZoneH9Tray; lyzlcw/INZONE-Headset-BatteryTray `PROTOCOL_DISCOVERY.md`; HaloBattery.
  Güven: H5/H9 II **Y**, Buds Y, H9 1. nesil O.

### 2.4 Sony PULSE 3D / PS Gold / Platinum (pasif B0 raporu)

- 054C:0D5E (PULSE 3D), 12BA:0035 (Gold CUHYA-0080), 12BA:0050 (Platinum). MI_03, koleksiyon **FF01:0020**.
- **Alıcı hiçbir sorguya cevap vermez**; yalnız bir şey değişince (açma/kapama, tuş, şarj kablosu, ~saatte bir pil
  adımı) 8 baytlık giriş raporu **0xB0** iter: `B0 VV CC LL FF .. 11 00`
  - `buf[3]` = pil 0..100 (10'luk adım) ya da **0x80 = şarjda**; `buf[4] & 0x08` = kulaklık bağlı.
- Windows, tutamaç açık değilken gelen giriş raporlarını atar → PilMonitor'ün `HidListeners` mimarisine uygun:
  koleksiyonu açık tutan salt-okuma dinleyici, son değeri sakla. kris başlangıçta bir kez
  `HidD_GetInputReport(0xB0)` deniyor; HeadsetControl "istemenin bilinen yolu yok, çıkış rapor 0xB1 yazmayı
  reddediyor" diyor → GetInputReport'un taze değer verdiği **doğrulanmadı**.
- HeadsetControl #635: Linux ve Windows 11'de pasif okumada 20 sn boyunca hiçbir rapor gelmedi (açık sorun).
- Kaynaklar: HeadsetControl `sony_pulse_3d.hpp`; krisgfx9 `sony_pulse3d.cpp` (Gold/Platinum için counter185
  hid-playstation-headset). Güven: O (PULSE 3D), D (Gold/Platinum).

### 2.5 PlayStation Link adaptörü (PULSE Elite, PULSE Explore)

- 054C:0ECC, MI_03, FF01:0020, 64 baytlık **feature** raporlar. Yalnız `HidD_GetFeature` — tamamen salt okuma.
  - `0x82` → `buf[1]` = 1 ise kulaklık bağlı; **PULSE Elite: `buf[3]` = pil 0..15** (yüzde ≈ ×100/15).
  - `0xA0` → `buf[1]`'den itibaren ASCII cihaz adı ("PULSE Elite" / "PULSE Explore") — modeli ayırt etmek için.
  - `0xB0` → **PULSE Explore: `buf[55]`** iki nibble (düşük = sol, yüksek = sağ, 0..15). Küçüğünü göster.
  - Şarj ve kutu seviyesi çözülmemiş.
- Kaynaklar: HaloBattery `PsLinkProvider.cs` / `docs/protocols.md` ("PULSE Elite", "PULSE Explore");
  https://github.com/Jprnp/pslink-libusb (`app/PulseTray/WinUsbDevice.cs`); BatteryHub `playstation_link.cpp`.
  Güven: Elite O (yalnız tam şarjda okundu), Explore D.

### 2.6 JBL Quantum HIDV1 (350, 360, 610, 800, 810, 910) — feature GET

- Yalnız iki **feature GET** (`HidD_GetFeature`), hiçbir şey yazılmaz:
  - **0x68** → `buf[1]` = 1 kulaklık açık/bağlı, 0 kapalı.
  - **0x49** → `buf[1]` = pil % (0..100; 350'de 5'lik adım). Alıcı, kulaklık kapalıyken son değeri tutar → önce 0x68.
- **Firmware tuzağı ("floor-fallback"):** uygulanmamış bir rapor kimliği istenirse bir önceki uygulanmış kimliğin
  verisi döner → **`buf[0]` istenen kimliğe eşit değilse yok say.** Fazla uzun istenirse kuyruk baytları çöp.
  Windows'ta tampon uzunluğu koleksiyonun FeatureReportByteLength'i olmalı; Quantum 800 64 bayt bildiriyor.
- Koleksiyon seçimi (kris): 350 → MI_03, 0001:0000; 360 → MI_05, 0001:0001 (Halo) ; 610/800/810/910 → MI_05,
  feature uzunluğu ≥ 2 olan koleksiyon (810/910: FF13:0001, 800: FF00:0001).
- 910 için çelişki: kris "GET 0x49 çalışıyor (issue #4222)" diyor; HaloBattery 910'da yalnız **itilen** giriş
  raporu `08 <yüzde>`'yi dinliyor (yalnız şarja takınca geliyor). İkisi de salt okuma; önce GET dene.
- **ASLA dokunma:** rapor kimlikleri **0xF0, 0xF1, 0xF4, 0xF5, 0xF6, 0x9A** (QuantumEngine: şüpheli DFU kanalı);
  0x46 (ANC), 0x4B-0x4D (ışık), 0x5D (sidetone) SET'leri; yalnız RING bölgeli modellere ait ışık efektleri LOGO
  modelinde firmware'i çökertiyor (Tymon3310 §8).
- Kaynaklar: https://github.com/sidmax7/QuantumEngine (`quantum-linux/crates/jbl-quantum/src/protocol.rs`,
  `models.rs`, 810'da doğrulanmış); https://github.com/Tymon3310/jbl-quantum-linux (`docs/QUANTUM610_PACKETS.md`,
  canlı `49 5a` = %90; `docs/QUANTUM_LINEUP.md` PID listesi); krisgfx9 `jbl.cpp`; HaloBattery.
  Güven: 810/610 **Y**, 350/360/800/910 O.

### 2.7 JBL Quantum HIDV3 (520 / 650 / 850 / 950 ve X sürümleri)

- Koleksiyon page **0xFF12** (giriş 0x86, çıkış 0x87, feature 0x88; 64 bayt).
- İstek (`HidD_SetFeature`, rapor 0x88, FeatureReportByteLength'e sıfırla doldur):
  `88 00 DD 01 00 01 00 02 00 0D 00` — tanımlayıcı DD00 = cihazın kendisi, komut 0001 = "get device info", 1 paket,
  indeks 0, yük = özellik kimliği **0x000D (pil)**. Bir SET_FEATURE ama anlamı **sorgu**.
- Cevap (ReadFile, giriş 0x86): `86 00 DD 01 00 01 …`; `buf[10] & 0x80` = hata; `buf[11..12]` = `0D 00`;
  `buf[13..14]` = boyut (0 ise boş, atla); **`buf[15]` = değer: bit 7 şarj, bit 0–6 yüzde.** 800 ms içinde cevap
  yoksa kulaklık kapalı.
- PID'ler (alıcı / kulaklık-kablo): 520 218D/218E, 520X 21A7/21A9, 650 2125/2126, 650X 213B/213D,
  850 219A/219B, 950 2127/2128, 950X 213E/2140. (QuantumEngine'de 850 için 2199+219A "HID", 950 için 2186
  ek HID PID'i de geçiyor — doğrulanmadı.)
- Kaynak: krisgfx9 `jbl.cpp` (JBL QuantumENGINE 2.9.4'ten, Quantum 650 alıcısında denenmiş); HaloBattery
  (`jbl_hidv3.json`, donanımda denenmedi). Güven: O.

### 2.8 Jabra GN Protocol (GNP) — Link 380/390 dongle ve USB'deki Evolve2/Evolve3

- Koleksiyon page **0xFF00**, usage 0x05 (Link 390, Evolve3 75) ya da 0x01 (Link 380, Evolve2 65 Flex), MI_03,
  rapor **0x05**, 64 bayt.
- GET (WriteFile): `05 <dst> 00 <seq> 46 12 02` + sıfır dolgu
  - dst = **0x04** (dongle arkasındaki kulaklık) ya da **0x08** (kabloyla takılı kulaklık); 0x46 = tip GET(1)<<6 | len 6.
- Cevap (ReadFile): `buf[0]=05`, `buf[3]` = aynı seq, `(buf[4] >> 6) == 3` (RESPONSE); `buf[5] == 0xFE` ise NAK,
  `buf[6]` sebep: **0xF3/F4/F5 = kulaklık kapalı/menzil dışı**, 0xF6/0xFF = desteklenmiyor.
  - Yük `buf[7]` = bayraklar (bit0 şarj, bit1 düşük, bit6 hızlı şarj; bit7 = kulak içi modellerde tek tek seviyeler
    izliyor), **`buf[8]` = yüzde**.
- İsim: GET `02/00` → `[n][UTF-8]` — kişisel olabilir, yalnız model adı için kullan, kaydetme.
- DECT tabanları (Engage 65/75, PRO 9xx, GO 6400, Link 400…) farklı adresleme (taban 08, kulaklık 0x10) — kris bilerek
  dışarıda bırakıyor.
- Kaynaklar: HeadsetControl `protocols/jabra_gnp_protocol.hpp` (Windows'ta Link 390 0x2E51 + Evolve3 75 ile
  doğrulanmış), `jabra_link_380/390.hpp`, `jabra_evolve2_65_flex.hpp`, `jabra_evolve3_75.hpp`; krisgfx9 `jabra.cpp`
  (Watchdog0x/jabridge'den). Güven: **Y**. Not: depodaki `detect.ps1` zaten `0B0E = Jabra` vendor adını biliyor.

### 2.9 Poly / Plantronics BT600, BT700

- 047F:02EE (BT600; HaloBattery/kris 02F7'yi de sayıyor), 047F:02E6 (BT700). MI_03, **FFA2:0003**, rapor 0x07
  (çıkış BT600'de 64, **BT700'de 504 bayt** — kısa yazma reddediliyor).
- Çerçeve: `07 01 01 10 <len> <addr> 00 00 <op> <grp> <item> <değer…>`; addr 0x00 = dongle, 0x20 = kulaklık;
  cevaplarda 0x00 / 0x02.
- **⚠️ Oturum açma gerekli** (Windows yığınının takılınca yaptığı): (BT600'de) çıkış raporu `06 01`, sonra dongle'a
  HELLO `07 01 01 10 07 00 00 00 01 01 02`, sonra kulaklığa HELLO `07 01 01 10 07 20 00 00 01 01 02`
  (ack op 0x08; ardından gelen katalog parçalarını atla). Ayar yazmaz, idempotent; ama "yalnız GET" değildir.
- Pil GET: `07 01 01 10 06 20 00 00 02 0A 1A` → cevap `07 01 01 10 LL 02 00 00 03 0A 1A <seviye> <seviye_sayısı>
  <şarj> <dk_hi> <dk_lo> 01`: `buf[11]` seviye, `buf[12]` sayı (0 dahil, ör. 0x0B), `buf[13]` şarj.
  **Yüzde = seviye × 100 / (sayı − 1)** (Poly'nin kendi formülü; 7 → %70 doğrulanmış). Dakika = kalan konuşma süresi.
- Kulaklık kapalıysa HELLO ve GET cevapsız kalır → zaman aşımı = kapalı.
- SET op 0x05 ve 0x9A feature kanalı (olay kuyruğu "pop" eder) — gönderme.
- Kaynaklar: HeadsetControl `protocols/poly_protocol.hpp`, `plantronics_bt600.hpp`, `plantronics_bt700.hpp`
  (Windows 11'de BT700 + Voyager Focus 2 ile doğrulanmış); HaloBattery (#328 donanım onayı). Güven: **Y**.
- Poly kulaklık doğrudan PC Bluetooth'una bağlıysa Windows pil özelliği muhtemelen gösterir (HFP) — doğrulanmadı.

### 2.10 EPOS H3PRO Hybrid

- 1395:0303 (alıcı), 1395:0101 (kablo). MI_03, **FFFF:0001**, rapor 0x01, 107 bayt (kimlik + 106).
- Çerçeve (16 bit LE alanlar): `01 EB FE 01 00 04 00 <hedef16> <yük_uzunluğu16> <crc16> <yük…>`
  - hedef 0x0001 = takılı cihaz (alıcı ya da kablodaki kulaklık), 0x0005 = alıcı arkasındaki kulaklık.
  - CRC = CRC-8 (polinom 0x07, başlangıç 0xFF) yük üzerinde, 16 bite genişletilmiş.
  - Yük = 16 bit sözcükler: grup, komut, değerler.
- Önce (yalnız alıcıda) bağlantı: hedef 0x0001, grup/komut **01/09** → değer 1 = kulaklık bağlı, 0 = kapalı.
- Pil: hedef 0x0005 (alıcı) / 0x0001 (kablo), **12/03** → tek değer = yüzde (20'lik adımlarla görülmüş).
  Cevap hedefi = istek hedefi − 1 (0x0004 / 0x0000); alıcı kulaklık kapalıyken isteği 0x0001 hedefiyle cevapsız döner.
  Cevap ofsetleri: `buf[5..6]` tip, `buf[7..8]` hedef, `buf[9..10]` uzunluk, `buf[11..12]` CRC, `buf[13..14]` grup,
  `buf[15..16]` komut, `buf[17..18]` = değer (yüzde).
- Yazan komutlar: 0A/0B (sidetone), 0A/11 (gürültü), 01/1F (uyku) — gönderme.
- Kaynak: HeadsetControl `epos_h3pro_hybrid.hpp` (EPOS Gaming Suite yakalamalarından; PR #631). Güven: O.

### 2.11 EPOS / Sennheiser GSP 370 — seri port

- 1395:009A. HID arayüzü (3) yalnız medya tuşu; ayarlar **CDC ACM seri port** (arayüz 4), 921600 baud.
- İstek `01 9C FC 00` → cevap `04 0E <len> 01 9C FC <durum> <yüzde>`; durum 0x0C = kulaklık kapalı.
  Araya giren `04 E9 00`, `04 E8 00` olaylarını atla. 0xA0–0xA2 sidetone yazar — gönderme.
- HeadsetControl bunu yalnız Linux'ta destekliyor (Windows'ta port bulma yazılmamış). PilMonitor'de COM portu
  `VID_1395&PID_009A&MI_04` ile bulup `SerialPort` açmak mümkün; **Windows'ta denenmedi**, EPOS uygulaması portu
  tutuyor olabilir.
- Kaynak: HeadsetControl `sennheiser_gsp370.hpp`. Güven: O.

### 2.12 Lenovo Wireless VoIP Headset

- 17EF:A07D, MI_03, **FF07:0222**, 61 baytlık mesajlar.
- İstek: `HidD_SetFeature` rapor **0x24**, `24 01` + sıfır (komut 0x01 = durum, yük yok). Ayar komutları
  `24 <cmd> 01 <değer>` biçiminde (01 = yaz); durum isteğinde yük yok → okuma olduğu **çıkarım** (HeadsetControl
  yazarının adlandırması "STATUS_CMD").
- Cevap (ReadFile, giriş **0x27**): `buf[1]` = 0x01, `buf[2]` ≠ 0 ise kulaklık alıcıya bağlı değil, **`buf[7]` = yüzde**.
  Şarj bilgisi yok.
- Kaynak: HeadsetControl `lenovo_wireless_voip.hpp`. Güven: O. **Legion H600/H700 için kaynak yok** (aynı protokol
  olduğu doğrulanmadı).

### 2.13 ROCCAT Syn Max Air (Turtle Beach "Stellar Wireless" alıcısı)

- 1E7D:3A3F, MI_00, **FF00:0001**, **numarasız** 64 baytlık giriş/çıkış.
- Windows yazma: `00 8A 07 06 01` + sıfır (65 bayt). Cevap (Windows ReadFile, `buf[0]=00`):
  `00 8A 83 06 02 <kademe> 00 <mV_lo> <mV_hi> <mV2_lo> <mV2_hi> <şarj>`
  - `buf[1]=0x8A` cevap etiketi (E0–E6 olay raporlarını atla), `buf[5]` = kaba seviye 0..5 (şarjda 6),
    `buf[7..8]` = hücre gerilimi mV (LE, 20 mV çözünürlük), `buf[11]` = 1 şarjda/dock'ta.
  - Yüzde, tek cihazda ölçülmüş gerilim eğrisinden: 4080 mV ≈ %100, ~3500–3660 mV ≈ %0; şarjdayken gerilim
    anlamsız → "şarjda" göster; ≥4180 mV şarjda = dolu; <3000 mV = ölçüm değil. Basit yol: `buf[5]×20` %.
  - 1,5 sn cevap yok = kapalı/uykuda.
- kris'e göre Turtle Beach Stealth 600/700 **Gen 2** alıcıları da aynı düzende — **doğrulanmadı**, PID verilmedi.
- Kaynaklar: krisgfx9 `roccat.cpp` (ROCCAT Swarm USBPcap yakalaması), HaloBattery `RoccatProvider.cs`. Güven: O.

### 2.14 "55 65" ailesi (ucuz 2.4 GHz kulaklık çipleri: FIFINE, AULA, MCHOSE, ATK, XIBERIA, VGN)

- Ortak biçim: vendor koleksiyon (çoğu **FF90:0001**), rapor **0x55**, 64 bayt.
  İstek `55 65 01 00` (+sıfır) → cevap `55 65 <yüzde> <durum>`.
  - FIFINE HT6 (3142:00C3): durum 3 = şarjda; cevapta `buf[1] == 0x0A` = kulaklık kapalı, `buf[3] == 0x1A` = bağlantı
    koptu. (HeadsetControl `fifine_ht6.hpp`, Linux + Windows, gerçek cihazda doğrulanmış.)
  - MCHOSE X9 / V9 Turbo+ / ATK N9 V2: durum 02 pilde, 03 şarjda, 04 dolu, 1A kulaklık yok; `55 0A …` = kapalı.
  - AULA A7Pro (38A6:0001): `55 65 01`; durum 00 = kabloda, 02 = pilde.
  - XIBERIA (36F9): `55 65 00 00` → `buf[3]` = % (1..100; `55 65 00 00` = isteğin yankısı, okuma değil); ya da
    `55 10 01` → `buf[4]==1` iken `buf[7] & 0x7F`.
  - VGN OMNISOUND (372E:10BB): `55 65 01` → `55 65 <yüzde>` ya da numarasız `65 <yüzde>`.
- MCHOSE V9 Pro 2 (3837:6011) farklı: FF07:0222, rapor 0x55, `55 AA 01 00 01 00 01 0B 00 …` →
  cevap gövdesi `[varlık][şarj<<7 | yüzde]`; varlık 0 = kapalı/uyku. Aynı gövde bildirim 0x22 olarak da gelir.
- **ASLA genel tarama yapma:** FIFINE'de `55 05 00` = **flash'a kaydet**, `55 0C/02/03/04/01` LED motoru; ve
  bkz. §6 Actions ATS28xx: aynı rapor 0x55'e yazmak bazı alıcıları **ADFU önyükleyicisine** sokuyor.
  Yalnız tabloda adı geçen, doğrulanmış VID:PID'lere gönder.
- Kaynaklar: HeadsetControl `fifine_ht6.hpp`; krisgfx9 `hub_5565_headsets.cpp`, `aula_headset.cpp`,
  `headset_chips.cpp`, `mchose_headset.cpp`; HaloBattery. Güven: FIFINE O-Y, diğerleri O/D.

### 2.15 Bonus (kapsamdaki markalar değil ama aynı aileden)

- **Alienware AW920H** (413C:A515, MI_05, FF13:0001, 62 bayt): yaz `06 C0 0A 00` + sıfır; cevap
  `07 C0 0A 09 00 <bağlı> <yüzde> <şarj> <kritik> … <kritik_yüzde>`: `buf[13]` = `buf[3..12]` XOR; `buf[6]` ≠ 0;
  `buf[8]==1` ise yüzde `buf[11]`'de, değilse `buf[6]`; `buf[7]==1` şarj. ~%1 sorgu düşüyor → 600 ms'de 3 deneme.
  BT kimliği 413C:A514 → Windows BT pili. (HaloBattery ← BatteryHub; D)
- **Fractal Design Scape** (36BC:0001 alıcı, 36BC:2001 kablo; FF00:0001, 64 bayt, rapor 0x02):
  GET_DEVICE_STATE 0x21 önce alıcı tipi 0x11'e (yük bayt 4 = 1 bağlı), sonra kulaklık tipi 0xF1'e (yük bayt 15 = %,
  bayt 23 = 1 kabloda). Tam bayt dizisi HaloBattery belgesinde yok → kaynak koduna bakılmalı. (D)

---

## 3. Genel HID pil kullanımları (standart, marka bağımsız)

**Ne:** USB HID'de iki standart pil alanı var:
- Generic Device Controls page **0x06**, usage **0x20 "Battery Strength"** (giriş ya da feature raporunda).
- Battery System page **0x85**, usage **0x65 "Absolute State Of Charge"**; şarj bitleri 0x85:0x44 Charging,
  0x45 Discharging, 0x46 Fully Charged, 0xD0 AC Present.

**Linux ne yapıyor** (`drivers/hid/hid-input.c`): 0x06:0x20'yi giriş raporlarında ve **feature raporlarında**
(`hidinput_setup_battery(..., HID_FEATURE_REPORT, ...)`) arar, 0x85:0x65'i giriş raporlarında; değeri
LogicalMin/Max'a göre ölçekler (0x85:0x65 zaten yüzde), `HID_REQ_GET_REPORT` ile sorar ve `power_supply` olarak
yayınlar. Sorun çıkaran cihazlar için tırnak listesi var: `HID_BATTERY_QUIRK_IGNORE` (Elan dokunmatik ekranlar
"yok" pil bildirir), `AVOID_QUERY` (XP-Pen tabletler — sorgulamak sorun çıkarıyor), `PERCENT` (Apple: 0..255
bildirip yüzde gönderir), stylus'lar hiç sorgulanmaz.
Kaynak: https://github.com/torvalds/linux/blob/master/drivers/hid/hid-input.c (satır ~353-410 tırnaklar,
~1325-1345 eşleme, ~2040-2060 feature taraması).

**Windows:** Windows bu kullanımları USB kulaklıklar için kendisi yayınlamaz (Ayarlar'daki yüzde yalnız Bluetooth:
HFP / GATT Battery Service → `DEVPKEY_Bluetooth_Battery`; PilMonitor zaten bunu okuyor). Windows'un `hidbatt`
sürücüsü yalnız Power Device (UPS, page 0x84/0x85) cihazlarına bağlanır → böyle bağlanmış bir cihaz
`GUID_DEVICE_BATTERY` ile `IOCTL_BATTERY_QUERY_*` üzerinden de okunabilir (kris `hid_battery_class.cpp`, QCY H3 Pro
3654:4A55 için; donanımda doğrulanmadı).

**PilMonitor için genel okuyucu (öneri, salt okuma):**
1. Her HID koleksiyonunda `HidP_GetValueCaps(HidP_Feature)` ve `(HidP_Input)`; UsagePage 0x06/Usage 0x20 ya da
   0x85/0x65 ara.
2. Feature ise `HidD_GetFeature`, giriş ise `HidD_GetInputReport` (buf[0] = caps.ReportID, uzunluk =
   Feature/InputReportByteLength); `HidP_GetUsageValue` ile değeri al; LogicalMax > LogicalMin ise ölçekle.
   Apple (05AC) değer ≤ 100 ise doğrudan yüzde.
3. Aynı rapordan 0x85:0x44/0x46/0xD0 ile şarj.
4. **Atlanacaklar:** page 0x0D (digitizer) koleksiyonu olan cihazlar — kris #232: bir XP-Pen Deco Fun S'nin pil
   raporunu yoklamak **Y eksenini ters çevirdi**; page 0x84/0x85 üst koleksiyonlu UPS/güç kaynakları; zaten
   Bluetooth pil özelliği okunan aynı ContainerId; bildirilen ama kullanılmayan alan **0** okunur (MAONO PD200W:
   mikrofon kapalıyken %0) → 0'ı "bilinmiyor" say.
- Kaynak: krisgfx9 `generic.cpp` (`PollGenericHid`, `ReadHidCharge`); HaloBattery `HidBatteryProvider.cs`.
- **Hangi kulaklıklar bu alanı veriyor?** Belgelenmiş kulaklık örneği bulamadım. HaloBattery, Actions ATS28xx
  alıcılarında (Dark Project HS6 PRO, Baseus) **0x06:0x20 olmadığını**, MAONO alıcısında alanın olup 0 okuduğunu
  belirtiyor. Telefon/kulaklık page 0x0B'de pil kullanımı yok. Yani genel okuyucu ucuz bir "yedek" — hangi
  kulaklığı yakalayacağı **doğrulanmadı**; detect.ps1'e bu alanı listeleyen bir tanı satırı eklemek ilk adım olabilir.

---

## 4. PilMonitor'e uygulama notları

- **Yazma yolları üç türlü:** (a) WriteFile çıkış raporu (Sony 0x02, Jabra 0x05, Poly 0x07, EPOS 0x01, Airoha 0x06,
  ROCCAT numarasız, 55-ailesi); (b) `HidD_SetFeature` (JBL HIDV3 0x88, Lenovo 0x24); (c) hiç yazmadan
  `HidD_GetFeature` (JBL HIDV1, PS Link) ya da pasif dinleme (PULSE 3D, INZONE Buds, JBL 910 itmesi).
- **Okuma:** Airoha/Turtle Beach → `HidD_GetInputReport(0x07)` yoklama; diğerleri ReadFile (zaman aşımlı) ve
  kendi cevabını süz (AGENTS.md tuzağı: Windows her giriş raporunu açık bütün tutamaçlara verir — INZONE Hub,
  Swarm II, Jabra Direct açıksa onların cevapları da gelir; tid/seq/etiket eşleştir).
- **Seri portlu iki cihaz** (INZONE H9/H7 1. nesil, EPOS GSP 370): `System.IO.Ports.SerialPort` .NET Framework 4'te
  var; COM adı `HKLM\SYSTEM\CurrentControlSet\Enum\USB\VID_054C&PID_0E53&MI_06\…\Device Parameters\PortName`
  ya da WMI `Win32_PnPEntity` ile bulunur. Üretici uygulaması açıkken port meşgul → "uygulamayı kapatın" notu.
- **Cihaz başına hata yakalama** ve kısa bütçe: Airoha ~1,5 sn, Turtle Beach CoAP ~1–3 sn, Poly HELLO + GET ~1 sn,
  ROCCAT 1,5 sn. `Monitor.Sources`'a adlı kaynak olarak eklenmeli (paralel).
- detect.ps1 destek tablosuna eklenecek VID adları: `3329 = Audeze`, `0ECB = JBL/Harman`, `047F = Plantronics/Poly`,
  `1395 = EPOS/Sennheiser`, `17EF = Lenovo`, `3142 = FIFINE`, `12BA = Sony (PS lisanslı)`. (`10F5`, `1E7D`, `0B0E`,
  `054C` zaten var.)

---

## 5. Öncelik önerisi (değer / risk)

1. **Airoha RACE okuyucusu** (Audeze Maxwell 1/2, TB Stealth 600 Gen 2 USB + Gen 3 PC, AKG N9, Skullcandy PLYR,
   Endorfy Viro) — tek salt-okuma paketi, çok cihaz.
2. **Sony INZONE HCI** (H5, H9 II, Buds) — net, doğrulanmış, şarj bilgisi var.
3. **JBL HIDV1** (yalnız GetFeature, sıfır yazma) + HIDV3.
4. **Jabra GNP** ve **Poly** — iş kulaklıkları, HeadsetControl'de Windows'ta doğrulanmış.
5. **Turtle Beach CoAP** (Stealth 700 Gen 3, Pro II, Atlas Air) — JSON birleştirme gerektiriyor, ⚠️ istemci açma.
6. PS Link (PULSE Elite/Explore), PULSE 3D dinleyici, ROCCAT Syn Max Air, EPOS H3PRO, Lenovo, 55-ailesi (yalnız
   listelenen PID'ler).
7. Genel 0x06:0x20 / 0x85:0x65 okuyucu (yedek).

---

## 6. Mümkün değil / kaynak yok / tehlikeli

| Cihaz | Durum |
|---|---|
| **Actions ATS28xx alıcılar** (10D6:4801 Dark Project HS6 PRO, 10D6:4802 Baseus AeQur GH02 …) | Alıcıda pil alanı yok; pil yalnız Bluetooth'ta. **FF90'a rapor 0x55 ya da FF82'ye 0x41 yazmak alıcıyı ADFU önyükleyicisine (10D6:10D6) sokuyor** — çıkar/tak gerekir (HaloBattery `protocols.md` "Actions ATS28xx dongles", kaynak ryan-mant/AreYouLowBattery). Bu yüzden **Havit H2039BG (10D6:B011) ve VXE V1 (10D6:0016)'ya `55 65` göndermeyi önermiyorum** (kris "deneysel" diye ekliyor). |
| ONIKUMA B2 (3634:4155 Jieli; kabloda 4C4A:4155) | Yayınlanmış Jieli pil istekleri cevapsız, 164 sn dinlemede hiçbir rapor yok → pil yalnız Bluetooth'ta (HaloBattery #657). |
| ROCCAT Elo 7.1 Air (1E7D:3A37) | HeadsetControl yalnız ışık + uyku süresi destekliyor; pil komutu bilinmiyor. |
| ROCCAT Syn Pro Air | PID ve protokol kaynağı bulunamadı (Syn Max Air ile aynı olduğu doğrulanmadı). |
| Turtle Beach Stealth 600/700 Gen 2 (Max dahil, USB olmayan), Stealth Pro (1. nesil), Stealth 500 | Kaynak yok. kris Gen 2'nin ROCCAT Syn Max Air düzeninde olduğunu söylüyor; PID ve doğrulama yok. Xbox sürümleri GIP üzerinden konuşuyor. |
| Turtle Beach Stealth 600X Gen 3 (10F5:2232) | HaloBattery bilerek kapalı tutuyor; değişimin çalıştığı doğrulanmadı. |
| Sony INZONE H3 | Kablolu; pil yok. |
| Sony INZONE H7 | 1. nesil H9 ile aynı alıcı/PID olduğu **doğrulanmadı**. |
| Audeze Penrose / Penrose X / Mobius | Açık kaynak protokol bulunamadı; Audeze HQ uygulaması gerekli. |
| EPOS/Sennheiser GSP 670, GSP 600 kablosuz, GSA 70 alıcı | Kaynak yok. GSP 670 Bluetooth'ta Windows yüzde gösterirse oradan (doğrulanmadı). |
| Cooler Master MH670 / MH890 | Kaynak yok (Cooler Master için bulunan protokol yalnız MM712/MM731 fareler, 2516:01B7). |
| Lenovo Legion H600 / H700 | Kaynak yok; Lenovo VoIP (17EF:A07D) protokolüyle aynı olduğu doğrulanmadı. |
| Nacon / Plantronics RIG 400/500/600/800 | Kaynak yok. |
| Xbox Wireless Headset (Microsoft 045E) | Xbox kablosuz adaptörde GIP üzerinden; Windows.Gaming.Input kulaklık pilini vermiyor, açık kaynak okuyucu yok. Bluetooth'ta Windows Ayarlar'da yüzde görünüp görünmediği **doğrulanmadı**. |
| Edifier (G2 wireless, W800 vb.), EKSA, Redragon kulaklıkları, Fantech kulaklıkları | Kaynak yok (Redragon/Fantech için bulunanlar fare protokolleri). Bluetooth modellerinde Windows pil özelliği. |
| JBL Quantum ONE / 400 / 300 / 50C | Kablolu, pil yok. JBL Quantum TWS / TWS Air: protokol yok. |
| Jabra DECT (Engage 65/75, PRO 9xx, GO 6400, Link 400) | GNP adreslemesi farklı; kaynaklar bilerek dışarıda bırakıyor. |

---

## 7. Kaynak listesi

- HeadsetControl cihaz kaynakları: https://github.com/Sapd/HeadsetControl/tree/master/lib/devices
  (sony_inzone_*, protocols/sony_inzone_protocol.hpp, sony_pulse_3d.hpp, audeze_maxwell*.hpp, epos_h3pro_hybrid.hpp,
  sennheiser_gsp370.hpp, lenovo_wireless_voip.hpp, fifine_ht6.hpp, jabra_*.hpp, protocols/jabra_gnp_protocol.hpp,
  plantronics_bt600/700.hpp, protocols/poly_protocol.hpp, roccat_elo_7_1_air.hpp)
- HeadsetControl sorunları: #561/#577 (Maxwell denge bozulması), #573, #460 (takılı alıcı), #635 (PULSE 3D),
  #357 (JBL Q810).
- krisgfx9/Wireless-Device-Battery-Monitor `src/drivers/`: turtlebeach.cpp, jbl.cpp, sony_inzone.cpp,
  sony_inzone_protocol.h, sony_pulse3d.cpp, roccat.cpp, audeze.cpp, jabra.cpp, plantronics.cpp,
  hub_5565_headsets.cpp, aula_headset.cpp, headset_chips.cpp, mchose_headset.cpp, generic.cpp, hid_battery_class.cpp
  — https://github.com/krisgfx9/Wireless-Device-Battery-Monitor
- HaloBattery: https://github.com/HeyOkay/HaloBattery/blob/HEAD/docs/protocols.md, `docs/devices.md`,
  `src/HaloBattery.Core/Providers/Vendors/TurtleBeachProvider.*.cs`, `PsLinkProvider.cs`, `RoccatProvider.cs`
- Turtle Beach: https://github.com/PaulRichez/halobattery-stealth700 (docs/protocol.md),
  https://github.com/Mysterion0713/Turtle-Audio-Hub (README), https://github.com/Jcbeleno/tb-stealth600 (tb600.py),
  https://github.com/Ennosuke/stealth600_soc, https://github.com/Ronll/stealthbar (README)
- JBL: https://github.com/sidmax7/QuantumEngine (quantum-linux/crates/jbl-quantum/src/protocol.rs, models.rs),
  https://github.com/Tymon3310/jbl-quantum-linux (docs/QUANTUM610_PACKETS.md, docs/QUANTUM_LINEUP.md),
  https://github.com/SWW13/HeadsetControl/tree/jbl_q810 (VID 0x0ECB, Q810 0x2069)
- Sony: https://github.com/Cinnabarz/InzoneBattery, https://github.com/janit88/InZoneH9Tray,
  https://github.com/lyzlcw/INZONE-Headset-BatteryTray (PROTOCOL_DISCOVERY.md), https://github.com/Jprnp/pslink-libusb
- Linux: https://github.com/torvalds/linux/blob/master/drivers/hid/hid-input.c
