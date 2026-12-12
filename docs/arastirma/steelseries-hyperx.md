# SteelSeries + HyperX wireless battery research (for PilMonitor)

Date: 2026-12-12. Research only, nothing in the repo was changed.

**Offset convention used everywhere below: the raw Windows buffer** (what `ReadFile`/`HidConn.Read` returns): byte 0 = report ID, and it is `0x00` for unnumbered reports. hidapi on Windows *strips* that `0x00` from reads, and Linux hidraw/kernel `raw_event` never has it, so for **unnumbered** reports the source offsets have been shifted by **+1** here. For **numbered** reports (first byte = a real report ID such as `0x06`, `0x21`, `0x0C`, `0x66`), source offsets and Windows offsets are the same.

"Write" means an output report (`WriteFile`) unless it says feature. Every query listed is a read/"get" command unless it is flagged. The commands we must **never** send are listed at the end of each section.

Confidence:
- **high**: code in a maintained project plus a Windows or hardware confirmation, or two independent sources agree.
- **medium**: code in one maintained project, or several sources that partly disagree.
- **low**: one source with no confirmation, or a guess.

Sources and their shorthand:
- **HC** = HeadsetControl, `lib/devices/*.hpp` (https://github.com/Sapd/HeadsetControl)
- **LAM** = Linux-Arctis-Manager v3 YAML device configs, `daemon/device-configs/*.yaml`. Its authors converted SteelSeries GG's own "raw spec" device files. https://github.com/elegos/Linux-Arctis-Manager
- **K** = Linux kernel `drivers/hid/hid-steelseries-arctis.c` and `hid-ids.h`, torvalds master (2026)
- **HH** = HyperHeadset, `src/devices/*.rs` (https://github.com/LennardKittner/HyperHeadset)
- **RC** = rivalcfg, `rivalcfg/devices/*.py` (https://github.com/flozz/rivalcfg)
- **MT** = mtadin/steelseries-wireless-battery-tray `main.go`, a Windows-tested Arctis 7 tray app

---

## 1. Device table

`Have?` says what we have now: **yes** = PID is in `MoreDevices.cs`/`PilMonitor.cs`, **table-only** = it is only in the `tools/detect.ps1` table, **no** = missing.

### SteelSeries headsets (VID 1038)

| Model | Conn. | PID(s) | HID iface / usage | Protocol (sec.) | Have? | Conf. |
|---|---|---|---|---|---|---|
| Arctis 7 (2017/"2018") | 2.4 GHz dongle | 1260 | MI_05, **FF43:0202** | A7 (§2.2) | yes (iface pick risky, see bugs) | high |
| Arctis 7 (2019 refresh; "2020" edition is believed to be the same, **unverified**) | dongle | 12AD | MI_05, FF43:0202 | A7 | yes | high |
| Arctis Pro (wired) / Pro + GameDAC | cable | 1252 / 1280 | – | no battery (wired) | no | high |
| Arctis 1 Wireless | dongle USB-C | 12B3 | MI_03, FF43:0202 | A1 (§2.1) | yes | high |
| Arctis 1 Wireless for Xbox | dongle | 12B6 | MI_03, FF43:0202 | A1 | yes | high (K, HC, LAM) |
| Arctis 1 Wireless Cyberpunk 2077 / Xbox Cyberpunk | dongle | **12D0 / 12D2** | MI_03, FF43:0202 | A1 | **no** | medium (LAM only) |
| Arctis 7X (2020, USB-C dongle) | dongle | 12D7 | MI_03, FF43:0202 | A1 | yes | medium (HC only) |
| Arctis 7P (2020, USB-C dongle) | dongle | 12D5 | MI_03, FF43:0202 | A1 | yes | medium (HC only) |
| Arctis 9 (2.4 GHz + BT) | dongle | 12C2 (+12C4 "later revision, not verified" per HC) | **MI_00** (K, HC); LAM says MI_02 FFC0:0001 (unconfirmed) | A9 (§2.3) | yes (**parse bug**) | high for protocol, medium for iface |
| Arctis 9X | Xbox Wireless (GIP) | 12B1 (firmware path only) | not HID (AVNERA/LIGHTXIO transport) | – | no | high: not possible |
| Arctis Pro Wireless | base station | **1290** (HID); 1294 = its USB-audio device | **MI_00, FF00:0001**, In/Out 33, Feat 1025, **unnumbered** | APW (§2.4) | table-only ("desteklenmiyor") | medium-high |
| Arctis 7+ / 7+ Destiny | dongle USB-C | 220E / 2236 | MI_03, FFC0:0001 | NOVA-B0, level 0..4 (§2.5) | yes | high |
| Arctis 7P+ / 7X+ | dongle | 2212 / 2216 | MI_03, FFC0:0001 | NOVA-B0, level | yes | high |
| Arctis Nova 7 / 7X / 7X white / Diablo / WoW / 7P (gen1 firmware) | dongle | 2202, 2206, 223A, 227A, 220A, 22A4 (and 2258, see conflict) | MI_03, FFC0:0001 (async events on MI_05) | NOVA-B0, level 0..4 | yes | high |
| Arctis Nova 7 family on "Gen 2 / upgrade" firmware | dongle | 227E, 22A1, 22A5, 22A7, 22A9, 22AD, 229E, 2298, **22AB** | MI_03, FFC0:0001 | NOVA-B0, percent | yes except **22AB** | high |
| Arctis Nova 4 / 4X | dongle | **12F2 / 12F6** | MI_03, FFC0:0001 | NOVA-B0, level 0..4 | **no** | medium (LAM only) |
| Arctis Nova 5 / 5X / 5X white | dongle | 2232 / 2253 / **2264** | MI_03, FFC0:0001 | NOVA5-B0 (§2.6) | yes except **2264** | high (HC+LAM; K disagrees, see conflicts) |
| Arctis Nova 3P / 3X Wireless | dongle | **2269 / 226D** | MI_03, FFC0:0001 | NOVA5-B0 | **no** | high (HC+LAM) |
| Arctis Nova 3 (wired) | cable | 12EC | – | no battery | no | high |
| Arctis Nova Pro Wireless / X / X white | base station | 12E0 / 12E5 / **225D** | MI_04 | NPW (§2.7) | yes except **225D** | high |
| Arctis Nova Pro (wired) | cable | 12CB, 12CD, 12FA | – | no battery | no | high |
| Arctis Nova Elite | base station | **2244, 2270, 2272** | MI_03, FFC0:0001, **report ID 0x01** | ELITE (§2.8) | **no** | medium (LAM only) |
| Arctis Nova Pro Omni (GameHub) | hub | **2290** | MI_03, FFC0:0001 (two collections on MI_03; pick FFC0), report ID 0x01 | ELITE | **no** | medium-high (HC, captured, issue #584) |
| Arctis GameBuds / GameBuds X | USB-C dongle | **230A / 2317** | MI_03, FFC0:0001 | BUDS (§2.9) | **no** | high (HC+LAM) |
| Arctis GameBuds / X charging case (USB) | cable | 230C / 231A | MI_00, FFC0:0001 | BUDS-CASE | no | low-medium (LAM) |
| Arctis 5 (2017/2019), Arctis 3, Arctis Prime | cable | 1250, 1251, 12AA, 12A8, … | – | wired, no battery | no | high |
| Arctis 3 Bluetooth, Arctis 9/Nova BT side, Nova 7 BT side | Bluetooth | – | – | Windows BT battery (HFP) if Windows shows %; otherwise nothing | (generic BT path) | medium |
| Siberia 800 / Siberia 840 / H Wireless | base station | **unknown, no source found** | unknown | probably APW-like (LAM: the Arctis Pro Wireless spec `include`s "siberia-840" for its battery API) | no | low |

### SteelSeries mice (VID 1038)

| Model | PID wireless / wired | iface | Protocol | Have? | Conf. |
|---|---|---|---|---|---|
| Aerox 3 Wireless (+CS2 ed.) | 1838, 1878 / 183A, 187A | MI_03 | AEROX (§2.10) | yes | high (RC) |
| Aerox 5 Wireless | 1852, 185C, 1860 / 1854, 185E, 1862 | MI_03 | AEROX | yes | high |
| Aerox 9 Wireless | 1858, 1874 / 185A, 1876 | MI_03 | AEROX | yes | high |
| Prime Wireless / Prime Mini Wireless | 1840 / 1842; 1848 / 184A | MI_03 | AEROX | yes | high |
| Rival 3 Wireless / Gen 2 | 1830 / 1872 (2.4 GHz) | MI_03 | RIVAL-AA (§2.11) | yes | high |
| **Rival 650 Wireless** | **1726 / 172B** | **MI_00** | RIVAL-AA | **no** | high (RC) |
| Apex Pro Mini Wireless, Apex Pro TKL Wireless, other wireless keyboards | ? | ? | **no public battery protocol found** | no | – |

### HyperX headsets (HP VID 03F0, older Kingston VID 0951)

| Model | Conn. | VID:PID | iface / usage | Protocol | Have? | Conf. |
|---|---|---|---|---|---|---|
| Cloud II Wireless (HP) | dongle | 03F0:0696, 03F0:018B | FF90:0303 | HX-BB (§3.1) | yes | high |
| **Cloud Stinger 2 Wireless** | dongle | **03F0:0D93** | same as Cloud II HP (HH puts it in the same file) | HX-BB | **no** | medium (HH, user report) |
| Cloud II Wireless (Kingston) | dongle | 0951:1718 | vendor collection (HH probes every interface on Windows; HC gives none) | HX-KING (§3.2) | table-only | medium (HC+HH) |
| **Cloud Flight S** | dongle | **0951:16EA, 0951:16EB** (HH also lists 0951:0B92, unexplained) | same | HX-KING | **no** | medium (HH, PR #19, issue #24) |
| Cloud Flight (Kingston) | dongle | 0951:16C4, 0951:1723, **0951:1749** (Flight for PS) | **FF53:0303** (status), FFC0 = power/mute events | HX-FLIGHT (§3.3) | table-only | high (HC, HH, srn) |
| **Cloud Flight (HP)** | dongle | **03F0:0E90** | same | HX-FLIGHT | **no** | medium (HH issue #30) |
| Cloud Alpha Wireless | dongle | 03F0:098D (HH also lists 1743, 1765 under VID 03F0, **VID unverified**) | vendor page | HX-ALPHA (§3.4) | yes | high |
| **Cloud Alpha 2 Wireless** | base station | **03F0:08BE** (control MCU; 03F0:0ABE = audio) | **MI_02, FF13:FF00** | HX-ALPHA2 (§3.5) | **no** | high (HC, verified on Windows) |
| **Cloud III S Wireless** | dongle | **03F0:02CC** (HH also 03F0:06BE) | **MI_03, usage page 0x01C0** (not ≥FF00!), usage 0x0001 | HX-3S (§3.6) | **no** | high (HC+HH) |
| **Cloud III Wireless** | dongle | **03F0:05B7** (HH: "possible" 03F0:0C9D) | unknown (HH probes) | HX-66 (§3.7) | **no** | medium |
| **Cloud II Core Wireless** | dongle | **03F0:069F, 03F0:0995** | unknown (probe) | HX-66 | **no** | medium |
| Cloud Stinger Core Wireless (DTS) | dongle | 03F0:0A8E | – | only a test branch in HH, no protocol | no | – |
| Cloud Stinger (Core) Wireless (old, Kingston) | dongle | ? | – | no source | no | – |
| Cloud Orbit (S) | cable/USB | – | – | no battery source | no | – |
| Cloud MIX / MIX 2 | BT + cable | – | – | BT: Windows battery if HFP reports it; MIX 2 is WIP in HH | – | low |
| **Pulsefire Dart (mouse)** | dongle / cable | **0951:16E1** / 0951:16E2 | wireless MI_02 FF00, wired MI_01 FF13 | HX-NGEN2 (§3.8) | **no** | medium-low |
| Pulsefire Haste / Haste 2 Wireless, Pulsefire Dart HP, Alloy Origins / Alloy wireless keyboards | | | | no public battery protocol found | no | – |

---

## 2. SteelSeries protocols

### 2.1 A1: Arctis 1 / 1X / 7X / 7P / Cyberpunk (12B3, 12B6, 12D0, 12D2, 12D5, 12D7)
- Interface MI_03, collection **UsagePage 0xFF43, Usage 0x0202** (HC, LAM). Numbered report 0x06, 31-byte packets.
- Write `06 12` (padded to OutLen). Reply: `[0]=06 [1]=12 [2]=connection (1 disconnected, 3 connected) [3]=battery % 0..100 [4]=mic mute`.
- No charging info. Read-only: yes.
- Sources: HC `steelseries_arctis_1.hpp` (battery byte 3, status byte 2, offline 0x01); K (`data[2] != 0x01`, `data[3]`); LAM `base_arctis_1_wireless.yaml`. MT probes `06 12` byte 3 first.
- Never send: `06 09` (save), `06 35` (sidetone), `06 53` (inactivity timer), `06 01` (reset).

### 2.2 A7: Arctis 7 2017/2019, Arctis Pro (wired) family on this command set (1260, 12AD)
- Interface **MI_05**, which on Windows has **three** collections: `000C:0001`, **`FF43:0202`**, `FF00:0001`. Only FF43:0202 works. HC commit 82e34efa (2026-10-31, PR #616) says the others fail with "HID communication error". LAM says interface 3, but marks that as unconfirmed; K and HC say 5.
- Connection: write `06 14` → `[0]=06 [1]=14 [2]=1 disconnected / 3 connected` (K, LAM).
- Battery: write `06 18` → `[0]=06 [1]=18 [2]=battery % 0..100` (HC, K, LAM, MT).
- No charging info. Read-only: yes.
- Never send: `06 09` (save), `06 35`, `06 51`, `06 55`, `06 33`, `06 45`, `06 01`.

### 2.3 A9: Arctis 9 (12C2, 12C4?)
- Interface **MI_00** (K `sync_interface = 0`, HC `interface_id 0`). LAM says MI_02 FFC0:0001, but unconfirmed. Unnumbered reports.
- Write `00 20 00…` (info table). The reply does **not** echo 0x20. Kernel: `data[0]==0xAA && data[1]==0x01` → online, `data[3]` raw battery, `data[4]==1` charging. Off: data[0] = 0x55 (no status) or 0x03 (stale).
- In the Windows buffer: `[0]=00 [1]=AA [2]=01 (rf_status, connected) [3]=voltage hi [4]=battery raw 0x64..0x9A → (raw-0x64)*100/0x36 [5]=1 charging`. LAM names [3]/[4] "bat_voltage_hi/lo" and [5] "bat_status". HC maps hidapi byte 3 (= Windows [4]) over 0x64..0x9A.
- Read-only: yes. Never send `00 90` (save), `06 00` (sidetone), `04 00` (timer).

### 2.4 APW: Arctis Pro Wireless (1290)
- Windows HID layout (HC issues #633/#634/#588, user dumps):
  - `1038:1290 MI_00 FF00:0001 In33 Out33 Feat1025` ← use this
  - `1038:1290 MI_01 FFC0:0001 In33 Out0` (push events)
  - `1038:1294 MI_05 000C / FF00` is the audio device; don't use it.
- **Unnumbered** reports (LAM, verified on hardware: "replies carry no report-id byte nor echo the command").
- **Why HC fails on Windows**: HC writes `41 AA …`/`40 AA …` with no leading 0x00, so Windows takes 0x41/0x40 as the report ID and the base station never answers ("Operation timed out"). A user patch in HC #588 that prepends `0x00` fixed it on the user's hardware. That patch is not merged.
- Connection: write `00 41 AA 00…` (33 bytes) → Windows `[1]` = **0x04 online / 0x02 offline** (HC). Medium confidence; LAM doesn't model 0x41.
- Battery: write `00 40 AA 00…` → Windows `[1]` = level **0..4** (×25 %). LAM's hardware capture shows `0x40 -> 01 00 …`. Coarse level only, no charging.
- The reply does not echo the command, so accept the first input report after the write, with a short timeout. MI_01 is a different handle, so its push reports won't interfere.
- Read-only: `40 AA` and `41 AA` yes; `12 AA` (get_settings) is also a read.
- **Never send**: `09 AA` (save_to_flash, per LAM), `90 AA` (HC "save state"), `39 AA`, `3C AA`, `27 AA`, `55 AA`, `83 AA`, `2E`, `85 AA`, `89 AA`, `60 AA`, `62 AA`, `63 AA`, `3E AA`.
- Siberia 800/840 likely share the `40 AA` battery API (LAM: APW spec `include`s "siberia-840" for battery/save). PIDs are unknown, so we can't use this.

### 2.5 NOVA-B0 (Arctis 7+ family, Nova 7 family, Nova 4)
- MI_03, **FFC0:0001**, unnumbered, 64-byte. Write `00 B0`.
- Reply (Windows): `[0]=00 [1]=B0 [2]=radio connection [3]=battery [4]=charging [5]=chatmix game [6]=chatmix chat`.
  - Radio connection: 0 not paired/not searching, 1 not paired/searching, 2 paired/not connected, **3 connected** (LAM, K uses `==3`).
  - Battery: 0..4 (gen1 Nova 7, 7+, Nova 4) **or** 0..100 (Gen 2 / upgrade-firmware PIDs).
  - Charging: 0 unknown/headset off, **1 charging**, **2 plugged in, not charging (= full)**, 3 discharging (LAM). This confirms our own Nova 7 Gen 2 "02 = full" assumption.
- Arctis 7+ battery range is declared 0..5 in LAM but mapped 0..4; clamp to 4.
- Push events (unsolicited input on **MI_05**, FF00:0001, K + LAM):
  - `B7 xx` battery
  - `B9 xx` connection (3 = connected)
  - `BB xx` charging (1 = charging)
- Discrete vs percent per PID (HC + K): discrete = 2202, 2206, 220A, 223A, 227A, 22A4 (+ Nova 4 12F2/12F6, 7+ family). Percent = 227E, 22A1, 22A5, 22A7, 22A9, 22AD, 229E, 2298, 22AB.
  - **Conflict on 2258** (Nova 7X white): HC and K say percent, LAM says discrete. A sanity rule handles both: if value ≤ 4 and the PID is in a "discrete" list → ×25.
- Never send: `00 09` (save), `00 39`, `00 37`, `00 33`, `00 A3`, `00 AA` (audio mode switch on BT models!).

### 2.6 NOVA5-B0 (Nova 5 / 5X / 5X white, Nova 3P / 3X Wireless)
- MI_03, FFC0:0001, unnumbered. Write `00 B0`.
- Reply (Windows): `[0]=00 [1]=B0 [2]=radio connection (3 connected, 2 paired-not-connected) [3]=unused [4]=battery % [5]=charging (0..3 as above)`.
- HC (both files) and LAM agree. **K disagrees for 2253**: it reads battery at Windows [3]. Our [4] follows HC+LAM.

### 2.7 NPW: Nova Pro Wireless (12E0, 12E5, 225D)
- MI_04, numbered report 0x06, 31-byte writes. Write `06 B0` → reply:
  - `[0]=06 [1]=B0 [2]=bt_power [3]=bt_call [4]=bt_mode [5]=bt_status`
  - `[6]=headset battery 0..8`
  - `[7]=spare battery in base 0..8`
  - `[14]=radio (1,2,4,8; 8 connected)`
  - `[15]=headset battery status`: 1 disconnected, 2 charging, 4 charged, 8 discharging (LAM, HC)
- Alternative: `06 B7` → `[2]=headset 0..8 [3]=charger 0..8 [4]=status`.
- Never send `06 09`, `06 8D`, `06 49`, or the settings writes.

### 2.8 ELITE: Nova Elite (2244, 2270, 2272), Nova Pro Omni (2290)
- MI_03, **FFC0:0001** collection; Omni's MI_03 has two collections. Numbered report **0x01**, 64-byte.
- Write `01 B0` → same layout as NPW, but:
  - `[6]` = headset battery **0..100 %**
  - `[7]` = charger/spare battery %
  - `[14]` = radio (8 connected)
  - `[15]` = status: 1 offline, 2 charging, 4 plugged-not-charging, 8 discharging
- Omni: the hub also sends unsolicited report ID 0x07 on the same interface. Skip anything that isn't `01 B0` (HC).
- Never send `01 09` (save, after a 500 ms sleep), `01 8D`, `01 49`, `01 27`, `01 37`, `01 B3`, …

### 2.9 BUDS: Arctis GameBuds / GameBuds X dongle (230A, 2317)
- MI_03, FFC0:0001. Write `00 B0` → `[0]=00 [1]=B0 [2]/[3] = BT left/right connection [4]/[5] = 2.4 GHz left/right connection (3 = active/out of case, 2 = docked/off) [6]/[7] = left/right battery %`.
- No charging info (a docked bud powers off). Show min(active buds). Sources: HC (hidapi 3/4/5/6 → Windows 4/5/6/7), LAM `base_arctis_gamebuds_dongle.yaml`.
- Case over USB (230C/231A): MI_00, FFC0:0001, write `00 B7` → `[2]` L %, `[3]` R %, `[4]` case %, `[5..7]` charging (0 discharging, 1 charging, 2 full). From LAM only, low-medium.
- Never send `00 AA` (audio mode), `00 C1`, `00 27`, `00 19`, `00 BD`, `00 B9`/`00 B8` (on GameBuds these are *writes*: transparency/ANC).

### 2.10 AEROX (Aerox 3/5/9 Wireless, Prime Wireless, Prime Mini Wireless)
- MI_03 (RC `endpoint: 3`), unnumbered. Wired: write `00 92`. Via dongle: `00 D2` (RC ORs 0x40 into the command).
- Reply Windows `[1]=echo? [2]=battery byte`: bit7 = charging, level = ((b & 0x7F) − 1) × 5. RC reads 2 bytes and uses `data[1]` → Windows [2]. Matches our code.

### 2.11 RIVAL-AA (Rival 3 Wireless 1830, Rival 3 Wireless Gen 2 1872, Rival 650 Wireless 1726/172B)
- Rival 3 W: MI_03. **Rival 650: MI_00** (RC `endpoint: 0`). Write `00 AA 01`.
- Reply (RC reads 3 bytes, level = `data[0]`, charging = `data[2]`) → Windows `[1]=%`, `[3]≠0 charging`. Matches our parsing for Rival 3.
- Never send `00 09` (save), `00 90 00` (sleep timer readback is fine, but skip it anyway), `00 20`/`00 17`/`00 19`/`00 15`/`00 2B`.

---

## 3. HyperX protocols

### 3.1 HX-BB: Cloud II Wireless HP (03F0:0696, 018B), Cloud Stinger 2 Wireless (03F0:0D93)
- Collection **FF90:0303** (HC), numbered report 0x06, 52-byte writes, 20-byte replies.
- `06 FF BB 02` → `[0..3] echo`, `[5..6]` voltage? (big-endian), **`[7]` = battery %**.
- `06 FF BB 03` → `[4]=1` charging.
- `06 FF BB 01` = wireless connection status (HH has it commented out, not confirmed).
- HH may also see `21 BB …` replies (report 0x21) on the DTS variants.
- Gets are 0x01..0x0E. **Never send** sets: `0x20` (mute), `0x21` (sidetone), `0x22` (auto-shutdown), `0x23` (sidetone vol), `0x13`.
- Stinger 2: HH issue #6, the PID was added at a user's request; full test results not seen → medium.

### 3.2 HX-KING: Cloud II Wireless Kingston (0951:1718), Cloud Flight S (0951:16EA/16EB)
- 62-byte write, report 0x06: `06 00 02 00 9A 00 00 68 4A 8E 0A 00 00 00 BB <cmd> 00…` (bytes 0..15 fixed; HC/HH).
- HC first does a GetInputReport(0x06) (a read) and waits 100 ms.
- Reply: report **0x0B**: `[0]=0B [2]=BB [3]=cmd`.
  - cmd 02 → `[7]` = battery %
  - cmd 03 → `[4]=1` charging
  - cmd 01 → connection status at `[4]` (HH)
- Interface/usage page **not documented**. HH probes every interface on Windows, which we don't do. Needs a `--dump` from real hardware.
- Never send cmd 0x18 (set auto-shutdown), 0x19 (sidetone), 0x1A is a get but skip it.

### 3.3 HX-FLIGHT: Cloud Flight (0951:16C4, 1723, 1749; 03F0:0E90)
- Collection **FF53:0303** (srn/hyperx-cloud-flight-wireless: usage page 65363, usage 771), report 0x21.
- Write `21 FF 05 00…` (20 bytes) → reply length 15 or 20: `[0]=21 [1]=FF [2]=05 [3..4] = voltage mV big-endian`.
  - Voltage > 0x100B (4107 mV) = **charging** (no % while charging). HH treats `[3]==0x10 && [4]>=20` or `[3]>=0x11` as charging.
  - Voltage → %: HH table, mV thresholds 3328, 3584, 3674, 3704, 3732, 3744, 3754, 3764, 3774, 3784, 3794, 3804, 3824, 3840, 3860, 3890, 3910, 3940, 3960, 3970 → 5..100 % in steps of 5. HC uses a polynomial.
- Passive events on the **FFC0** collection (2-byte):
  - `64 01` power on, `64 03` power off (= offline)
  - `65 04` muted
- Read-only: yes. Confidence high (HC, HH, srn all agree).

### 3.4 HX-ALPHA: Cloud Alpha Wireless (03F0:098D)
- Report 0x21, 31-byte writes:
  - `21 BB 03` → `[3]`: 1 = off (HC); HH says 2 = connected
  - `21 BB 0C` → `[3]=1` charging
  - `21 BB 0B` → `[3]=%`
- HC returns no % while charging; HH reads it anyway.
- Unsolicited push codes, HH: `21 BB 25` battery, `21 BB 26` charging, `21 BB 24` wireless.
- Never send `21 BB 10/11/12/13/15/16/17/19`.

### 3.5 HX-ALPHA2: Cloud Alpha 2 Wireless (03F0:08BE)
- **MI_02, FF13:FF00**, 64-byte, first byte = command (acts as report ID on Windows; HC was verified on Windows).
- `52 01` → reply `53 01 <connected>`: `[2]=0` offline.
- `50 02` → reply `51 02`: `[2]=%`, `[3]=charge state (1 charging)`, `[4..5]=temp °C i16 LE`, `[6..7]=mV u16 LE`.
- The base also ACKs every command with `FF 01`, NACKs with `FF 02` (command echo at `[14]`/`[15]`), and pushes `FB xx` (`FB 0A 01/00` link up/down). NGENUITY polls the same interface, so filter on `[0]==0x51 && [1]==0x02`.
- **Never send `60 01`** (writes the whole audio block).

### 3.6 HX-3S: Cloud III S Wireless (03F0:02CC; HH also 03F0:06BE)
- MI_03, **usage page 0x01C0**, usage 0x0001, report 0x0C, 64-byte. Request layout `0C 02 03 <01=read> 00 <op>`.
  - op 02 → `[6]=02` connected / 00 off
  - op 06 → `[6]=%` (0xFF when off), `[7..8]=mV BE`
  - op 48 → `[6]=1` charging
- The reply has the same header with `[3]=01` and `[5]=op`.
- **Never** send byte `[3]=00` (that is a write), or ops 0D, 4A, 5F.
- Linux-only quirk (dongle stops forwarding after a partial descriptor read): not relevant on Windows.
- HH says it "may not respond correctly to some queries" (HH #36).

### 3.7 HX-66: Cloud III Wireless (03F0:05B7, maybe 0C9D), Cloud II Core Wireless (03F0:069F, 0995)
- Report 0x66 (102). Cloud III: 62-byte; Core: 64-byte. Write `66 <cmd> 00…`; **cmd ≥ 0x80 are gets**:
  - `0x89` battery → reply `[0]=66 [1]=89 (or push id 0x0D) [2],[3] state [4]=%` (ignore if [2]==0 && [3]==0)
  - `0x8A` charging → `[2]`
  - `0x82` wireless status → `[2]==1` connected
- Interface/usage unknown (HH probes). Medium-low.
- **Never send cmds < 0x80** (0x01..0x05, 0x0F, 0x1E = reset SIRK!).

### 3.8 HX-NGEN2: Pulsefire Dart (0951:16E1 wireless MI_02 FF00; 16E2 wired MI_01 FF13)
- 64-byte. Write `51` (heartbeat) → reply `51 00 00 03 <%> <charging 0/1> …` (santeri3700 repo, hyperx-pulsefire-battery).
- Whether byte 0 is a report ID on Windows is **not documented**. If unnumbered: write `00 51`, read `[1]=51 [5]=% [6]=charging`.
- Medium-low. Never send `D0`..`DE` (`DE FF` = save to flash).

---

## 4. Bugs and risks in our current code (`MoreDevices.cs`, `PilMonitor.cs`, `tools/detect.ps1`)

1. **Arctis 9 can never read (bug, high confidence).** `Mode.Arctis9` matches `b[1] == 0x20`, but the reply doesn't echo 0x20. Windows `[1]=0xAA [2]=0x01` online (`0x55`/`0x03` at [1] = off; K). Fix: match `b[1]==0xAA && b[2]==0x01` for online, treat `[1]==0x55/0x03` as offline. Offsets [4]/[5] are right.
   - Interface: K and HC use MI_00. Our "lowest-numbered vendor collection" probably lands there, but it's better to prefer `Iface==0`.
2. **Arctis 7 picks the wrong collection (high risk).** `Pick` takes the first `MI_05 && UsagePage>=0xFF00 && OutLen>=2`. On Windows MI_05 has both `FF43:0202` and `FF00:0001`; only FF43:0202 works (HC PR #616). Fix: require `UsagePage==0xFF43 && Usage==0x0202`.
   - Same for **Arctis 1 family** on MI_03 (FF43:0202 per HC/LAM).
   - Also add the connection query `06 14` (`[2]==3`). Today a powered-off Arctis 7 shows the last/garbage value as "connected".
3. **Arctis Pro Wireless (1290) has no reader at all**, so PilMonitor shows nothing. It is now known: MI_00 FF00:0001, write `00 40 AA` → `[1]` 0..4 (§2.4).
4. **Arctis 7+ online test is too loose:** `connected = r[2] != 0x01`. 0 and 2 also mean not connected (LAM, K). Use `r[2]==0x03`. The same applies to `Nova5` (`r[2] != 0x02`) → use `==0x03`.
5. **NovaPct online test** (`r[2]==0x03`) is correct per LAM/K. HC uses `[4]!=0`. Both are fine.
   - `[4]==2` = "plugged in, not charging" = full: our Gen 2 assumption is now confirmed by LAM.
   - NovaLevel treats `[4]==2` as charging. It should be full/plugged.
6. **PID 2258 (Nova 7X white) mode conflict:** we have it in NovaPct (agrees with HC and K), LAM says discrete 0..4. Add a guard: in NovaPct, if the PID is 2258 and the value ≤ 4 while connected, multiply by 25? Low priority; needs a real report.
7. **Nova 5 offset conflict:** K reads the 2253 battery at Windows [3]; HC+LAM say [4] (we use [4]). Keep it, and note it in PROTOKOLLER.
8. **Missing PIDs** (all in §1, marked bold): 12D0, 12D2, 12F2, 12F6, 2264, 22AB, 225D, 2244, 2270, 2272, 2290, 2269, 226D, 230A, 2317, 1726, 172B. HyperX: 03F0:0D93, 0E90, 08BE, 02CC, 06BE, 05B7, 069F, 0995; 0951:16EA, 16EB, 1749, 16E1.
9. **HyperX Pick filters:** a Cloud III S reader must *not* use `UsagePage>=0xFF00` (its page is 0x01C0). Cloud Flight's page is FF53 (≥FF00, fine) and needs exactly FF53:0303.
10. **HidConn.Write on unnumbered SteelSeries devices** is correct as long as byte 0 is 0x00 (we do that). HC's Windows failures for 1290 come from *omitting* it, so don't "fix" ours to match HC.
11. Minor: `SteelSeriesMice` Rival match `b[1] <= 100` accepts any report. Rival 650 lives on MI_00, not MI_03.

---

## 5. Not possible / no source

- **Arctis 9X** (12B1): Xbox Wireless/AVNERA transport, no HID battery (LAM backlog E7-S21; HC #308 closed; xone has no battery).
- **Siberia 800 / Siberia 840 / H Wireless**: no PIDs or captures found in any project or ID database. The APW-style `40 AA` is a guess (LAM says APW reuses the siberia-840 battery API). Needs a user's `detect.ps1 -All` VidPid plus a HID dump before anything can be added.
- **Wired headsets** (Arctis 3/5/Pro/Prime, Nova 1/3/Pro wired): no battery.
- **SteelSeries wireless keyboards** (Apex Pro Mini Wireless, Apex Pro TKL Wireless 2023): no public battery protocol (rivalcfg, OpenRGB, kernel: nothing).
- **HyperX** Pulsefire Haste/Haste 2 Wireless, Alloy wireless keyboards, Cloud Stinger Core Wireless (0A8E; HH test branch only), original Cloud Stinger Wireless, Cloud Orbit: no protocol source.
- **Cloud MIX / MIX 2**: Bluetooth. Windows shows battery only if the headset reports it over HFP; otherwise nothing.
- **Vendor apps:** SteelSeries GG and NGENUITY poll the same interfaces. Replies can interleave (HC notes this for Alpha 2 and Nova). Filter replies by header; closing the vendor app is advised if readings fail. GG does **not** hold exclusive access on Windows (MT works alongside it), so this is not a reason for "not detected".

## 6. URLs
- HeadsetControl devices: https://github.com/Sapd/HeadsetControl/tree/master/lib/devices; Arctis 7 Windows fix: commit 82e34efa / PR #616; APW Windows issues: https://github.com/Sapd/HeadsetControl/issues/588 , /633 , /634
- Linux-Arctis-Manager configs: https://github.com/elegos/Linux-Arctis-Manager/tree/HEAD/daemon/device-configs ; matrix: docs/device_compatibility.md ; backlog (9X, APW, Siberia notes): docs/v3-backlog.md
- Kernel: https://github.com/torvalds/linux/blob/master/drivers/hid/hid-steelseries-arctis.c
- rivalcfg: https://github.com/flozz/rivalcfg/tree/master/rivalcfg/devices
- mtadin tray: https://github.com/mtadin/steelseries-wireless-battery-tray
- HyperHeadset: https://github.com/LennardKittner/HyperHeadset (issues #6 Stinger 2 = 03F0:0D93, #24 Flight S, #30 Flight HP 0E90 / Flight PS 0951:1749)
- Cloud Flight: https://github.com/srn/hyperx-cloud-flight-wireless
- Pulsefire Dart: https://github.com/santeri3700/hyperx_pulsefire_dart_reverse_engineering , https://pypi.org/project/hyperx-pulsefire-battery/
