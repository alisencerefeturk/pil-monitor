# Razer / ASUS ROG-TUF / MSI wireless peripherals: battery reading research

Date: 2026-12-12. Scope: Razer (VID 1532), ASUS (VID 0B05), MSI. Read-only research; nothing in the repo was changed.

**Byte offset convention used in this whole file: Windows raw HID buffer, byte [0] = report ID** (0x00 for unnumbered reports).
For Razer the 90-byte openrazer struct therefore starts at [1]. ASUS/G-Helper code already uses this convention (it builds `{reportId, cmd...}`), so ASUS offsets are copied unchanged.

Confidence: **high** = authoritative driver source with many users (openrazer master, G-Helper master); **medium** = maintained Windows tool or open PR tested on hardware by its author; **low** = single small project / forum, conflicts with other sources, or untested.

Sources (all fetched 2026-12-12):
- openrazer master: `driver/razermouse_driver.{c,h}`, `razerkbd_driver.{c,h}`, `razercommon.{c,h}`, `razerchromacommon.c`, `razeraccessory_driver.*`, `razerkraken_driver.h` — https://github.com/openrazer/openrazer/tree/master/driver
- razer-battery-report (Windows, Rust, hidapi; catalog generated from openrazer commit 477f4d6 plus hand-tested additions) — https://github.com/xzeldon/razer-battery-report (`crates/razer-hid/src/{catalog,device,discovery,transport,report}.rs`)
- RazerBatteryTaskbar (Electron/WebUSB) — https://github.com/Tekk-Know/RazerBatteryTaskbar/blob/main/src/main.js (low quality, see conflicts)
- openrazer PR #2974 (BlackShark V2 HyperSpeed, open) — https://github.com/openrazer/openrazer/pull/2974 ; protocol credited to https://github.com/justik13/razer-blackshark-v2-hyperspeed-webhid
- openrazer PR #2862 (BlackShark V2 Pro 2.4, open) — https://github.com/openrazer/openrazer/pull/2862
- HeadsetControl `lib/devices/razer_blackshark_v2_pro_ps.hpp` — https://github.com/Sapd/HeadsetControl
- Ashesh3/razer-device-control (Windows, BlackShark V2 Pro 0555) — https://github.com/Ashesh3/razer-device-control/blob/HEAD/src/protocol.rs
- tcr27/razer-blackshark-battery-info — https://github.com/tcr27/razer-blackshark-battery-info/blob/HEAD/Battery.py
- G-Helper (Windows, C#, HidSharp) — https://github.com/seerge/g-helper/tree/main/app/Peripherals (Mouse/, Keyboard/, Headset/, PeripheralsProvider.cs) and `app/AnimeMatrix/Communication/Platform/WindowsUsbProvider.cs`
- OpenRGB `Controllers/AsusAuraUSBController/AsusAuraMouseController/*` (usage pages, PIDs) — https://gitlab.com/CalcProgrammer1/OpenRGB
- libratbag `src/asus.c` (command table, no battery) — https://github.com/libratbag/libratbag/blob/master/src/asus.c

---

## 1. Device tables

### 1a. Razer mice (protocol: Razer 90-byte feature report, section 2)

"Wait" = delay between SetFeature and GetFeature used by openrazer/razer-battery-report. "If" = USB interface that answers (MI_xx). "Chg" = charging (0x84) supported. "Ours" = present in `MoreDevices.cs` Razer.Models.

| Model | Wired PID | Dongle/receiver PID | Tx | If | Wait | Chg | Ours | Conf |
|---|---|---|---|---|---|---|---|---|
| Mamba (2012) | 0024 | 0025 | FF | 0 | 0.6 ms | yes | no | high |
| Naga Epic | 001F (single PID) | | FF | 0 | 0.6 ms | yes | no | high |
| Ouroboros | 0032 (single PID) | | FF | 0 | 0.6 ms | yes | no | high |
| Naga Epic Chroma | 003E | 003F (dock) | FF | 0 | 0.6 ms | yes | no | high |
| Mamba Chroma (2015) | 0044 | 0045 | FF | 0 | 0.6 ms | yes | no | high |
| Lancehead (2017) | 0059 | 005A | 3F | 0 | 0.6 ms | yes | no | high |
| Atheris | — | 0062 | 1F | 0 | **400 ms** | no (AA) | no | high |
| Lancehead Wireless (2019) | 0070 | 006F | 1F | 0 | 31 ms | yes | no | high |
| Mamba Wireless (2018) | **0073** | **0072** | 3F | 0 | 31 ms | yes | yes, **wired/dongle swapped** | high |
| Viper Ultimate | 007A | 007B | FF | 0 | 59.9 ms | yes | yes | high |
| DeathAdder V2 Pro | 007C | 007D | 3F | 0 | 59.9 ms | yes | yes | high |
| Pro Click | 0080 | 0077 | 1F | 0 | 31 ms | yes | yes | high |
| Basilisk X HyperSpeed | — | 0083 | FF | 0 | 31 ms | no (AA) | yes | high |
| Basilisk Ultimate | 0086 | 0088 | 1F | 0 | 31 ms | yes | yes | high |
| Naga Pro | 008F | 0090 | 1F | 0 | 0.6 / 31 ms | yes | yes | high |
| Orochi V2 | — | 0094 (BT: 0095) | 1F | 0 | **400 ms** | no (AA) | yes (0094) | high |
| Pro Click Mini | — | 009A | 1F | 0 | 31 ms | yes | no | high |
| DeathAdder V2 X HyperSpeed | — | 009C | 1F | 0 | 31 ms | no (AA) | no | high |
| Viper Mini SE | 009E | 009F | 1F | 0 | 59.9 ms | yes | no | high |
| Viper V2 Pro | 00A5 | 00A6 | 1F | 0 | 31 ms | yes | yes | high |
| Naga V2 Pro | 00A7 | 00A8 | 1F | 0 | 31 ms | yes | yes | high |
| Basilisk V3 Pro | 00AA | 00AB | 1F | 0 | 31 ms | yes | yes | high |
| Cobra Pro | 00AF | 00B0 | 1F | 0 | 31 ms | yes | yes | high |
| HyperPolling Wireless Dongle (4K/8K, many mice) | — | 00B3 | 1F | 0 | 59.9 ms | yes | yes | high |
| Naga V2 HyperSpeed | — | 00B4 | 1F | 0 | 31 ms | no (AA) | no | high |
| DeathAdder V3 Pro | 00B6 | 00B7 | 1F | 0 | 31 ms | yes | yes | high |
| DeathAdder V3 Pro (alt) | 00C2 | 00C3 | 1F | 0 | 31 ms | yes | yes | high |
| Viper V3 HyperSpeed | — | 00B8 | 1F | 0 | 59.9 ms | no (AA) | no | high |
| Basilisk V3 X HyperSpeed | — | 00B9 | 1F | 0 | 31 ms | no (AA) | yes | high |
| DeathAdder V4 Pro | 00BE | 00BF | 1F | 0 | 31 ms | yes | no | high |
| Viper V3 Pro | 00C0 | 00C1 | 1F | 0 | 31 / 59.9 ms | yes | yes | high |
| DeathAdder V3 HyperSpeed | 00C4 | 00C5 | 1F | 0 | 31 ms | yes | yes | high |
| Pro Click V2 Vertical | 00C7 | 00C8 | 1F | 0 | 31 ms | yes | no | high |
| Basilisk V3 Pro 35K | 00CC | 00CD | 1F | 0 | 31 ms | yes | no | high |
| Pro Click V2 | 00D0 | 00D1 | 1F | 0 | 31 ms | yes | no | high |
| Basilisk Mobile | 00D3 | 00D4 | 1F | 0 | 31 ms | no | no | high |
| Basilisk V3 Pro 35K Phantom Green | 00D6 | 00D7 | 1F | 0 | 31 ms | yes | no | high |
| Cobra HyperSpeed | 00DA | 00DB | 1F | 0 | 31 ms | yes | no | high |
| Viper V3 Pro SE | 00DE | 00DF | 1F | 0 | 31 / 59.9 ms | yes | no | high |
| Orochi V2 (2026) | — | 00E0 | 1F | 0 | **400 ms** | no (AA) | no | high |
| Basilisk V4 Pro | 00E2 | 00E3 | 1F | **3** | 59.9 ms | yes | no | medium (openrazer issue #2958 via razer-battery-report) |
| Viper V4 Pro | 00E5 | 00E6 | 1F | **3** | 59.9 ms | yes | no | high (openrazer master) |
| Naga V3 Pro | 00E7 (if 0) | 00E8 (**if 3**) | 1F | 0/3 | 31 / **99.9 ms** | yes | no | medium (openrazer PR #2904 via razer-battery-report) |

Notes:
- openrazer also lists Basilisk V3 35K (00CB, a wired-only mouse) under charge_level with Tx 1F — looks like a copy-paste slip; do not add.
- Orochi V2 over Bluetooth (0095) and other BT Razer mice: on Windows prefer the generic Windows Bluetooth battery path; feature reports over HOGP not verified.
- Razer Mouse Dock Pro (00A4) and Mouse Dock V2 Pro (00F1): openrazer has no battery for docks. RazerBatteryTaskbar lists 00A4 with Tx 1F (**low**, untested by us); the dock probably relays the mouse's answer. Not recommended without a tester.
- The HyperPolling dongle (00B3) does not tell which mouse is paired; display as "Razer HyperPolling" or ask its serial (0x00/0x82, read) — not needed for battery.

### 1b. Razer keyboards (same protocol)

| Model | Wired PID (Tx, If) | Wireless PID (Tx, If, wait) | Ours | Conf |
|---|---|---|---|---|
| BlackWidow V3 Pro | 025A (3F, if 2, 0.6 ms) | 025C (9F, if 2, 4.9 ms) | both | high |
| BlackWidow V3 Mini HyperSpeed | 0258 (1F, if 3) | 0271 (9F, if 3, 4.9 ms) | both | high |
| DeathStalker V2 Pro | 0292 (1F, if 3) | 0290 (9F, if 2, 4.9 ms) | both | high |
| DeathStalker V2 Pro TKL | 0298 (1F, if 3) | 0296 (9F, if 2, 4.9 ms) | both | high |
| BlackWidow V4 Mini HyperSpeed | **02B9** (1F, if 3) | 02BA (9F, if 3, 4.9 ms) | wireless only | high |
| BlackWidow V4 TKL HyperSpeed | **02D7** (1F, if 3) | 02D5 (9F, if 2, 4.9 ms) | wireless only | high |
| BlackWidow V4 Low-profile TKL HyperSpeed | **02D4** (1F, if 3) | 02D2 (9F, if 2, 4.9 ms) | wireless only | high |
| Joro | **02CD** (1F, if 3; single PID in openrazer, wired/dongle not distinguished) | — | no | medium |

No source for: BlackWidow V4 Pro 75% wireless, Pro Type Ultra, Huntsman V3 Pro (wired only, no battery), Huntsman Mini (wired only).

### 1c. Razer headsets / controllers

| Model | PID | Battery path | Read-only? | Conf |
|---|---|---|---|---|
| BlackShark V2 HyperSpeed | 0565 (dongle), 056E (USB cable) | MediaTek report 0x02, usage page 0xFF14, cmd 0x21 / 0x2A (section 3) | **yes** (getters only, no mode switch) | medium (open PR #2974, author tested on hardware) |
| BlackShark V2 Pro 2.4 (2023, RZ04-0453) | 0555 (dongle; headset id 0556) | Airoha/"PA" frame, report 0x02, usage page 0xFF00, if 3, cmd type 0x03 id 0x21 / 0x2A (section 4) | **no**: every source sends `set_remote_mode` (0xE1) before queries | medium (PR #2862 + 2 Windows/Linux tools agree on bytes) |
| BlackShark V2 Pro for PlayStation | 1014 (dongle) | same family; active read needs remote mode; **passive notifications** possible (section 4b) | passive listening = yes; active = no | medium (HeadsetControl) |
| BlackShark V2 Pro (2020, RZ04-0322) | 0528 | Only RazerBatteryTaskbar claims the 90-byte feature protocol with Tx 3F works | unknown | **low** (PR #2862 says the 90-byte protocol reads all zeros on 0555; nothing verified for 0528) |
| BlackShark V3 / V3 Pro, Barracuda X (2022: 0552), Barracuda / Barracuda Pro, Kraken V3 Pro, Kraken V4 Pro, Kaira Pro / Kaira X, Nari / Nari Ultimate | various | no public protocol found | — | none |
| Wolverine V2 Pro / V3 Pro, Kishi (V1/V2/Ultra) | — | no public battery protocol found; Kishi has no battery (phone powered) | — | none |

---

## 2. Razer mouse/keyboard protocol (90-byte feature report)

Verified against openrazer master `razercommon.h` (struct), `razercommon.c` (CRC), `razerchromacommon.c` (`get_battery_level` = class 0x07 id 0x80 size 0x02; `get_charging_status` = 0x07/0x84/0x02), and razer-battery-report (Windows/hidapi, feature report ID 0, 91-byte buffer).

**Request (HidD_SetFeature, 91 bytes, report ID 0):**

| idx | value | meaning |
|---|---|---|
| 0 | 00 | report ID |
| 1 | 00 | status |
| 2 | Tx (1F/3F/9F/FF) | transaction id (per model, tables above) |
| 3..4 | 00 00 | remaining packets (big endian) |
| 5 | 00 | protocol type |
| 6 | 02 | data size |
| 7 | 07 | command class |
| 8 | 80 battery / 84 charging | command id |
| 9..88 | 00 | arguments (80 bytes) |
| 89 | XOR of [3]..[88] | CRC (openrazer: struct bytes 2..87; **Tx and status are not in the CRC**) |
| 90 | 00 | reserved |

Concrete: battery request CRC = 02^07^80 = **0x85**; charging request CRC = 02^07^84 = **0x81** (independent of Tx).

**Response (HidD_GetFeature, 91 bytes, report ID 0) after the model's wait:**
- [1] status: 00 new (not processed yet), 01 busy, 02 success, 03 failure, 04 timeout/no response (device asleep/off/out of range), 05 not supported.
- [3..4], [7], [8] must echo the request (openrazer and razer-battery-report both check remaining_packets + class + id).
- [10] = arguments[1] = value. Battery 0..255 → percent = round(v × 100 / 255). Charging: [10] != 0 → charging.
- openrazer treats status 01 (busy) as success; razer-battery-report retries instead (up to 5 tries, 10 ms apart) because a busy reply carries no guaranteed payload. Retrying is the safer choice.

**Read-only:** yes. 0x07/0x80 and 0x07/0x84 are getters (setters in the Razer protocol have the high bit pattern of other classes; we only send class 07 ids 80/84). Serial (00/82) is also a read if ever needed.

**Windows notes:**
- Feature reports go to the collection on the interface in the "If" column. razer-battery-report prefers the mouse TLC (usage page 0x0001 usage 0x0002) of that interface and opens with hidapi (falls back to zero-access handle); our `FeatLen >= 91` filter plus zero-access fallback is equivalent and also covers interface 3 devices.
- Vendor app: Synapse does not have to be closed, but it talks on the same feature report; interleaving gives echo mismatches or busy. The echo check handles it; if reads keep failing, closing Synapse helps (already in AGENTS.md).
- Sleeping mouse behind a dongle: status 04 (or no answer). Do not mark as error; show "uykuda / kapalı".

---

## 3. Razer BlackShark V2 HyperSpeed (0565 dongle / 056E cable) — read-only, recommended to add

Source: openrazer PR #2974 `driver/razerblacksharkv2_protocol.h` + `razerblacksharkv2_driver.c` (head 13df519), protocol credited to justik13/razer-blackshark-v2-hyperspeed-webhid. Author reports tests on real hardware, firmware v1.7.0.0, wired and wireless. Confidence **medium** (not merged, not tested by us).

- Collection: vendor usage page **0xFF14**, report ID **0x02**, 64-byte output report (written with HidD_SetOutputReport / WriteFile), reply arrives as 64-byte input report ID 0x02 (ReadFile on the same collection).
- Request (64 bytes):
  - [0] = 0x02
  - [2] = 0x60 | seq (seq 0..31, increment per request)
  - [6] = 4 + payload_count (= 0x04 for a getter)
  - [9] = domain: **0x80** on the wireless dongle 0565 (relay to headset), **0x00** on the USB cable 056E
  - [10] = command: **0x21** battery, **0x2A** charging (getters; setters are cmd | 0x80 — never send those)
  - [12] = payload_count (0)
  - [62] = XOR of [0]..[61]
- Reply validation: [0]=0x02, [8]=0x80, [12] ≤ 48, [6] = 4 + [12], [62] == XOR([1]..[61]) or that value ^ 0x02; [2]&0x1F == seq; [9] == domain (on cable fw v1.7 replies with 0x80 even for domain 0 — accept both); [10] == command.
- Reply status: [1] = 02 OK, 01 busy, 04 timeout (headset off / not linked), 05 unsupported. [11] must be 1, value length at [12], value at **[13]**.
- Battery: [13] = 0..100 percent (reject > 100). Charging: [13] != 0.
- Timeout used by driver: 800 ms per exchange.
- Read-only: yes (only 0x21 / 0x2A getters; no mode switch). Vendor app: unknown if Synapse must be closed; all open handles receive the reply, so match seq/command.

---

## 4. Razer BlackShark V2 Pro family (Airoha / "PA" framing) — NOT read-only as published

### 4a. BlackShark V2 Pro 2.4 (2023), dongle 1532:0555

Sources: openrazer PR #2862 (`razerblackshark_driver.{c,h}`), Ashesh3/razer-device-control `protocol.rs` (Windows hidapi, usage page 0xFF00), tcr27 `Battery.py`. Byte layouts agree.

- Collection: usage page 0xFF00, interface 3, report ID 0x02, 64-byte output/input (interrupt).
- Battery query frame: `02 80 08 00 00 50 41 08 00 03 21 00 00 …(zeros to 64)` → [1]=0x80 dir, [2]=total len 8, [5..6]='P''A', [7]=inner len 8, [9]=cmd type 0x03 (query), [10]=cmd id 0x21 battery (0x2A charging, 0x20 wireless link status, 0x03 headset model id).
- Reply (input report 0x02): cmd id echoed at [12], ACK flag [13]=0x01, length [14], **value at [15]**: battery 0..100; charging 0 = on battery, nonzero (observed 2) = on cable.
- **Problem:** PR #2862 and Ashesh3 both send `set_remote_mode(on)` (`02 80 07 00 00 50 41 0E 00 02 E1 01 …`) before the query and (PR only) `set_remote_mode(off)` after. Without it the headset ignores queries; tcr27's script without it reports "first output is 0" and also changes the USB alternate setting (not possible/desired on Windows). Ashesh3 never switches back to local mode. This is a mode change → **excluded by our rule** ("mod değiştiren komut yok").
- Link dozes after ~0.3 s idle; first frame is dropped (PR #2862 sends a sacrificial wake frame).

### 4b. BlackShark V2 Pro for PlayStation, dongle 1532:1014 (HeadsetControl)

- Collection: usage page 0xFF00 usage 0x0001, interface 3, report ID 0x02, 64 bytes. Active frames carry a CRC16-CCITT and also require remote mode for the headset battery → excluded.
- **Passive path (read-only, no command sent):** the headset pushes "customer" notifications in either mode, on link-up, on every percent change and when the charger is plugged/unplugged. Input report 0x02 frames, offsets incl. report ID:
  - [0]=02, [1]=0x0E (length), [2..3]=0x50 0x49 ('P''I'), [4]=0x08 (customer frame), [10]=0x04, [11]=0x00, [12]=id, [13]=dir (0x02 = notification, 0x01 = reply), [14]=0x01, [15]=value.
  - id 0x21 → battery percent (filtered; only rises on charger, only falls off it), id 0x2A → 0 no charger / 1 charging (notifications only carry 0/1).
  - Usable with PilMonitor's `HidListeners`: keep the handle open, cache last value; nothing appears until the first change or link-up. Whether 0555 emits the same notifications is **unverified**.
- Confidence medium (HeadsetControl, test file present).

---

## 5. ASUS ROG / TUF protocol (G-Helper)

All ASUS traffic is **64-byte output report → 64-byte input report** on a vendor collection (WriteFile/ReadFile, HidSharp `HidStream.Write/Read`). No feature reports, no CRC. Error reply `xx FF AA` = command not supported. An all-zero reply ([1..3] = 0) = device behind dongle asleep/off. Command classes: **0x12 = get** (read), 0x51 = set, 0x50 = action (0x50 0x03 = save to flash). We only ever send 0x12 xx.

Buffer length: use the collection's OutputReportByteLength (G-Helper uses 65 = ID 0x00 + 64 for classic devices, 64 for Omni / newer devices whose report ID is part of the 64). Drain pending input reports before writing; then read until [1..2] echo the command (G-Helper loops on mismatches; events like `12 01` button bitmaps arrive on the same pipe).

### 5a. Mice — battery `ID 12 07`

Request: [0]=report ID, [1]=0x12, [2]=0x07, rest 0. Response: [1]=0x12, [2]=0x07, **[5] = battery**, [6] = auto power-off setting, [7] = low-battery warning, **[10] > 0 = charging**. Default scale: [5] is percent. Battery ≤ 0 and not charging → mouse asleep/off (G-Helper's rule).

Per-model differences: **scale ×25** ([5] is 0..4 level) on older models; Strix Carry reads level at **[7]** ×25.

Collection selection: G-Helper picks the first HID path containing the given `mi_xx` (and `colyy` where given). OpenRGB registers the same mice on usage page **0xFF01** (Gladius II Wireless dongle 189E: interface 1, usage page 0xFF13). Recommended for PilMonitor: VID 0B05 + PID + MI + vendor usage page (0xFF01/0xFF00) + OutputReportByteLength ≥ 64.

| Model | Wired PID | Dongle PID | Path | Report ID | Battery | Conf |
|---|---|---|---|---|---|---|
| Gladius II Wireless | — | 18A0 (also 189E per OpenRGB, conflicts with Strix Impact II Gundam) | mi_02 | 00 | [5]×25 | high (G-Helper) |
| Strix Carry | — | 18B4 | mi_01 | 00 | **[7]×25** | high |
| Chakram | 18E3 | 18E5 | mi_00 | 00 | [5]×25 | high |
| Pugio II | 1906 | 1908 | mi_00 | 00 | [5]×25 | high |
| Strix Impact II Wireless | 1947 | 1949 | mi_00 | 00 | [5]×25 | high |
| Keris Wireless | 195E | 1960 (BT 1962) | mi_00 | 00 | [5]×25 | high |
| Keris Wireless EVA Edition | 1A57 | 1A59 | mi_00 | 00 | [5]×25 | high |
| Spatha X | 1977 | 1979 | mi_00 | 00 | [5] % | high |
| Gladius III Wireless | 197D | 197F (BT 1981) | mi_00 | 00 | [5] % | high |
| Chakram X | 1A18 | 1A1A | mi_00 | 00 | [5] % | high |
| Keris Wireless Aimpoint | 1A66 | 1A68 (BT 1A6A) | mi_00 | 00 | [5] % | high |
| Gladius III Aimpoint | 1A70 | 1A72 (BT 1A74) | mi_00 | 00 | [5] % | high |
| Gladius III Aimpoint EVA-02 | 1B0A | 1B0C | mi_00 | 00 | [5] % | high |
| Harpe Ace Aim Lab Edition | 1A92 | 1A94 | mi_00 | 00 | [5] % | high |
| Harpe Ace Extreme | 1B67 | via Omni | mi_00 | 00 | [5] % | high |
| Harpe Ace Mini | 1B63 | via Omni | mi_00 | 00 (64-byte buffer) | [5] % | high |
| Keris II Ace | 1B16 | via Omni | mi_00 | 00 | [5] % | high |
| Keris II Origin / KJP | 1C0C / 1D4C | via Omni | mi_00 | 00 | [5] % | high |
| Harpe II Ace / Harpe II Extreme Edition 20 | 1C69 | **1AD0** (own dongle; product string contains "EXTREME" for the Extreme) | wired mi_00; dongle **mi_02&col03** | wired 00; dongle **03**; 64-byte buffer | [5] % | high |
| TUF Gaming M4 Wireless | — | 19F4 | mi_00 | 00 | [5] % | high |
| TX Gaming Mouse (CN) | — | 1A8D | mi_00 | 00 | [5] % | high |
| TX Gaming Mouse Mini | 1AF3 | 1AF5 | mi_00 | 00 | [5] % | high |
| TUF Gaming Mini Miku Edition | 1C56 | 1C57 | mi_00 | 00 | [5] % | high |
| ASUS Mouse MD200 | — | 1A24 | mi_02 | 00 | [5] % | high |
| ProArt Mouse MD301 | 1CD5 | 1CD3 | mi_03 | 00 | [5] % | high |
| Strix Impact III Wireless | — | via Omni (pair id 1AD7) | — | — | [5] % | high |

No battery (wired-only, skip): Gladius II/Origin/Core, Gladius III (197B), Chakram Core, Pugio, Strix Impact/II/III (wired), Strix Evolve, TUF M3/M3 Gen II/M4 Air/M5, Harpe Mini Core, Balteus, Bulwark Dock.

Bluetooth PIDs (1962, 1981, 1A6A, 1A74): G-Helper does not read them; rely on the generic Windows BT battery path.

### 5b. ROG Omni receiver (VID 0B05 PID **1ACE**) — one dongle, mouse + keyboard

- Mouse channel: path contains **`mi_02&col03`** (usage page 0xFF01), report ID **0x03**, 64-byte buffer. Battery: `03 12 07` → [5] %, [10] charging. Same parsing as 5a.
- Keyboard channel: **`mi_02&col02`** (usage page 0xFF00), report ID **0x02**, 64-byte buffer. Battery: `02 12 01` → see 5c.
- Paired-device list (optional, for the model name): on **`mi_02&col01`** write `01 A0 00 00`, read 64 bytes; little-endian 16-bit product IDs at offsets 5, 9, 13, … (step 4) until 0. Mouse IDs: 1B65 Harpe Ace Mini, 1C0E Keris II Origin, 1D4E Keris II Origin KJP, 1A94 Harpe Ace Aim Lab, 1AD7 Strix Impact III Wireless, 1A72 Gladius III Aimpoint, 1A68/1A6A Keris Wireless Aimpoint, 1B1A/1B18 Keris II Ace, 1B68/1B69 Harpe Ace Extreme. Keyboard IDs: 1A85 Azoth, 1B42 Azoth Extreme, 1CF1 Azoth Extreme SE, 1AB0 Strix Scope II 96 Wireless, 1B7A Strix Scope II 96 RX Wireless, 1B06 Falchion RX Low Profile. `A0` looks like a read (G-Helper sends it on every detection) but is not documented as such → **medium**; reading battery does not need it (fallback name "ASUS ROG Omni").
- G-Helper also sends `03 7D 20 02` (reads a "Booster" flag) — not needed, do not send.

### 5c. Keyboards — battery `ID 12 01`

Request [0]=report ID (0x00 on own dongle/cable, 0x02 on Omni col02), [1]=0x12, [2]=0x01. Response must echo [1]=0x12 [2]=0x01: **[6] = battery %** (Falchion family: **[11]**), **[9] == 1 charging**, [7] idle timeout. Collection: G-Helper takes `mi_01` (or the vendor collection with usage page **0xFF00** and output length ≥ 64); if several candidates, it probes with `ID 12 00` (firmware version, read) and accepts the one that replies `12 00` with [5] != 0xFA. Buffer 65 bytes (64 on Omni).

| Model | Wired PID | Wireless/dongle PID | Path | Battery byte | Conf |
|---|---|---|---|---|---|
| Falchion | 193C | 193E | mi_01 | **[11]** | high |
| Falchion RX (Low Profile) | 1B04 | via Omni (1B06) | — | **[11]** | high |
| Azoth | 1A83 | 1A85 (own dongle) / Omni | mi_01 | [6] | high |
| Azoth X | 1C24 | 1C25 | mi_01 | [6] | high |
| Azoth Extreme / Extreme SE | 1B3F / 1CEF | via Omni | mi_01 | [6] | high |
| Strix Scope II 96 Wireless | — | 1AAE (Omni 1AB0) | mi_01 | [6] | high |
| Strix Scope II 96 RX Wireless | — | 1B78 (Omni 1B7A) | mi_01 | [6] | high |
| Strix Scope RX TKL Wireless Deluxe | 1A05 (no battery reported over cable) | 1A07 | vendor 0xFF00 | [6] | high |
| Claymore II | 196B | — | vendor 0xFF00 | [6] | high |

No battery: Falchion Ace / Ace HFX / Ace 75 HE, Strix Scope (II/RX wired), Strix Flare (II), TUF K1/K3, TX 98.

### 5d. Headsets

Default ASUS headset (AsusHeadset.cs): vendor collection usage page **0xFF00**, output length ≥ 64, report ID **0xCC**, 64-byte buffer. Every command is echoed; `FF AA` at [1..2] or [5..6] = NAK.
- Battery: `CC 12 07` → **[6] = battery %** (valid only if ≤ 100), [5] sleep timer, [7] low-battery level.
- Charging: `CC 12 08` → **[5] == 1** charging.

| Model | PID | Notes | Conf |
|---|---|---|---|
| ROG Delta II | 1AFA | default | high |
| ROG Delta II KJP | 1D41 | default | high |
| ROG Pelta | 1B84 | default | high |
| ROG Cetra SpeedNova (earbuds + dongle) | 1AD3 | `CC 12 07` → [6] left %, [7] right %, [8] case %; `CC 12 08` → ([5] & 0x03) != 0 charging | high |
| ROG Strix Go 2.4 | 18D6 | **feature reports**, report ID 0xFF, 64 bytes: SetFeature `FF 08 00 FD 04 12 F1 03 52 01 …`, wait 35 ms, GetFeature → valid if [1]=0x1B; millivolts = [12]<<8 | [11]; charging [9]==0x0A. G-Helper maps mV coarsely: ≥4100→100, ≥3800→75, ≥3700→50, ≥3500→25, else 10. Read-only status **unverified**: the setter variants use `0A 00 FF …` / `08 00 FF …`, the battery read uses `FD` — looks like a get, but undocumented | medium-low |
| ROG Delta S (wired) / Clavis / Cetra RGB | 1943 / 195B / 1965 | no battery | — |

No source: ROG Delta S Wireless, Strix Go (BT, generic path), Strix Go Core (wired), Cetra True Wireless (BT, generic path), Fusion II 300/500 (wired).

---

## 6. MSI

No public protocol found for any MSI wireless peripheral (Clutch GM41 Lightweight Wireless, GM51 Lightweight Wireless, GM31 Lightweight Wireless, Immerse GH50 Wireless, Vigor GK71 Sonic wireless, etc.). OpenRGB only has `MSIClutchGM11Controller` (wired, lighting only) and `MSIVigorController` (lighting). HeadsetControl has no MSI device. MSI exposes battery only via MSI Center / an official Game Bar OSD widget (closed). USB VID for MSI gaming gear is commonly reported as 0DB0 (and 1462 for some MSI products) — **not verified per model**, no PIDs given here on purpose.

---

## 7. Bugs / gaps in our current code

1. **Mamba Wireless (2018) wired/dongle swapped** (`MoreDevices.cs` Razer.Models): code has `0x0072 ... Wired=true` and `0x0073 ... Wired=false`; openrazer: **0072 = RECEIVER, 0073 = WIRED**. Effect: on the receiver a failed 0x84 query is reported as "charging"; on the cable charge state is marked unknown.
2. **Fixed 60 ms wait is too short for some models.** openrazer waits **400 ms** for Orochi V2 (0094/0095/00E0) and Atheris (0062); razer-battery-report uses **99.9 ms** for Naga V3 Pro wireless (00E8). With 60 ms, Orochi V2 (already in our list) most likely answers status 00 ("new", not processed) → `Query` returns -1 → device silently missing. Fix: per-model wait, and on status 00 re-read GetFeature after a further delay instead of giving up.
3. **Busy (01) handling**: we re-send the full request up to 3 times, then return -1. openrazer accepts busy as success; razer-battery-report retries up to 5. Not wrong, but consider 5 tries and re-reading (GetFeature only) before re-sending.
4. **AA-battery mice** (Basilisk X HyperSpeed 0083, Orochi V2 0094, Basilisk V3 X HyperSpeed 00B9, plus new 0062/009C/00B4/00B8/00D3/00D4/00E0): openrazer does not send 0x84 for them (returns 0). We send it anyway; harmless but wastes a round trip and the reply is meaningless. Mark them "no charging" (ChargeKnown=false) without the query.
5. **Rounding**: `bat * 100 / 255` floors (e.g. 254 → 99). razer-battery-report rounds; use `(bat * 100 + 127) / 255`.
6. **Missing Razer PIDs** (all from openrazer master unless noted): keyboards wired 02B9, 02D7, 02D4 (so those keyboards show no battery on cable), Joro 02CD; mice 0024/0025, 001F, 0032, 003E/003F, 0044/0045, 0059/005A, 0062, 006F/0070, 009A, 009C, 009E/009F, 00B4, 00B8, 00BE/00BF, 00C7/00C8, 00CC/00CD, 00D0/00D1, 00D3/00D4, 00D6/00D7, 00DA/00DB, 00DE/00DF, 00E0, 00E5/00E6; medium: 00E2/00E3, 00E7/00E8.
7. **`tools/detect.ps1` line 95 excludes VID 0B05 (ASUS) and 1462 (MSI) from the `-All` "unknown devices" list.** ASUS/MSI wireless mice, keyboards and headsets therefore never appear as "❔ Tanıyamadığım cihazlar". Probably meant to hide motherboard Aura/Mystic Light controllers; better to exclude by PID/class than by whole VID.
8. `docs/PROTOKOLLER.md` "Eklenmeyenler" says Razer headsets have no documented read-only path — now outdated for BlackShark V2 HyperSpeed (section 3).
9. Transaction IDs in our list all **match openrazer** (FF: Viper Ultimate, Basilisk X; 3F: DA V2 Pro, Mamba Wireless, BW V3 Pro wired; 1F: newer mice and wired HyperSpeed keyboards; 9F: wireless keyboards). RazerBatteryTaskbar disagrees (Viper Ultimate 3F, Basilisk X 1F, 0078 = "Viper Ultimate Wireless" although 0078 is the wired Viper, 008F/0090 called "Naga V2 Pro" although they are Naga Pro) — that project is unreliable; keep openrazer values.
10. Request bytes and CRC range in `Razer.Query` are correct (CRC over [3]..[88], value at [10], class/cmd echo check).

---

## 8. Not possible / no source

- Razer headsets other than BlackShark V2 HyperSpeed: BlackShark V3/V3 Pro, Barracuda X (0552) / Barracuda / Barracuda Pro, Kraken V3 Pro / V3 HyperSpeed / V4 Pro, Kaira Pro / Kaira X / Kaira HyperSpeed, Nari family — no public protocol. BlackShark V2 Pro 2.4 (0555) and PS (1014): protocol known but active reads need a remote-mode switch (excluded); PS version has a passive notification path.
- BlackShark V2 Pro 2020 (0528): only an unreliable source; untested.
- Razer controllers (Wolverine V2 Pro, Wolverine V3 Pro/Tournament, Kishi): no battery protocol found; Kishi has no battery.
- Razer docks (Mouse Dock Pro 00A4, V2 Pro 00F1): no openrazer battery support; RazerBatteryTaskbar claim only.
- ASUS: ROG Delta S Wireless, Strix Go (BT)/Go Core, Cetra True Wireless, Fusion series, Bluetooth-mode PIDs of ROG mice — not in G-Helper; BT ones may show via the generic Windows path.
- MSI: everything (no public protocol, closed MSI Center).
