# Meraklı / Çin ODM / e-spor kablosuz fare ve klavyeler — pil protokolleri

Araştırma tarihi: 2026-12-12. Kapsam: Attack Shark, VXE/ATK/VGN, Lamzu, Pulsar, Glorious, Endgame Gear, Zowie, Darmoshark, WLMouse, Ninjutso, G-Wolves, Finalmouse, Ajazz, Keychron, MCHOSE, Royal Kludge, Epomaker, Akko, Redragon, Rapoo, Fantech, Machenike, MonsGeek, NuPhy, Lofree ve ortak yonga aileleri.

## 0. Okumadan önce

**Bayt kuralı (bu dosyanın tamamında):** `b[i]` = Windows'ta `HidD_GetFeature` / `ReadFile` / `HidD_SetFeature` / `WriteFile` tamponunun i. baytı; **`b[0]` her zaman rapor kimliği**dir (numarasız raporda `00`). Kaynak WebHID/hidapi ofseti verdiyse (rapor kimliği hariç) burada **+1 kaydırılmıştır**; kaydırılmamış ofsetler `p[i]` (payload) diye yazıldı.

**Ana kaynaklar ve lisansları (önemli: PilMonitor MIT):**

| Kaynak | Ne | Lisans | Kullanım |
|---|---|---|---|
| [krisgfx9/Wireless-Device-Battery-Monitor](https://github.com/krisgfx9/Wireless-Device-Battery-Monitor) ("BatteryHub", Windows C++ tepsi uygulaması, ~150 sürücü) | Bu alandaki en geniş derleme; çoğu ailede donanımda test notu var | **GPL-3** | Yalnız protokol gerçekleri (bayt/ofset) alınabilir, **kod kopyalanmaz** |
| [HeyOkay/HaloBattery](https://github.com/HeyOkay/HaloBattery) (Windows C#) | Benzer derleme, BatteryHub'ın kaynaklarından biri | **GPL-3** (+exception) | Aynı: yalnız gerçekler |
| [qu1ncky/BatteryTray](https://github.com/qu1ncky/BatteryTray) (Rust, Win/macOS) | Rongyuan (Attack Shark resmî web sürücüsünden) ve Xenta ailesi | **MIT** | Uyumlu |
| [Kxinha/Attack-Shark-Battery-KDE](https://github.com/Kxinha/Attack-Shark-Battery-KDE), [daeoxide/attackshark-battery-windows](https://github.com/daeoxide/attackshark-battery-windows) | Attack Shark Xenta alıcısı | **MIT** | Uyumlu |
| Linux ana dal `drivers/hid/hid-pulsar.c` (Kysona sürücüsü buna katıldı) | Compx/Kysona 17 baytlık protokol | GPL-2 | Bağımsız doğrulama; yalnız gerçekler |
| [korkje/mow](https://github.com/korkje/mow) | Glorious Model O Wireless | — | Bağımsız doğrulama |

Güven düzeyi: **yüksek** = ≥2 bağımsız kaynak ve/veya çekirdek/donanım testi; **orta** = tek kaynak ama donanımda test edilmiş ya da üretici web sürücüsünden; **düşük** = tek kaynak, test yok.

**Bluetooth modu (genel):** Üç modlu (2.4 GHz + BT + kablo) fare/klavyelerin çoğu BT'de standart BLE Pil Servisi'ni (GATT `180F`/`2A19`) yayınlar; Windows bunu Ayarlar → Bluetooth'ta gösterir ve PilMonitor'un mevcut "Windows Bluetooth pili" yolu bunu zaten okur. Aşağıdaki üretici protokollerinin hemen hepsi **yalnız 2.4 GHz alıcı (bazen kablo)** üzerinde çalışır; VGN istemcisi BT'yi hiç desteklemez, AULA/SONiX/BY klavyelerde BT "test edilmedi". Örnek kanıt: NuPhy WH80 BT'de Windows %95 gösterdi, GATT okuması da %95 (BatteryHub `docs/nuphy.md`). Güven: orta (model bazında doğrulanmadı).

---

## 1. Protokol aileleri

### A. Rongyuan (RY) alıcısı — `F7` durum sorgusu (PilMonitor'daki X82 okuyucusunun ailesi)

- **Kim:** Attack Shark (X82 Pro HE, R3, X98 değil), AJAZZ (AJ159 PRO/APEX 8K dock, AJ179 PRO/APEX), MonsGeek klavyeler, Akko Air 01, VGN Neon75/Neon68 klavyeler, Havit, KEYCEO, StarBlaze, bazı MSI cihazları. Resmî Attack Shark web sürücüsü (qmk.top / "GearHub") ve Akko web sürücüsü aynı sorguyu 5 sn'de bir gönderir.
- **Alıcı VID:PID listesi (web sürücüsünden, BatteryTray MIT):**
  `0DB0:197E, 0DB0:8E9A, 145F:0376, 145F:038D, 14A5:C045, 25AA:2008, 25AA:4008, 25AA:4018, 3151:4011, 3151:4014, 3151:4017, 3151:4021, 3151:4027, 3151:402D, 3151:4038, 3151:5006, 3151:5007, 3151:5008, 3151:5020, 3151:5026, 3151:502B, 3151:5031, 3151:5037, 3151:5038, 3151:503D, 3151:503F, 3151:5040, 3151:5042, 3151:5045, 3151:504B, 3151:504E, 3151:5050, 3151:5052, 3151:5055, 3151:505A, 342D:E3E0, E3E1, E3E2, E3E6, E3E7, E3E8, E3F5, E3F6, E3F7, E3FB, E3FC, E3FD, 347A:A302, 347A:A305, 374A:A205, A217, A220, A223, A226, A229, A234, A237, A251, A263, A268, A311, A314, A319, A322, A329, A355, 379A:1804, 379A:1807, 38A9:0002, 38EE:0000, 38EE:0002, 38EE:0004, 38EE:0039, 391D:1A04, 1A08, 1A0E, 1A13, 1A25, 1A2B, 1A34, 391D:2017, 391D:2A05, 39AB:7000, 7003, 7006, 7007, 7008, 7009`
- **Kablodaki fare PID'leri (pil sorgusu yok; fare alıcıdan "çevrimdışı" düşer):** `3151:400B, 4026, 402A, 5032, 5035, 503A, 5043, 5058, 39AB:6001, 6003, 6007, 6009, 25AA:4005, 4006, 4007, 4019, 347A:A301, A304, 374A:A310, A313, A318, A321, A328, A354, 391D:1004, 100F, 1008, 103A, 1015, 1028, 102F, 38A9:0019, 0021, 379A:3357, 38EE:0038`.
- **Arayüz:** `MI_02`, UsagePage `0xFFFF`, Usage `0x0002`, 65 baytlık feature raporu, rapor kimliği 0.
- **Sorgu:** `SetFeature` `b = [00 F7 00 00 …]` (65 bayt), ~20 ms, `GetFeature` rapor 0. ROYUAN 3151:4011 belgesi `b[8] = 0xFF - sum(b[1..7]) = 0x08` sağlamasını da gösteriyor; PilMonitor, BatteryHub ve BatteryTray sağlamasız gönderiyor ve cevap alıyor.
- **Cevap:** `b[1]` cevap var/ok (ROYUAN'da yüzdeyle aynı değer olabiliyor, bool sanma), **`b[2]` klavye %**, **`b[3]` fare %**, **`b[4]` klavye çevrimdışı (0 = bağlı)**, **`b[5]` fare çevrimdışı (0 = bağlı)**, `b[6]` alıcı gönderime hazır, `b[7]` eşli slotlar (PilMonitor'un gözlemi: 1 = klavye, 2 = fare, 3 = ikisi). Tamamen sıfır cevap = alıcı daha dolmadı, yok say.
- **Şarj:** Güvenilir bayrak **yok** (X82 ve MonsGeek M5W'de doğrulandı). Klavye kabloda yüzdeyi %20–30 yüksek gösterir (BatteryTray issue #5, PilMonitor'un bulgusuyla aynı). `0` = "henüz okunmadı", boş pil değil.
- **Tuzaklar:** 3151:4011 (MonsGeek) bu donanım yazılımında `b[4]` bağlıyken de `1` kalıyor → bu PID'de çevrimdışı bayrağına güvenme. 3151:402D farede ~20 sn boşta kalınca `b[5]=1` olurken yüzdeyi göndermeyi sürdürüyor (BatteryHub 30 dk "son değer" süresi koyuyor).
- **Yalnız okuma mı:** `F7` evet. **Yapma:** BatteryHub fare modelini öğrenmek için `F6 05` (alıcıyı fare slotuna yönlendir) + `8F` + `FC` dizisini gönderiyor; bu ayar yazmasa da alıcının yönlendirmesini değiştiriyor → PilMonitor kuralına göre gönderilmemeli.
- **PilMonitor için çıkarım:** Mevcut `AttackShark` sınıfı yalnız `3151:5026` + klavye slotunu okuyor. Aynı kodla bütün listeyi ve **fare slotunu (`b[3]`, `b[5]`)** okumak en ucuz ve en değerli genişleme.
- **Kaynak:** BatteryTray `src/providers/rongyuan.rs` (MIT, "official ATTACK SHARK web driver (qmk.top)", 3151:402D'de doğrulanmış); BatteryHub `src/drivers/rongyuan.cpp` + `docs/royuan_2.4g_keyboard.md` (3151:4011 + MonsGeek M5W'de ölçüm); PilMonitor'un kendi X82 doğrulaması. **Güven: yüksek.**

### B. Xenta alıcısı `1D57` — pasif durum raporu (Attack Shark farelerinin çoğu)

- **Kim:** Attack Shark X11, X11 SE, X11 Pro, X3, X3 Pro, X3 Max, X6, R1, X1, X8 Pro/SE/Plus, V3, V3 Pro, V6, G3 Pro; Delux M600 Pro, M900 Pro/Mini; Inphic IN6/IN9/IN10/IN10 MAX/IN10R MAX/In9 Pro; FURYCUBE F1/F3/G3/G9/G11/G13S; MAMBASNAKE M3; IO Nova SE; Moxanic Lumi G1 (okunmadı).
- **VID:PID:** alıcı `1D57:FA60` ("2.4G Wireless Device"), `1D57:FA61` (bir X6'da görüldü, test yok), 8K alıcı `1D57:FA65` ("2.4G 8K HS Receiver" / "Inphic KP 8K", X8 Pro). Fare kablodayken: `FA55` (X11), `2155` (KDE projesinin faresi), `FA71` (Delux M600 Pro), `2126` (X8 Pro), `2015` (IO Nova SE).
- **Arayüz:** `MI_02`, UsagePage **`0x000A`** (bir FA65 donanım yazılımında `FF00:0001`). Koleksiyonda output/feature rapor yok → **yalnız okuma (`GENERIC_READ`) ile aç**; üretici uygulaması paylaşımsız tutuyorsa okuma/yazma açılışı başarısız olur.
- **Sorgu:** **Hiçbir şey gönderilmez.** Alıcı ~2 sn'de bir girdi raporu iter: `b[0]=03` (rapor kimliği), `b[1]` = model kodu, `b[2]` = `40` (pil çerçevesi; V6/IN10 MAX'te `41`, FURYCUBE F1 Pro'da `43`), `b[3]` = durum, `b[4]` = seviye.
- **Durum:** `01` = pilde, `b[4]` yüzde; `02` = dolu / harici güç, `03` = şarjda (bu ikisinde seviye donuk, gösterme). Model `0x10` (X6 / R1): `b[3]` DPI kademesi, `b[4]` **onlar basamağı** (×10), şarj bilgisi yok.
- **Model kodları:** 55 X11, 07 X11 SE, BE X11 Pro, 4D X3, 01 X3 Pro, 4E X3 Max, 10 X6/R1, 85 X6 (web sürücüsü; ölçek kanıtlanmadı), B1 X1, 08 X8 Pro, 02 X8 SE, 06 X8 Plus, EA V3, E5 V3 Pro, 24 V6, 0E G3 Pro, 20 Delux M600 Pro, 30/50 M900 Pro, 3D M900 Mini, 73 IN10R MAX, 74 IN10 MAX, 41 IN6, 92 IN6 SE, 42 IN9, 90 IN9 Ultra, 93 IN10, 99 INX, 95 In9 Pro, 66 FURYCUBE G3, 05 F1 Pro/F3, C2 F1, C3 G9, C9 G9 PRO, 77 G11, 9F G13S, BC MAMBASNAKE M3, 47 IO Nova SE.
- **Tuzaklar:** Bağlantı göz kırpınca `03 xx 01 00 00` (b[2]=01) çerçevesi gelir → yalnız `b[2] ∈ {40,41,43}` say, yoksa sahte %0. Her bağlanışta önce sahte "pilde %100" çerçevesi gelir → **iki ardışık çerçeve aynıysa** kabul et. Sessizlik = uyku/kablo/BT, boş pil değil. Kablo takılınca fare alıcıdan çıkıp kendi PID'iyle görünür (şarjda say, son değeri göster).
- **Yalnız okuma:** **Evet, tamamen pasif** (en güvenli aile).
- **PilMonitor için:** `HidListeners` altyapısı (Logitech/Arctis için var) doğrudan uyar.
- **Kaynak:** Attack-Shark-Battery-KDE (MIT, ölçümlerle), attackshark-battery-windows (MIT, X11'de test), BatteryTray `xenta.rs` (MIT, model tablosu bk-gmice.com web sürücüsünden), BatteryHub `misc_mice.cpp`. **Güven: yüksek** (X11/X3 Max/V3 Pro/X8 Pro donanımda; diğer kodlar web sürücüsü tablosundan → orta).

### C. Compx / Kysona — 17 baytlık rapor `08` (Pulsar, VXE/ATK, VGN "Da", Attack Shark R11 Ultra, Redragon…)

- **VID'ler:** `3554` (Compx; Pulsar/VXE/Kysona/VGN/Redragon/Taidu), `373B` (ATK), `3770` (Hitscan), `33E4` (G-Wolves bazı modeller), `3710` (Pulsar 8K Dongle Gen.2 = `5406`), `35BB` (HECATE fareleri `D3FA–D3FD`), `379A` (HATOR Quasar 3 `3328/0CEC/3319`), `391D` (VGN "Da" ailesi).
- **Arayüz:** `MI_01`; 17 baytlık input+output raporlu satıcı koleksiyonu. VXE R1 alıcılarında birkaç 17 baytlık koleksiyon var (`FF02..FF06`) → **önce `FF02:0002`**.
- **Sorgu (output raporu, `WriteFile` veya `HidD_SetOutputReport`):** `b = [08][cmd][00 ×14][chk]`, `chk = (0x55 − Σ b[0..15]) & 0xFF`. Cevap aynı koleksiyondan **input raporu 08** (`ReadFile`), `b[0]=08`, `b[1]=cmd`, `b[16]` aynı kuralla doğrulanır.
  - `cmd 03` (durum): `b[6]` = 1 fare alıcıya bağlı, 0 değil (uyku/kapalı).
  - `cmd 04` (güç): **`b[6]` = %** (0–100), **`b[7]` = şarj (0/1)**, `b[8..9]` = mV (big-endian).
  - `cmd 10` (ReadCIDMID, yalnız Pulsar `3710`): `b[2]=0` ok, `b[6]` müşteri, `b[7]` model.
  - Cihaz ayrıca kendiliğinden `08 0A …` olay raporu yollar; `b[6]=0x40` ve `b[16]=0xF9` = güç değişti (yeniden sor).
- **Yalnız okuma:** 03/04/10 evet. `cmd 01` (INFO) meydan okuma–cevap içerir, okuma ama gereksiz.
- **VID:PID tablosu:**

| Cihaz | Alıcı | Kablo | Not |
|---|---|---|---|
| Pulsar X2 V2 / X2H / X2A / Xlite V3 | `3554:F508` (1K), `3554:F509` (4K) | `3554:F507` | Linux çekirdeği |
| Kysona M600 | `3554:F57C`, V2 `3554:F5D5` | `3554:F57D` | çekirdek |
| VXE Dragonfly R1 / R1 Pro | `3554:F58A` | `3554:F58C`, R1 Pro `373B:1272` | çekirdek (F58A/F58C) |
| VXE R1 SE+ | `373B:1085` | `3554:F58F` | çekirdek |
| VXE R1 (diğer) | `3554:F58E`, 4K `3554:F505` | `3554:F506` | BatteryHub, HaloBattery issue #273 |
| Attack Shark R11 Ultra | `3554:FB44` | `3554:FB43` | BatteryHub PR #3297 / HaloBattery donanım 525 |
| Redragon M916 Pro 1K / M913 tri-mode / G49 | `3554:F55D`, `3554:F5D5` | `3554:F55E` | M916 Pro'da test |
| Taidu TSG808 | `3554:F5D5` | — | test |
| Chimera V2 | `3554:F512` | — | test (seviye+şarj) |
| Zaopin Z2 Mini ("Compx 2.4G Wireless 8K Receiver") | `3554:F527` | — | test (seviye+şarj+mV) |
| Hitscan Hyperlight | `3770:0200` | — | test |
| HECATE G5M PRO | `35BB:D3FB` | `D3FA/D3FC/D3FD` | test |
| Pulsar X2/X2H/X2N/X3/Xlite CrazyLight | `3710:5406` | `3710:3xxx/7xxx/9xxx` (ör. `3510` X2N) | test (5406) |
| VGN F1 SE, Y2 Ultra/Master/Pro Max, F2 Master, UFO Pro/Ultra, Dragonfly 3 Master/MasterGT/MINI SE+, F2 Turbo(+), F1 V2 SE+ | `3554:F503, F50B, FB3E, FB49, FB4A, FB4B, FB50, FB52, FB54, FB56, FB58`; `391D:102D, 1039, 1A05, 1A1A, 1A2F, 1A30, 1A31, 1A32` | `3554:F502, F50A, F511, FB3D, FB51, FB53, FB55, FB57, FB59`; `391D:1005, 101D, 1032, 1034, 1035, 1036, 1038, 1A33` | VGN VHUB tablosu, "Da" ailesi = output 08 cmd 04, seviye `b[6]`; düşük–orta |
| G-Wolves (Fenrir Asym vb. bazı modeller) | `33E4:…` | | model başına ya bu aile ya D ailesi |

- **Hariç tut (aynı VID, başka protokol):** `3554:FA09` (BY klavye alıcısı, aile J), `3554:FB40` (BY klavye + IO Aurora Pro fare paylaşımı), `373B:1216` (aile K), `373B:1178` (aile K2), `373B:1012`/`305F` (aile G), `373B:107C`/`11CB`/`1204` (ATK kulaklıklar), `3710:5402/5403/5404` (aile L), `35BB` kulaklıklar.
- **Tuzak:** Pulsar 1K dongle `3710:5402`'ye bu 17 baytlık probu göndermek onu kilitledi (fare güç döngüsü + yeniden takma gerekti, BatteryHub `pulsar.cpp`) → **yalnız listedeki PID'lere gönder**, "bilinmeyen 3710'u dene" yapma.
- **Kaynak:** Linux ana dal `drivers/hid/hid-pulsar.c` + `hid-ids.h` (Pulsar/Kysona/VXE PID'leri), [python-pulsar-mouse-tool](https://github.com/andrewrabert/python-pulsar-mouse-tool), BatteryHub `kysona.cpp`, [S1berla/vxe-r1-pro-max-battery](https://github.com/S1berla/vxe-r1-pro-max-battery). **Güven: yüksek** (çekirdekte), VGN/G-Wolves satırları orta–düşük.

### C2. Compx ayrık koleksiyon — feature `08` → input `09` (Areson/Redragon, DAREU, Fantech XD5, Endgame XM2we)

- **Fark:** İstek **feature** raporu 08 (17 bayt) `FF02:0002` koleksiyonuna; cevap **input raporu 09** kardeş koleksiyon `FF01:0000`'dan (aynı arayüz `MI_01`, ayrı tutamaç). Windows girdi raporunu açık tüm tutamaçlara verdiği için **`FF01:0000`'ı önce aç, sonra SetFeature yap**.
- **İstek:** `[08][cmd][00 ×14][chk]`, tüm 17 baytın toplamı `0x55` (mod 256). `cmd 04` = pil, `cmd 03` = bağlantı (Endgame WE: `b[6]=1` bağlı).
- **Cevap:** `[09][cmd][status]…`, **`b[6]` = seviye**, **`b[7]` = şarj**. Ölçek cihaza göre:
  - Areson `25A7:FA07` / `FA08` (Redragon M913 Impact Elite eski, M915RGB-WL, Storm Pro M808-KS): `b[6]` **0..10 (×10)**. Test: M915RGB-WL, M808-KS.
  - Xtrfy M4 RGB Wireless `25A7:FA99`: yüzde olabilir (test yok, düşük).
  - Fantech Helios Go XD5 `25A7:FA7C` (alıcı) / `FA7B` (kablo): `b[6]` yüzde, `b[7]` şarj. Test.
  - DAREU EM901X `260D:1074` / kablo `260D:1090`: yüzde + şarj, test. Sharkoon Skiller SGM50W `260D:1125`, iRocks M31R `14A5:C009`: test yok.
  - **Endgame Gear XM2we** (orijinal alıcı `3367:1961`): `b[5]` boyut, **`b[6]` %, `b[7]` şarj 0/1**; HaloBattery'de donanımda doğrulanmış, kaynak [okms/xm2we-linux](https://github.com/okms/xm2we-linux) `PROTOCOL.md`.
- **Yalnız okuma:** Evet (`03`, `04`).
- **Güven:** orta–yüksek (Areson/DAREU/Fantech/XM2we donanımda).

### D. SinoWealth "0x83" feature — Glorious, Lamzu, WLMouse, G-Wolves (XVI), Hitscan, Attack Shark R5 Ultra

- **Sorgu:** `SetFeature` rapor 0, **65 bayt**: `b[3]=02, b[4]=02, b[6]=83`, gerisi 0. 50–200 ms bekle (Glorious 50, G-Wolves/WLMouse 100, Hitscan 200, Lamzu 100). `GetFeature` rapor 0.
- **Cevap:** `b[1]` durum: **`A1` = uyanık/geçerli**, `A0` = uyanıyor (400 ms sonra bir kez daha sor), `A4` = uykuda, `A2` (WLMouse) geçerli, `A3`/diğer = ulaşılamaz. Doğrula: `b[4]=02`, `b[6]=83`. **`b[7]` = şarj (1)**, **`b[8]` = %** (`0` → Glorious/korkje 1 diye gösterir; Lamzu'da 0 = fare alıcıya bağlı değil). Kendi isteğimizin yankısı da dönebilir (`b[1]` A0–A2 değilse tekrar oku).
- **Arayüz:** feature uzunluğu 65 olan koleksiyon; WLMouse'ta UsagePage `0xFFFF` Usage `0` (MI_02). Glorious'ta sayfa sabitlenmemiş, feature 65 yeterli.
- **VID:PID:**
  - Glorious (`258A` = SinoWealth, başka markalarla paylaşılır → **yalnız bu PID'ler**): Model O Wireless `2022` alıcı / `2011` kablo; Model D Wireless `2023`/`2012`; Model O- `2024`/`2013`; Model D- `2025`/`2014`; Model O 2 Wireless `2033`; Model D 2 PRO `2034`, `2036`, kablo `201A`.
  - LAMZU (`373E`, `37B0`; Aurora web sürücüsü, "IsNewProtocol"): Maya X `373E:001C`(kablo)/`001D`/`001E`; Maya X V2 `373E:0016`, `37B0:001F`; Tachi `37B0:0005`/`000B`/`000C`; Tachi Lite `001C`/`001E`; Inca `0009`/`000F`/`0010`; Maya `0011`/`0013`/`0015`, `003C`/`0050`; Paro `0007`/`000D`/`000E`; Thorn `0017`/`0019`/`001B`; Thorn V2 `0021`/`0003`/`0023`, `0030`/`0032`/`0040`; Atlantis OG Champion `0025`/`0027`; Atlantis Mini `0028`/`002B`/`002A`, `003E`/`003F`; Maya M `002C`/`0052`; Maya X `003A`/`003B`/`0044`; Orcus `0042`/`0056`; Mini `0046`/`0054`. Kablo PID'leri (37B0): `0005 0007 0009 0011 0017 001C 001F 0021 0025 0028 002C 0030 0034 0038 003A 003C 003E 0040 0042 0044 0046 0050 0052 0056`. **Orijinal Atlantis Compx `3554` üzerinde → aile C** (PID bulunamadı).
  - WLMouse (`36A7`): Beast X 8K `A883`/kablo `A884`; Beast X Mini `A885`/`A886`; Beast X Mini Pro `A868`/`A869` (test); Beast X Pro `A870`/`A871`; Beast MAX `A880`; Sword X 8K `A878`/`A879`; Beast G `A860`/`A861`; Beast X V2 `A856`; 1K alıcı (paylaşımlı) `A882` (test); YING Magnesium 8K `A874` (test). **Hariç:** `A887`/`A888` (Beast X 4K / ilk Beast X) — kaynaklar çelişiyor, cevap vermiyor olabilir.
  - G-Wolves (`33E4`, XVI modelleri; kablo/alıcı PID'leri mouse.xyz `env-models.json`'dan): HTM Plus `3808/3817`, HSK Pro 2.0 `6808/6817`, HTXU `5608/5617/5618/5619`, Fenrir Pro `3608/3617/3619`, VUK `3908/3917`, HT-S2 `7904/7913`, Fenrir Max `3708/3717`, HTS Ultra `5308/5317`, HTR `7704/7713`, Fenrir `3508/3517`, HT-S2 Pro `7908/7917`, HSK Pro `5808/5817`, HTX Mini `2708/2717/2719`, HTS Plus `5408/5417/5418/5419`, HTX `5708/5717`, HSK Plus `5908/5917`, paylaşımlı dongle `3854`. (Bazı G-Wolves modelleri aile C.)
  - Hitscan Hyperlight X kablo `3770:0136`, Hyperlight N kablo `3770:0194` (alıcı `3770:0200` → aile C).
  - Attack Shark R5 Ultra: `373E:0047` (FF00:0001 tercih). Kaynak HaloBattery `attackshark_r5.json` + mohammed-just/attack-shark-r6-cli. Düşük–orta.
  - MCHOSE A5 Pro / A5 Pro Max (ilk nesil): alıcı `2023:F013/F015/F018`, kablo `2023:F017/F019`; "komut 0x83, 64 baytlık feature, cevap 0xA1" → muhtemelen aynı aile (BatteryHub README, test yok; düşük).
- **Not:** Glorious Model O 2 Wireless ve Lamzu Atlantis'te yakıt göstergesi IC yok; yüzde kaba/oynak (TechPowerUp incelemeleri).
- **Yalnız okuma:** Evet.
- **Kaynak:** korkje/mow `src/report/battery.rs` (bağımsız, aynı baytlar), ikajdan/glorious-indicator, BatteryHub `glorious.cpp`/`lamzu.cpp`/`wlmouse.cpp` (G-Wolves/WLMouse/Lamzu resmî web sürücülerinin `env-models.json`'ı), djnawara/mouse-gauge (Beast X 8K). **Güven: yüksek** (Glorious O Wireless, WLMouse donanımda), Lamzu orta.

### E. Nordic "Launcher" çerçevesi — Keychron fareleri, Darmoshark M3S Pro, WAIZOWL OGM

- **Çerçeve:** 64 baytlık **output** raporu, rapor kimliği 0 (Windows'ta 65 bayt, `b[0]=00`). `p[0]=cmd` (`01` doğrudan/kablo, `41` = alıcı üzerinden fareye sor), `p[1]=00`, `p[2]=81`, `p[3]=01`, **`p[63] = (0xA1 − Σ p[0..62]) & 0xFF`** (tüm 64 bayt toplamı 0xA1). Cevap input raporu (numarasız).
- **Keychron klasik (M4 vb., 1K alıcı `3434:D030`/`D031`):** cevap `p[0]=01, p[3]=01`, `p[6..7]` = fare VID LE (`34 34` → gerçek cevap), **`p[10]` = şarj**, **`p[11]` = %**.
- **Keychron 8K (TurboLink `3434:D05A`; G6 HE 8K kablo `D09D`):** `41 00 81 01` → `p[10]` durum (1 = şarj, 3 = 0 say), `p[11]` %.
- **Keychron 4K (4K Link `3434:D038`, `FF0A:0001`):** `41 00 81 01` → `p[5]` ≠0 şarj, `p[6]` %. 4K/8K ayrımı: `01 00 81 01` cevabında `p[6..7]` `34 34` veya `2D 36` ise 8K düzeni.
- **Keychron Ultra-Link 8K `3434:D028` (`FFC1:0001`, numaralı 64 bayt):** rapor `B5 [03]` slot listesi, `B3 [06]` fare bilgisi, `b[20]` (payload 19): bit 0–6 %, bit 7 şarj. BM25 (`D062` kablo / Link-KM `D026`) ve M6 (`D029`): `B6 03` / `B4 06` (test edildi).
- **Darmoshark M3S Pro** (Nordic 1K alıcı `1915:0723`, `MI_03`, `FF0A:0001`) ve **M3 Pro** (alıcılar `1915:0725`/`0734`, kablo `072D` → op `01`): cevap `p[0]=41, p[2]=8C, p[3]=01`, **`p[6]` = %**, `p[5]` ≠0 şarj (M3 Pro). Test: M3S Pro.
- **WAIZOWL OGM Wireless** `1915:0727` (`MI_03`, `FF0A:0001`): aynı sorgu, test.
- **Yalnız okuma:** Evet (`81` = "get").
- **Kaynak:** BatteryHub `keychron.cpp` (launcher.keychron.com `main.js`), `darmoshark.cpp` (USB yakalaması). **Güven: orta.**

### F. Telink `248A` feature `0x51` — Darmoshark M3/M3S, Machenike L7

- **Arayüz:** `MI_01` (Machenike kablo `MI_02`), UsagePage **`0x008C`** Usage 1, input/output 33, max feature 1001. (Not: `HidD_SetFeature` tamponu koleksiyonun FeatureReportByteLength'ine doldurulmalı olabilir; Machenike belgesi 21 bayt gönderiyor — doğrulanmadı.)
- **Sorgu:** `SetFeature [51][06][00…]`, ~10 ms, `GetFeature` rapor 51. Darmoshark önce `[51][03]` (bağ sorgusu: `b[3..4]=248A` LE, `b[5..6]` fare PID, `b[7]≠0`) sonra `[51][06]`.
- **Cevap:** `b[0..1]=51 06`, `b[2]=1` (Darmoshark), `b[4..7]` = cihaz imzası (VID LE + fare PID LE; Machenike `8A 24 4E FF`), `b[10]` bit 0–2 mod (1 alıcı, 0 kablo), bit 3 fare bağlı, **`b[11]` = %**, **`b[12]` = şarj** (Machenike). Bağlantı biti 0 iken alıcı önbellekteki eski değeri verir → gösterme.
- **VID:PID:** Darmoshark M3 `248A:FF30` (fare PID `FF12`), M3S `248A:FF31` (`FF18`); Machenike L7 Arctic / L7 Mix `248A:FF4C` alıcı, `248A:FF4E` kablo (ürün adı "L7 Mix").
- **Yalnız okuma:** Evet. **Güven: orta** (L7 donanımda + resmî DeviceDriver.exe analizi; Darmoshark [Barba2k2/darmoshark-m3-configurator](https://github.com/Barba2k2/darmoshark-m3-configurator) `PROTOCOL.md`).

### G. Evision `FF1C:0092` rapor `04`, komut `1A` — ATK/VGN klavyeler, Akko V9, AULA X9, AJAZZ AK992, Redragon M999, ATK Z87/V100

- **İstek:** output raporu 04, 64 bayt (ATK'da 31 payload): `b[0]=04`, `b[1..2]` = sıra no LE (ATK/VGN/Redragon) **veya** `Σ b[3..sonu] & 0xFFFF` LE (Akko/Cherry çeşidi), `b[3]=1A`, `b[4]` = `00` (ATK) / `06` (VGN) / `02` (Redragon) / Akko: `p = 03 00 00 55`.
- **Cevap:** input 04, `b[1..2]` yankı, `b[3]=1A`, **`b[8]` = %**, **`b[9]` = durum (0 pilde, 1 şarjda, 2 dolu)**. VGN ~1 sn gecikmeli cevap verebilir (2,5 sn bekle).
- **AULA X9 Ultra** (`320F:22A0`, V9 farelerle paylaşımlı): işlem `START 01` → `1A` → `END 02`; alıcı değeri önbellekler; `0` = başlatılmamış önbellek; itilen `AA` çerçevesi = bağlantı koptu.
- **VID:PID:** ATK V75X ve VGN/VXE klavyeler `320F:5088` alıcı / `320F:5055` kablo (ürün adına bak; "Wireless Gaming Keyboard" adıyla Feker Alice80 da); VGN S87 `373B:1029` alıcı / `1028`; Redragon K1NG M999 `320F:226F`; AJAZZ AK992 `320F:50C3` (Telink); Akko V9 Dash Pro `38EE:000C`, Dash V9 Ultra `38EE:000F`; ATK Z87 alıcı `373B:1012`, ATK V100 `373B:305F` (ikisi de deşarjda donanımda doğrulandı).
- **Tuzak:** Klavyeyi uyandırıp uyku süresini sıfırlayabilir → BatteryHub alıcıyı **en çok 10 dakikada bir** soruyor (kabloda her yoklamada). Redragon M999 kabloda alıcı eski değeri tekrarlıyor.
- **Yalnız okuma:** Evet. **Güven: orta–yüksek** (birden çok cihazda test).

### H. SONiX klavye dongle'ı `FF60:0061` — `20 01` (AJAZZ AK820 / AK980, Epomaker EA75/P75, AULA F108, Attack Shark X66)

- **Arayüz:** UsagePage `FF60` Usage `61`, 33 baytlık input/output (rapor 0 + 32). `05AC`/`0C45` dongle'larında **`MI_03`**; Epomaker P75 `342D:E479` `MI_01`; Galaxy100 `342D:E489` `MI_02`. `05AC:024F` Apple'ın VID'ini yeniden kullanır → koleksiyonla eşle.
- **İstek:** output rapor 0: `p[0]=20, p[1]=01`, `p[31] = Σ p[0..30]` (= `21`). **Cevap:** `p[0..2] = 20 01 00`, **`p[3]` = %** (`b[4]`). Şarj bilgisi yok. Yalnız 2.4G modunda; USB gücü takılınca %100'e sıçrayabilir.
- **Yedek (AJAZZ web sürücüsü GET_DEVICE_INFO):** `[AA 10 18 lo hi 00 last 00…]` iki okuma (adres 0 ve 24), birleşik 48 baytta `[16]` mod (2 = 2.4G), `[17]` %, `[18]` şarj. AK820 Max Plus bunu kullanıyor.
- **VID:PID:** AJAZZ AK820 MAX (test), Epomaker EA75 (test), AULA F108 Pro → `05AC:024F`; AJAZZ AK980 V2, AK820 Max Plus (test), AK820 Pro → `0C45:FEFE`; AK820 Pro → `0C45:FDFD`; Epomaker P75 `342D:E479` (test yok); **Attack Shark X66** → `0C45:FEFE`, ürün adında "x66" (HaloBattery `AttackSharkX66Provider`, düşük–orta). AULA F99 MAX aynı `05AC:024F`'de ama `AA 10 18` ile okunur (`b[25]` %, `b[26]` şarj).
- **Lofree Flow2 84** `388D:0002`: aynı `20 01` ama **yalnız deneysel LF2-v1 donanım yazılımında**; stok yazılımda pil yok.
- **Yalnız okuma:** Evet. **Kaynak:** donglover69/sonix-keyboard-studio, deddroid/ak820-rs, usharik/ak820-studio, BatteryHub `sonix.cpp`. **Güven: orta–yüksek.**

### I. Semico `1A2C` — `AA 55 CC 33 0E` (Attack Shark X98, AJAZZ AK820 Max Plus)

- `MI_00`, `FF02:0002`, 65 bayt. İstek `b = [00 AA 55 CC 33 0E 00…]` (output). Cevap `[AA 55 CC 33 0E pct state]`: `pct` 0–100, `state` 0 = çevrimdışı, 1–3 = çevrimiçi (**şarj değil**; X98'de şarjda da 1).
- VID:PID: dongle `1A2C:8FFF` (X98 test), kablo X98 `1A2C:A034`, AK820 Max Plus `1A2C:A036`.
- Kaynak: shrey715/openajazz, AkashPanja/Kraber, BatteryHub issue #265. **Güven: orta.**

### J. "BY" klavye alıcısı — rapor `0x13`, komut `0x4A` (AULA F75/F87 Pro/F99, MCHOSE K99 V2/G75 Pro/X75/G98 V2, Redragon Horus Pro)

- 20 baytlık output raporu `13` (`FF02:0002` veya `FF04:0002`): `b[0]=13, b[1]=4A, b[2]` = paket sayısı (00 ya da 01), `b[19]` = toplam sağlaması. Cevap `13` çerçevesi, `b[1]&0x7F = 4A`, **`b[5]` = seviye**, `b[6]` = durum (yüksek nibble 1 = kablo/şarj). Alıcı ilgisiz `13 0A` çerçeveleri de iter.
- VID:PID: `3554:FA09` (Compx, paylaşımlı), MCHOSE `41E4:2001`, G98 V2 `41E4:2004` (test, kabloda sabit 50 → son gerçek değeri tut), MCHOSE K87 `05AC:024F` (MI_01'de BY düzeni).
- Yalnız okuma: Evet (`0x05` model kodu sorgusu da okuma). **Güven: orta.** Kaynak: PyFlat/Device-Battery-Info, womier-l65-linux, BatteryHub `aula.cpp`.

### K. ATK BITMOUSE `FF05:0001` (VXE R1 NK, ATK Zero) ve K2. ATK 8K Nano (Holtek)

- **BITMOUSE:** output rapor 08, 64 bayt: `[08][chk][72][02][00][01][cmd][01][00…]`, `chk = Σ b[2..63] & 0xFF`; hedef `01` = alıcının arkasındaki fare (ATK Zero kablo `00`). `cmd 07` seviye, `cmd 0F` şarj (Zero'da `08` → `02` = şarj). Cevap `[08][72][status][seq][00][cmd][01][value]`, status `FF` hata, Zero'da yalnız `00` taze. Cevap yok = uyku.
  - VID:PID: VXE R1 NK "NK mouse NANO dongle" `373B:1216`; ATK Zero kablo `373B:1154`, 8K L0/L1 `373B:124F`/`1155`.
  - Kaynak: HaloBattery PR #350 (R1 sahibi doğruladı), qwr79/mouse-battery, Fan4Metal/mouse_tray `nordic54.py`. **Orta.**
- **ATK 8K Nano Dongle `373B:1178`:** `FF10:0001`; feature 0, 8 bayt `[82 00×7]` (GetConfigData); cevap input `[82][rate][dpi][light][bright][speed][color][res][battery][link]` → battery bit7 şarj, bit0–6 %; link 0 = fare yok. ATK HUB 3.2.33'ten. **Düşük–orta.**

### L. Pulsar SONiX 64 bayt — `08 81 01` (X2 V3, X2 V3 eS, Xlite V4, X3, Feinmann FO1)

- `FFFF:0001`, `MI_03` (MI_02 SetFeature'ı reddeder). Feature rapor 0, payload `[cat][reg][sub][00…]`, `p[62..63]` = Σ p[0..61] (16 bit LE). Pil: `08 81 01`; ~50 ms aralıkla GetFeature: `p[0]` durum (01 cevap, 02 bekliyor, 05 uyku/bağlı değil), `p[1..3]` yankı, **`p[6]` = %** (`FF` okuma yok). Şarj: `08 83 01` → `p[6]=1` kabloda. Fare kimliği: `01 84 04` → `p[6..9]` VID/PID.
- VID:PID: X2 V3 1K dongle `3710:5402` / kablo `3710:3402`; X2 V3 eS 8K `3710:5403` / kablo `3406`; Feinmann FO1 8K `3710:5404`; dongle'da görülen fareler `3710:3401` Xlite v4, `3409` X3.
- **Tuzak:** 1K dongle'da `02` beklerken yeni istek göndermek / tekrar göndermek okuma kanalını kilitliyor; aile C probu da kilitliyor. Tek istek, 1 sn toplam süre.
- Pulsar PRO Dongle `3710:5405` ve ZYWOO The Chosen X `3710:7401`: `B4` durum (byte 1 %, byte 6 USB gücü) — **düşük**.
- Kaynak: darthsoup/PulsarBattery, bluesceada & packerlschupfer/pulsar-mouse-linux. **Güven: orta.**

### M. Tek markaya özel protokoller (kısa)

| Marka / model | VID:PID | Sorgu | Cevap | Güven / kaynak |
|---|---|---|---|---|
| Endgame Gear OP1w 4k (v1/v2), XM2w 4k (v1/v2) | dongle `3367:1970` (fare PID'leri `1972`, `1984`, `1968`, `1982`) | `FF01:0002`, feature `A1` 64 bayt `[A1][B4][00][len][0…]`, ~150 ms, GetFeature `A1` | `b[1]` durum (01 ok, 03 meşgul, 08/11 uyku), **`b[16]` %**, şarj yok. Başarısızlıkta `0F` probu (her seferinde gönderme: fareyi uyutmaz) | orta — johanneszab/vole, Janlhin/Endgame_Gear_Web_Configurator |
| Ninjutso Sora V2, Sprime PM1 | `1915:AE1C` alıcı / `AE11` kablo; Sprime `1915:AC1C`, `AD8C` | `FFA0:0001` feature 05 (32 bayt) `[05][15][00][00][01]…` | GetFeature 05: **`b[9]` % (0 = 100)**, `b[10]` şarj, `b[12]` bağlı (kabloda 0) | orta — NinjaForce JS, donanım |
| Ninjutso Ten / Ten Air | `093A:EB01` alıcı / `E020` kablo | `FF01:0001` feature 06 (16 bayt) `[06][cmd][00][00][01]`; cmd `13` bağlı, `12` %, `11` şarj | GetFeature 06: `b[8]` değer | orta — DrStopor/ninjutso-battery-tray, Ten Air'de test |
| Ninjutso Sora (orijinal) / Delux M800 Pro | `248A:5B2F` / kablo `5B2E` | `FF00:0001` feature 0C (33 bayt) `[0C][01][20][00][seq++]` | `b[8..11]` ASCII model, **`b[18]` %**, `b[19]` 0 deşarj/1 şarj/2 dolu | orta |
| VAXEE (NP-01 vb.), ZYGEN NP-01S V2 | 4K `3057:1002`, 8K `3057:2002`, kablo `3057:1011` | `FF05:0001` feature 0E (64): `[0E][A5][0B][01][01]` (pil), `[0E][A5][10][01][01]` (şarj); 100 ms sonra GetFeature 0E | **`b[5]` × 5 = %**, şarj sorgusunda `b[5]`≠0 | orta–yüksek — stuffz/mouse-battery-monitor `docs/VAXEE.md`, donanım |
| ZOWIE EC1/EC2/EC3-CW | alıcı `04A5:8006`, kablo `8005` | 64 baytlık numarasız output `[A5 03]` (sayfa `FFxx` veya Enhanced Receiver'da `00FF`) | `[mV lo][mV hi][%]`; mV = 0 → fare bağlı değil. **Diğer EC-CW komutları alıcıyı yeniden başlatıp eşleşmeyi siliyor** | orta — yleshchuk/zowie-battery |
| ZOWIE DW serisi (U2-DW, S2-DW), U2 | `04A5:800A`, U2 `04A5:8008` | output 08 `[B4 15]` `FF03` | input 09 `FF04`: mV = (`b[1]`×256+`b[2]`)×10, `b[4]=C8`; yüzde LED eşiklerinden (10/25/50) türetilir, şarj gerilim eğiliminden | orta — IgnacioBarb/zowie-battery-tray (MIT) |
| Finalmouse UltralightX / Starlight X | `361D:0100`; `361D:0300`/`0301` | `FF00`, xpanel çerçevesi `[id][2+n][0x80|cmd][n]…`; ilk GET + "wake/all" (`96`) → durum patlaması | alan 5 mV, 38 % + mV, 37 şarj, 36 bağlantı | düşük–orta — OpenMouse, karmaşık; ertele |
| Royal Kludge MG6 Pro (fare) | dongle `2E3C:00A6`/`00E6` (`FF00:0001`), kablo `00A5`/`00E5` (`FFF2:0001`) | output rapor 0, 64 bayt `[01][01][02][01]` (GET_BATTER_VOL) | `b[3]` bit4 cevap var, `b[4..5]` mV LE, **`b[6..7]` %**, `b[10]` USB takılı | orta — drive.rkgaming.com |
| Royal Kludge M3 (fare) | `372E:1019` dongle (test), kablo `372E:102A` | BeiYing feature `4F 81`, sıra 2 | % + şarj biti | orta |
| MCHOSE L7 / L7 Pro / L7 Ultra, M7, A7, K7 | `5253:1020` (+ Realtek ODM `3837:100C`, `100B`, `1001`, `100A`, `1012`) | `FF01:0001`, feature rapor `12` (bazı alıcılarda `11`), 65 bayt, payload `[06 00 …]` **her bayt XOR FF** | yanıt `[12][F9][…ters…]`: vid, model, fw, flags, **seviye**, şarj. Uykuda sıfır payload | orta — alexfrih/mchose-linux |
| MCHOSE K7 V2 Ultra+ ("yeni") | `3837:1014` alıcı / `4028` kablo; `1018`, `1016`, `102C`, `102D` test yok | output `4D`: `[4D][01][01][00][00][09][biz][seq][xor]` (komut 0x0900) | data[10] bağlantı, data[11] şarj, **data[12] %** | orta |
| MCHOSE G75 V2 / G87 V2 / K99 V3 klavye | `3837:3033`, Mix 87-III `3837:300D` | `0001:0000` numarasız 64: `[55][05][00][chk][38][00][00][00]` (func config) | payload[32] bit7 şarj, bit0–6 % | orta; 10 dk'da bir sor |
| AJAZZ AJ179 ailesi | alıcı `249A:…`, kablo `248A:…`, `MI_02` | numarasız 32 bayt, komut `10` | `[12]` şarj, `[13]` %, `[14]` bağlı, `[31]` = Σ[4..30] | orta — Rockeyxx/aj179-linux |
| AJAZZ AJ-serisi (Rongyuan listesinde olmayan 3151 alıcıları) | `3151:…` `FFFF:0002` | `F7` durum poll, ~30 ms sonra GetFeature **rapor 05** | `b[3]` % ; `b[1]`/`b[2]`≠0 → geçici çöp | düşük — Aiacos/ajazz-control-center |
| AJAZZ AJ139 V2 MC / V3 MC | `A8A5:2255` dongle / `A8A4:2255` kablo; `A8A5:2266` | `FF01:0010` numarasız 64: `[55][30][A5][chk][2E]…` | `[AA][30]…`, `b[8]` %, `b[9]` USB gücü | düşük–orta |
| AJAZZ AJ200 / AJ200P | `363C:ED0A`, `ED1C` | `FFA0:0002` 128 bayt `0B 13 00…` | payload[13] şarj, [14] %, [16] kablosuz | düşük (OpenMouse AGPL) |
| Redragon M602-KS / M690 Pro (SinoWealth) | `258A:002F` | `FF00:0001` feature 05 (8 bayt): `[05][80]` bağlantı (`b[2]=1`), `[05][90]` pil | `b[2]=11`, **`b[3]` %** | orta — OpenMouse; M602-KS test |
| Rapoo VT3 Max Gen 2, VT9 Gen 2 | `24AE:1417`/`4617`, `24AE:1414`/`4614` | **pasif** input 07 `FF00:0002` (16/19 bayt) | `b[1]` alt nibble bağlantı (0 alıcı, 1 BT, 2 kablo), `b[7]` 1 deşarj/2 şarj, **`b[8]` %** | orta — donanım |
| Fantech Raigor III / II WG10 | `1EA7:0066`/`0064`, `32C2:0064` | `FFB5:0001` output `[B5 05 00…]` → 64 parçalık durum sayfası | parça `94`: `[id3, durum, %]`; şarj yok, uykuda eski değer | orta |
| Incott G23 V2 / G24 | `093A:522C` / `622C` | `FF05:0001` SetFeature 09 `[09][89]` (+ pasif input 09) | `b[2]` bit7 şarj, bit0–6 % | orta |
| Scyrox V12M | `395A:0006` | `FF00:0002` output 08 `[08][01]…[09]` (profil okuma) | aktif profil çerçevesinde `b[20]` % | düşük–orta (V6S/V8S farklı, eski V6/V8 Compx) |
| NuPhy WH80 (kablo) | `19F5:A011` (BT `19F5:324A` → Windows) | `0001:0000` numarasız 64: `55 05 00 21 01 20 00 00` | `AA 05 00 …`, `b[8]` bit7 şarj, bit0–6 % (10'luk adım) | orta |
| PMO/WOBKEY Wave 75, URX Core75 | `36B0:3002` dongle, kablolar `3009/3004/302B/3012` | `FF60:0061`: PMO `AA 10`/`AA 30`/`AA 11` oturumu; URX VIA `08 00 07` | PMO `55 <pct>`; VIA `08 00 07 <pct>` | orta |
| Wobkey Rainy75 V2 | `36B0:3071` / `3075` | **`BE 93 05 01 ED` "etkinleştir" komutu gerekiyor** (yazma) | itilen `BE BB 06 <pct> <chg> ED` | düşük; **yalnız okuma değil → önerilmez** |
| I-CHIP (Yunzii B87, MageGee Light87) | `056D:C077` | `FF00:0001` `0A 05` | önbellekli seviye, şarj yok | düşük–orta |

---

## 2. Marka / model tablosu (hızlı bakış)

| Marka | Model | Bağlantı | Aile | VID:PID | Güven |
|---|---|---|---|---|---|
| Attack Shark | X82 Pro HE (klavye) | 2.4G alıcı | A | `3151:5026` (USB modu `5030`) | **PilMonitor'da doğrulandı** |
| Attack Shark | R3 | 2.4G alıcı | A (fare slotu) | `3151:402D` | yüksek |
| Attack Shark | X11, X11 SE/Pro, X3/X3 Pro/X3 Max, X6, R1, X1, X8 Pro/SE/Plus, V3/V3 Pro, V6, G3 Pro | Xenta alıcı | B | `1D57:FA60` / `FA65` (kablo `FA55`, `2155`, `2126`) | yüksek (X11, X3 Max, V3 Pro, X8 Pro test) |
| Attack Shark | R11 Ultra | Compx | C | `3554:FB44` / `FB43` | orta |
| Attack Shark | R5 Ultra | SinoWealth | D | `373E:0047` | düşük–orta |
| Attack Shark | X98 (klavye) | Semico | I | `1A2C:8FFF` / `A034` | orta |
| Attack Shark | X66 (klavye) | SONiX | H | `0C45:FEFE` ("x66") | düşük–orta |
| Attack Shark | X5, K86, diğer klavyeler | ? | — | kaynak yok | — |
| VXE / ATK | Dragonfly R1, R1 Pro, R1 Pro Max, R1 SE+ | Compx | C | bkz. C tablosu | yüksek |
| VXE / ATK | R1 NK (NearLink) | ATK NANO | K | `373B:1216` | orta |
| ATK | Zero | | K | `373B:1154` / `124F` / `1155` | orta |
| ATK / VXE | 8K Nano dongle'daki fareler | Holtek | K2 | `373B:1178` | düşük–orta |
| ATK | Z87, V100 (klavye) | Evision | G | `373B:1012`, `373B:305F` | orta (test) |
| ATK / VGN / VXE | V75X, VGN S99/V98Pro/S87 (Weisheng) | Evision | G | `320F:5088`/`5055`, `373B:1029`/`1028` | orta |
| VGN | F1 SE, Y2, F2 Master, Dragonfly 3 Master… ("Da") | Compx | C | `3554:F5xx/FBxx`, `391D:10xx/1Axx` | düşük–orta |
| VGN | Dragonfly 3 Turbo / F1 V5 Turbo ("Kc2"), Falcon3 Extreme ("LdMs"), Dragonfly 3 SE/Pro ("Yongjiaxin"), King, N87 ("Tjx") | farklı | VGN özel | `391D:…`, `372E:10AC/10AD`, `9981:6002/7002`, `A8A5:2255` | düşük (yalnız VHUB tablosu; ayrıntı BatteryHub `vgn_protocol.cpp`) |
| VGN | Neon75 / Neon68 (klavye) | Rongyuan | A (offset +1 farkı: klavye `result[1]`) | `3151:502D/502F/5054/5055`, `391D:2001/200D/200F/2016/2A05/2A07` | orta |
| Pulsar | X2 V2, X2H, X2A, Xlite V3 | Compx | C | `3554:F507/F508/F509` | yüksek (çekirdek) |
| Pulsar | X2/X2H/X2N/X3/Xlite CrazyLight | 8K Gen.2 | C | `3710:5406` | orta |
| Pulsar | X2 V3, X2 V3 eS, Xlite V4, X3, Feinmann FO1 | SONiX | L | `3710:5402/5403/5404`, kablo `3402/3406` | orta |
| Lamzu | Maya/Maya X/Thorn/Inca/Paro/Tachi/Atlantis Mini/OG Champion/Orcus | kendi alıcısı | D | `373E:…`, `37B0:…` | orta |
| Lamzu | Atlantis (orijinal) | Compx | C | `3554:?` (PID bulunamadı) | düşük |
| Glorious | Model O/D/O-/D- Wireless, Model O 2 Wireless, Model D 2 PRO | SinoWealth | D | `258A:2011–2014, 2022–2025, 2033, 2034, 2036, 201A` | yüksek |
| Glorious | Model I 2 Wireless | PixArt | pasif input 6 `FF00:FF00` | `093A:821D` (kablo `821A` yalnız şarj) | düşük (ayrıntı BatteryHub `glorious_model_i2.cpp`) |
| Glorious | GMMK Pro / GMMK 3 kablosuz | ? | — | kaynak yok | — |
| Endgame Gear | XM2we, OP1we (eski) | Compx ayrık | C2 | `3367:1961` | orta (XM2we test; OP1we aynı alıcı varsayımı, doğrulanmadı) |
| Endgame Gear | OP1w 4k, XM2w 4k | 4K dongle | M | `3367:1970` | orta |
| Zowie | EC-CW, U2-DW/S2-DW, U2 | kendi | M | `04A5:8006/8005/800A/8008` | orta |
| Darmoshark | M3, M3S | Telink | F | `248A:FF30`, `FF31` | orta |
| Darmoshark | M3S Pro, M3 Pro | Nordic | E | `1915:0723`, `0725`, `0734`, `072D` | orta |
| WLMouse | Beast X 8K/Mini/Mini Pro/Pro/MAX, Sword X 8K, Beast G, Beast X V2, YING | kendi | D | `36A7:A8xx` | orta–yüksek |
| WLMouse | Beast X 4K, ilk Beast X | ? | — | `36A7:A887/A888` — çelişkili | — |
| Ninjutso | Sora V2, Ten/Ten Air, Sora (orijinal) | | M | `1915:AE1C/AE11`, `093A:EB01/E020`, `248A:5B2F` | orta |
| G-Wolves | HTX/HTS/HSK/Fenrir… | | D veya C | `33E4:…` | orta |
| Finalmouse | UltralightX, Starlight X | xpanel | M | `361D:0100/0300/0301` | düşük–orta |
| Hitscan | Hyperlight, X, N | | C / D | `3770:0200`, `0136`, `0194` | orta |
| VAXEE | 4K/8K alıcılar | | M | `3057:1002/2002/1011` | orta–yüksek |
| Ajazz | AJ159 PRO/APEX, AJ179 PRO/APEX | Rongyuan | A | `3151:5007`, `3151:402D` | orta–yüksek |
| Ajazz | AJ179 (eski) | | M | `249A`/`248A` | orta |
| Ajazz | AJ139 V2/V3 MC | | M | `A8A5:2255/2266` | düşük–orta |
| Ajazz | AK820 MAX / Pro / Max Plus, AK980 V2 | SONiX / Semico | H / I | `05AC:024F`, `0C45:FEFE/FDFD`, `1A2C:8FFF` | orta–yüksek |
| Ajazz | AK992 | Evision Telink | G | `320F:50C3` | orta |
| Ajazz | AJ199, AK680 | ? | — | kaynak yok | — |
| Keychron | M-serisi fareler (1K/4K/8K/Ultra-Link) | Nordic Launcher | E | `3434:D030/D031/D038/D05A/D028/D026/D029` | orta |
| Keychron | K/Q/V Max klavyeler (2.4G) | QMK raw HID | — | `3434:D030` alıcı | **stok yazılımda mümkün değil** (yalnız yamalı FW) |
| MCHOSE | L7/M7/A7/K7, K7 V2 Ultra+, A5, G75 V2 vb. | çeşitli | M / D / J | bkz. M | orta |
| MonsGeek | M5W ve 2.4G klavyeler | Rongyuan | A | `3151:4011`, `3151:5038` | yüksek (4011 test) |
| MonsGeek | M1W | muhtemelen Rongyuan | A? | doğrulanmadı | düşük |
| Akko | Air 01 | Rongyuan | A | `3151:5006` | orta (test) |
| Akko | V9 Dash Pro, Dash V9 Ultra | Evision | G | `38EE:000C`, `000F` | orta (test) |
| Epomaker | EA75 / P75 | SONiX | H | `05AC:024F`, `342D:E479` | orta |
| Epomaker | diğerleri | Rongyuan? | A? | `342D:E3E0…E3FD` Rongyuan listesinde (marka eşleşmesi doğrulanmadı) | düşük |
| Royal Kludge | MG6 Pro, M3 (fareler) | | M | `2E3C:00A6/00E6`, `372E:1019` | orta |
| Royal Kludge | RK61, RK84 (klavye, 2.4G) | ? | — | kaynak yok | — |
| Redragon | M916 Pro, M913 tri-mode, G49 | Compx | C | `3554:F55D/F5D5/F55E` | orta |
| Redragon | M913 (eski), M915RGB-WL, M808-KS | Areson | C2 | `25A7:FA07/FA08` | orta |
| Redragon | M602-KS, M690 Pro | SinoWealth | M | `258A:002F` | orta |
| Redragon | K1NG M999 | Evision | G | `320F:226F` | orta |
| Redragon | Horus Pro (K618) | BY | J | `3554:FA09` | orta |
| Fantech | Helios Go XD5 | Compx ayrık | C2 | `25A7:FA7C` / `FA7B` | orta |
| Fantech | Raigor III / II | | M | `1EA7:0066/0064` | orta |
| Rapoo | VT3 Max Gen 2, VT9 Gen 2 | Nordic 54L pasif | M | `24AE:1417/4617`, `1414/4614` | orta |
| Machenike | L7 Arctic / L7 Mix | Telink | F | `248A:FF4C/FF4E` | orta |
| NuPhy | WH80 (kablo) | NuPhyIO | M | `19F5:A011` | orta |
| NuPhy | Air60/75/96 V2 (2.4G) | QMK/VIA | — | kaynak yok (Halo96 V2 yalnız özel FW) | — |
| Lofree | Flow2 84 | SONiX | H | `388D:0002` — yalnız özel FW | — |

---

## 3. Mümkün değil / kaynak yok

- **Keychron QMK klavyeler (K/Q/V Max) 2.4 GHz'de:** Keychron Link alıcısı `B2` ile slotları verir ama stok donanım yazılımı pil sorgusuna (`A4`) hiç cevap vermez; yalnız `KC_GET_BATTERY` yamasıyla derlenmiş yazılımda okunur (ldkv/qmk_firmware#1). Q6 Ultra 8K (ZMK) da yama ister. BT modunda Windows gösterir.
- **NuPhy Air V2 serisi 2.4 GHz:** belgelenmiş okuma yok; Halo96 V2 yalnız özel telemetri yazılımıyla. BT'de Windows.
- **Lofree Flow2:** stok yazılımda pil yok (yalnız LF2-v1 deneysel yazılım).
- **Royal Kludge RK61 / RK84 klavyeler:** 2.4G pil okuması için kaynak bulunamadı (rkcu yalnız yapılandırma; RK84'te klavyede de pil göstergesi yok — Tom's Hardware).
- **Attack Shark mekanik klavyeler (X82 dışı Rongyuan olmayanlar), AJAZZ AJ199, AK680, Glorious GMMK kablosuz, MonsGeek M1W:** bağımsız kaynak yok; Rongyuan listesindeki bir alıcıyla geliyorsa aile A otomatik okur.
- **WLMouse Beast X 4K / ilk Beast X (`36A7:A887/A888`):** kaynaklar çelişiyor, biri hiç cevap vermediğini söylüyor.
- **VGN Sparklink (Flash75, Neon75 Extreme, V98Pro V4…), bytech `vgn-byMs` (F1 V2 SE+/Pro+, Dragonfly 3 Plus), `vgn-ry-mouse` (Dragonfly 3 Ultra, F1 V5 Ultra…):** çerçeve kısmen biliniyor, ayrıştırıcı yok.
- **Wooting:** kablolu, kapsam dışı.
- **"Instant" VID `30FA`:** web aramasında bu VID için pil protokolü kaynağı bulunamadı.
- **Kablodaki Rongyuan fareleri / Finalmouse kendi kablosu:** kabloda pil sorgusu yok; yalnız "şarjda" gösterilebilir.

## 4. Yazma içeren / kaçınılacak komutlar (PilMonitor bunları göndermez)

- Rongyuan `F6 05` (alıcının yönlendirmesini fare slotuna çevirir) + `8F`/`FC` model sorgusu.
- Wobkey `BE 93 05 01 ED` "telemetriyi aç" komutu.
- ZOWIE EC-CW'de `A5 03` dışındaki komutlar (alıcı yeniden başlıyor, eşleşme siliniyor).
- Pulsar 1K dongle `3710:5402`'ye aile C probu veya bekleyen istek varken ikinci istek (kanal kilitleniyor).
- Endgame Gear `0F` probu her yoklamada (fareyi uyutmaz) — yalnız hata sonrası.
- Finalmouse "wake/all" (`96`): ayar yazmaz ama fareyi uyandırır; düşük öncelik.
- Klavyelerde (Evision, MCHOSE GLW, AULA) sık sorgu klavyeyi uyanık tutar → ≥10 dk aralık.
- Bilinmeyen PID'e "deneme" probu göndermek: BatteryHub da aileleri yalnız sabit PID listesine ya da kesin koleksiyon düzenine gönderiyor.

## 5. PilMonitor için öncelik önerisi (araştırmacı görüşü)

1. **Aile A genişletmesi** (mevcut kod, yalnız PID listesi + fare slotu): Attack Shark R3, AJAZZ AJ159/AJ179, MonsGeek, Akko Air, VGN Neon klavyeler.
2. **Aile B (Xenta, pasif)**: Attack Shark farelerinin çoğu; hiçbir şey göndermez, MIT kaynaklar, mevcut `HidListeners` ile uyumlu.
3. **Aile C (Compx 17 bayt)**: Pulsar/VXE/Kysona/Redragon/Attack Shark R11 — Linux çekirdeğinde, yüksek güven.
4. **Aile D (SinoWealth 0x83)**: Glorious/Lamzu/WLMouse/G-Wolves — tek feature exchange, çok basit.
5. Sonra: C2, G, H, E, F, VAXEE, Ninjutso, Endgame.

## Kaynak URL'leri

- https://github.com/krisgfx9/Wireless-Device-Battery-Monitor (README "Supported devices", `src/drivers/*.cpp`, `docs/*.md`) — GPL-3
- https://github.com/HeyOkay/HaloBattery (`src/HaloBattery.Core/Providers/…`) — GPL-3
- https://github.com/qu1ncky/BatteryTray (`src/providers/rongyuan.rs`, `xenta.rs`) — MIT
- https://github.com/Kxinha/Attack-Shark-Battery-KDE (`sharktray/mouse.py`, README) — MIT
- https://github.com/daeoxide/attackshark-battery-windows — MIT
- https://raw.githubusercontent.com/torvalds/linux/master/drivers/hid/hid-pulsar.c ve `hid-ids.h`; tartışma https://patchew.org/linux/20260318205503.64420-1-nikolas@koesling.info
- https://github.com/andrewrabert/python-pulsar-mouse-tool, https://github.com/packerlschupfer/pulsar-mouse-linux
- https://github.com/S1berla/vxe-r1-pro-max-battery
- https://github.com/korkje/mow (`src/report/battery.rs`), https://github.com/ikajdan/glorious-indicator
- https://github.com/okms/xm2we-linux (`PROTOCOL.md`)
- https://github.com/djnawara/mouse-gauge (WLMouse)
- https://github.com/yleshchuk/zowie-battery, https://github.com/IgnacioBarb/zowie-battery-tray
- https://github.com/Barba2k2/darmoshark-m3-configurator (`PROTOCOL.md`)
- https://github.com/stuffz/mouse-battery-monitor (`docs/VAXEE.md`)
- https://github.com/DenzoNL/lamzuctl
- https://github.com/alexfrih/mchose-linux
- https://github.com/Rockeyxx/aj179-linux, https://github.com/Aiacos/ajazz-control-center
- https://github.com/donglover69/sonix-keyboard-studio, https://github.com/deddroid/ak820-rs
- https://github.com/shrey715/openajazz
- https://github.com/OpenMouse-Project/mouse-protocol (AGPL-3)
- https://www.tomshardware.com/reviews/royal-kludge-rk84 (RK84'te pil göstergesi yok)
- https://techpowerup.com/review/glorious-model-o-2-wireless/6.html, https://techpowerup.com/review/lamzu-atlantis/6.html (yakıt göstergesi yok)
