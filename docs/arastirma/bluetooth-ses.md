# Bluetooth audio battery research (earbuds, headphones, speakers)

Date: 2026-12-12. Scope: what Windows 10/11 can give PilMonitor (C# 5, .NET Framework 4, WinRT via Windows.winmd, no NuGet) without the vendor app.
Confidence: **H** = official spec or several independent sources and/or a hardware check reported by a source; **M** = one good source or strong inference; **L** = one weak source or inference only; **?** = unverified, do not build on it without a hardware check.

> Licence note: most reference implementations are GPL/AGPL (Gadgetbridge AGPL-3, GalaxyBudsClient GPL-3, OpenSCQ30 GPL-3, OpenFreebuds GPL-3, Wireless-Device-Battery-Monitor "BatteryHub" GPL-3, sound-output-tiles GPL-2). PilMonitor is MIT: take the **protocol facts** (bytes, UUIDs) only, write the code fresh.

---

## 0. What PilMonitor does today (read from the repo)

- `WinBattery` (PilMonitor.cs ~L704): WMI `Win32_PnPEntity.GetDeviceProperties` for `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2` on `BTHENUM\DEV_*` / `BTHLE\DEV_*`, falls back to the same key on the Hands-Free AG node `BTHENUM\{0000111E-…}…&<addr>_C…`, requires `{83DA6326-97A6-4088-9453-A1923F573B29} 15` (connected) = true. **Apple VID nodes (`VID&0001004C`) are skipped** on the HF path because AirPods come from BLE.
- `AirPodsWatcher`: Apple manufacturer data 0x004C, type 0x07, prefix 0x01, model table holds **AirPods only** (no Beats). Model key is stored byte-swapped (`(b[3]<<8)|b[4]`, e.g. `0x1420` = product id 0x2014).
- Consequence: **paired Beats are invisible today** – their BLE adverts are filtered out by the model table, and their HFP node is skipped by the Apple VID rule.

---

## 1. Windows' own battery for Classic Bluetooth audio (HFP)

| Item | Finding | Conf. |
|---|---|---|
| Transport | Hands-Free Profile. Microsoft's accessory guideline: accessories "shall use the HF Indicators" (HFP 1.8 §4.35, assigned number "Battery Level", i.e. `AT+BIEV=2,<0-100>`) with at least 11 steps. | H (MS Learn) |
| Apple extension | `AT+XAPL` → `+XAPL=iPhone,2`, then `AT+IPHONEACCEV=n,1,<0-9>` (key 1 = battery, 0–9 → 10 % steps). Many non-Apple headsets use it. Windows evidently accepts it (headsets that only show on the iPhone widget also show in Windows, e.g. Sony WH-CH510 tested by `SpartanX1/bluetooth_classic_battery_windows`), but **no Microsoft document says Windows parses IPHONEACCEV**. | M |
| Property | `{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2`, DEVPROP_TYPE_BYTE, 0–100. Undocumented (no DEVPKEY_ name in the SDK). | H (PilMonitor + dkamioka/bluetooth-battery-tray + nikvoronin/xm4battery) |
| Node | The **"<name> Hands-Free AG"** node (`BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_VID&…_PID&…\…&<addr12>_C00000000`), class System. The `BTHENUM\DEV_<addr>` node is usually empty for Classic devices. AVRCP / A2DP nodes do not carry it. | H |
| Only while connected? | Value is written while the HFP SLC is up. It **stays on the node after disconnect** (PilMonitor's `detect.ps1` prints "(şu an bağlı değil)" for such stale values), so the connected flag must be checked – PilMonitor already does. | M |
| Hands-Free disabled | If the user disables the "Headset / Hands-Free" endpoint (common for audio quality), the HFP link is not set up and the value disappears. | M (dkamioka, MS Q&A) |
| Charging flag | Not given (HF indicator has no charging bit). | H |
| L/R/case | No: one value per device (earbuds usually report the lower bud or the primary bud). | H |
| Devices without a microphone | No HFP → no Windows battery. Typical: Marshall Emberton II (verified by BatteryHub `docs/marshall.md`), JBL Flip 5/6/7 and Charge 5/6 (no mic, ?), UE Boom 3 / Wonderboom (no mic, ?). | H for Emberton II, ? for others |

**Rule of thumb for users (M):** if the device shows a battery icon on an iPhone's Batteries widget or in Windows Settings → Bluetooth & devices, PilMonitor's existing generic path already covers it.

### Windows and LE (BLE / LE Audio) devices
- Paired LE devices: Windows itself reads BAS (0x180F/0x2A19) and fills the same `{104EA319…} 2` key on the `BTHLE\DEV_<addr>` node – already read by `WinBattery`. (H, MS Learn + PilMonitor)
- Windows 11 24H2 + BAS 1.1: Windows shows low/critical alerts; "For coordinated sets, Windows will display the battery level of each set member" → LE Audio earbuds (CSIP set) have one battery per bud. Whether each bud is a separate `BTHLE\DEV_` node with its own key: **?** (likely, not verified). Today PilMonitor would list them as two devices with the same name.
- "Shall keep HFP and BAS values synchronized" for dual-mode devices → no extra information from reading both. (H)

---

## 2. BLE Battery Service (GATT 0x180F / 0x2A19) read by us via WinRT

| Question | Answer | Conf. |
|---|---|---|
| API | `BluetoothLEDevice.FromBluetoothAddressAsync(addr[, BluetoothAddressType.Random])` → `GetGattServicesForUuidAsync(GattServiceUuids.Battery, BluetoothCacheMode.Uncached)` → characteristic `0x2A19` → `ReadValueAsync(Uncached)`; 1 byte 0–100. Read only; no CCCD write needed. | H |
| Needs pairing? | **No** for devices that do not mark BAS as encrypted. BatteryHub reads Marshall Emberton II this way: "An unpaired read works" (Windows pairing of the LE side even fails). Devices whose BAS requires encryption need bonding → not possible without pairing. | H for Emberton II, otherwise M |
| Needs connection? | Yes, a GATT connection (Windows opens it on demand). Windows only opens a **random** address it has recently heard advertising → run the advertisement watcher first. | H (BatteryHub doc) |
| Rotating LE address | Speakers like Emberton II use a resolvable private address that changes; nearby identical speakers are indistinguishable from adverts alone. Fix: Fast Pair Message Stream (§4.1) reports the current LE address (`03 02 00 06 <6 bytes>`). | H (BatteryHub doc, Fast Pair spec) |
| Already paired LE device | Windows already exposes the value (property above) – no need to read GATT ourselves. | H |
| Audio disturbance | A short LE connection on the same radio while A2DP streams on BR/EDR: no report of drop-outs for the BAS read itself; BatteryHub limits it to once per ~2 min, reads twice 2.5 s apart (Emberton reports 100 % for ~2 s after connect). If the phone app holds the only LE connection the speaker stops advertising → our connect just fails. | M |
| Quirk | Emberton II: 10 % steps, no charging flag. | H |

---

## 3. BLE advertisements (passive, no pairing, nothing sent)

PilMonitor already runs `BluetoothLEAdvertisementWatcher` (Active, bursts of 30 s every 3 min). Every parser below can hang off the same `Received` handler.

### 3.1 Apple Proximity Pairing (AirPods + Beats) — company 0x004C

Layout of the manufacturer data **after** the company id (matches PilMonitor's indices):

| Idx | Meaning |
|---|---|
| 0 | type `0x07` (Proximity Pairing) |
| 1 | length |
| 2 | prefix `0x01` (paired-device form) |
| 3–4 | model / product id, **little-endian** (`14 20` = 0x2014) |
| 5 | status (bit 0x20 decides which bud is "current" → L/R flip; in-ear / in-case bits) |
| 6 | battery: two nibbles (current bud / other bud), 0–10 ×10 %, 0xF = unknown |
| 7 | low nibble case battery 0–10, high nibble charging bits (current / other / case) |
| 8 | lid open counter |
| 9 | colour (differs on Beats) |
| 10 | suffix `0x00` |
| 11–26 | encrypted payload |

Sources: furiousMAC/continuity `proximity_pairing.md`; SpriteOvO/AirPodsDesktop `AppleCP.h`. Conf. H (already working in PilMonitor).

**Product ids** (H unless noted). Source: ocopus-labs/ReUI `catalog/apple.rs`, which takes them from AppleDB (`Device1,<decimal pid>`) cross-checked with The Apple Wiki "Bluetooth PIDs"; same values in netspooky/dissectors `acble.lua`, annoyedmilk/airpods-tui, raulgg/pods-control (MagicPodsCore-derived).
PilMonitor key = byte-swapped (`0x2012` → `0x1220`).

| PID | PilMonitor key | Model | Note |
|---|---|---|---|
| 0x2002 | 0x0220 | AirPods 1 | in code |
| 0x200F | 0x0F20 | AirPods 2 | in code |
| 0x2013 | 0x1320 | AirPods 3 | in code |
| 0x2019 | 0x1920 | AirPods 4 | in code (AppleDB only) |
| 0x201B | 0x1B20 | AirPods 4 ANC | in code |
| 0x2030, 0x2036 | 0x3020, 0x3620 | "AirPods 5" | **M** – AppleDB only, not in The Apple Wiki list; not in code |
| 0x200E | 0x0E20 | AirPods Pro 1 | in code |
| 0x2014 / 0x2024 | 0x1420 / 0x2420 | AirPods Pro 2 (Lightning / USB-C) | in code |
| 0x2027 | 0x2720 | AirPods Pro 3 | in code (AppleDB) |
| 0x2028 | 0x2820 | AirPods Pro 3 (second id) | **M** AppleDB only; **missing in code** |
| 0x200A / 0x201F | 0x0A20 / 0x1F20 | AirPods Max (Lightning / USB-C) | in code |
| 0x202D | 0x2D20 | AirPods Max 2 | **missing in code** |
| 0x2003 | 0x0320 | Powerbeats3 | |
| 0x2005 | 0x0520 | BeatsX | |
| 0x2006 | 0x0620 | Beats Solo3 | headphones (one battery) |
| 0x2007 / 0x2009 | 0x0720 / 0x0920 | Beats Studio3 | 0x2007 AppleDB only |
| 0x200B | 0x0B20 | Powerbeats Pro | |
| 0x200C | 0x0C20 | Beats Solo Pro | headphones |
| 0x200D | 0x0D20 | Powerbeats 4 | |
| 0x2010 | 0x1020 | Beats Flex | |
| 0x2011 | 0x1120 | Beats Studio Buds | |
| 0x2012 | 0x1220 | Beats Fit Pro | |
| 0x2016 | 0x1620 | Beats Studio Buds + | |
| 0x2017 | 0x1720 | Beats Studio Pro | headphones |
| 0x201D | 0x1D20 | Powerbeats Pro 2 | AppleDB only (also in several parsers) |
| 0x2025 | 0x2520 | Beats Solo 4 | headphones |
| 0x2026 | 0x2620 | Beats Solo Buds | (no case battery: case has no battery – M) |
| 0x202F | 0x2F20 | Powerbeats Fit | AppleDB only |
| 0x2038 | 0x3820 | Beats 360 (?) | AppleDB only, unknown product |
| 0x201A | 0x1A20 | Beats Pill (2024) | speaker; **whether it sends the battery in this advert is ?** |
| 0x2600 | 0x0026 | Beats Pill+ | speaker, ? |

Caveats:
- Headphones (Solo/Studio/Max) put the single battery into one nibble; the other is 0xF (M – observed for AirPods Max in the projects above; for Beats ?). Show one value, no L/R/case.
- MagicPods-Windows lists Beats Flex / Powerbeats3 as "only battery" and asks Powerbeats3/BeatsX/Solo3 owners for captures → older W1-chip Beats may not send all fields (L).
- The same PIDs appear in the paired device's instance id: `BTHENUM\…_VID&0001004C_PID&2012…` → exact model of a paired Apple/Beats device without any radio traffic (H, ReUI comment + PilMonitor's detect.ps1 already uses it).
- Beats with Android-style dual identity (Studio Buds/Buds+, Solo Buds, Fit Pro) also support **Google Fast Pair** (Apple Beats docs) → §3.2 may apply too (?).

### 3.2 Google Fast Pair battery notification — service data UUID 0xFE2C

Spec: developers.google.com/nearby/fast-pair (Provider spec, Battery Notification extension, Device Information extension). Conf. H for layout.

- AD type 0x16 (Service Data 16-bit UUID); on air the data starts `2C FE`.
- **Discoverable (pairing mode):** 3 bytes = 24-bit model id. No battery.
- **Not discoverable (normal use, account key list non-empty):**

| Octet | Content |
|---|---|
| 0 | version/flags `0x00` |
| 1 | `0bLLLLTTTT` account key filter header, T = 0 (show UI) or 2 (hide UI), L = filter length s = 1.2·n+3 |
| … | s bytes Bloom filter |
| next | `0x21` salt header (L=2, T=1) — older devices: `0x11` + 1 byte (generic LT parsing handles both) |
| next | 2 bytes salt |
| next (optional) | `0x33` (L=3, T=3 show) or `0x34` (L=3, T=4 hide) battery header |
| +1, +2, +3 | left, right, case: `0bSVVVVVVV`, S = 1 charging, V = 0–100, `0x7F`/`0xFF` = unknown |
| optional | type 5 = remaining battery time |

- Parsing: walk the `LLLLTTTT` fields from octet 1; battery is **in clear** (it is only also mixed into the Bloom filter), so no key is needed. (H; BatteryHub parses it this way and reports a check on a Jabra Elite 8 Active against the Sound+ app.)
- Spec says Providers **should not** put raw battery in every advert (tracking) → many devices may omit it or send it only briefly (e.g. case open). Which brands include it: **only Jabra Elite 8 Active is confirmed** by a source; Pixel Buds very likely (Google's own Android battery popup, ?); Sony / JBL / Bose / Nothing / OnePlus / Xiaomi / Soundcore Fast Pair models: **?**.
- Matching problem: the advert comes from a **rotating random address** and carries no model id and no name → it cannot be tied to "the connected headset" by address. Options: (a) like AirPods, take the strongest RSSI and label it with the name of the connected Classic audio device that has no other battery source (heuristic, L-M); (b) read the current LE address from the Message Stream (§4.1) and match exactly (H, BatteryHub method for Marshall).
- The account key filter would let us verify ownership only with the account key, which lives in the phone's Google account → not available.

### 3.3 Microsoft Swift Pair — company 0x0006
Beacon id `0x03`, sub-scenario 0x00/0x01/0x02, reserved RSSI byte `0x80`, optional CoD / BR/EDR address / display name. **No battery field**, only sent in pairing mode. → not useful. (H, MS Learn "Swift Pair")

### 3.4 Samsung Galaxy Buds — company 0x0075
Payload is Samsung's proprietary "Continuity/Easy setup" format, with rotating checksum, XOR seed and obfuscated LTV block (Eddie02345/seuil). **No public battery layout found.** → not possible today (?). Use RFCOMM (§4.2).

### 3.5 Xiaomi popup — company 0x038F
- erfanium/sound-output-tiles: manufacturer data (after company id) byte `[5]` = left, `[6]` = right, `0bSVVVVVVV` (S charging, V 1–100; 0 or >100 = absent). No case byte. **Tested on Haylou W1 only.** Conf. **L**. Which Xiaomi/Redmi buds use it: ?.

### 3.6 Huawei, Honor, OPPO/OnePlus (HeyTap), Nothing, Sony LE, Bose LE adverts
No public byte layout with battery found. → **not possible / ?**. (Nothing, OnePlus, newer Redmi and Sony models also do Fast Pair → §3.2 may work, ?.)

### 3.7 JBL / Harman adverts — company 0x0057 (Harman International)
- JBL Flip 7: manufacturer data `57 00 <PID LE> …` (e.g. `57 00 07 21` = PID 0x2107), service data UUID `FDDF`, plus Fast Pair `FE2C`. **No battery in the advert documented** (ffrafat/JBLControl PROTOCOL-FLIP7.md). → battery needs GATT (§4.6).
- 0x0ECB is Harman's **USB** vendor id (JBL Quantum dongles), not a BLE company id.

### 3.8 Generic notes for the watcher
- Passive scan is enough for Apple/Fast Pair/Xiaomi (data is in the ADV_IND); active scan is only needed for names in scan responses.
- Interval scanning (PilMonitor: 30 s / 3 min) is fine; Fast Pair adverts come every ≤250 ms.

---

## 4. Proprietary RFCOMM / GATT protocols (vendor app channels)

### General safety / feasibility (applies to all of 4.x)

| Question | Answer | Conf. |
|---|---|---|
| .NET 4 feasibility | Yes. (a) Winsock: `new Socket((AddressFamily)32, SocketType.Stream, (ProtocolType)3)` with a custom `EndPoint` whose `SocketAddress` is a 30-byte `SOCKADDR_BTH` {ushort family=32, ulong btAddr, Guid serviceClassId, uint port}; port 0 + service GUID → Windows does the SDP lookup (this is how 32feet.NET works on .NET Framework). Or P/Invoke `ws2_32` directly. (b) WinRT: `BluetoothDevice.FromBluetoothAddressAsync` → `GetRfcommServicesForIdAsync(RfcommServiceId.FromUuid(guid), Uncached)` → `StreamSocket.ConnectAsync(svc.ConnectionHostName, svc.ConnectionServiceName)`. | H |
| Must the device be connected? | **Only try when the Classic device is connected** (`{83DA6326…} 15` = true). Otherwise `connect()` pages the device: it times out, or worse, **wakes/connects the headset to this PC** and steals it from the phone. | H |
| Does it disturb audio? | An RFCOMM DLC is a separate L2CAP channel on the existing ACL; A2DP (AVDTP) is not touched. But BatteryHub saw a user report "Chrome videos pausing every few seconds" after adding these drivers (cause not confirmed) and now limits to **one session per device per 5 min**, with 5→30 min back-off on failures, and a 3 min grace for stale values. Follow the same rule. | M |
| Conflict with the vendor app | Most buds allow one client per vendor SPP service. On the **same PC** an open GalaxyBudsClient / OpenSCQ30 / Sony app → our connect fails (harmless, skip). The **phone's** app uses its own ACL link; with multipoint, some firmwares may serve only one SPP session – risk of the phone app losing its session: **?**. Keep sessions short (open, read ≤3 s, close). | M |
| Read-only? | Samsung, Fast Pair stream, Marshall: we send **nothing**, the device pushes the status on connect. Sony, Soundcore, Huawei, Nothing, Bose, JBL: a **query** must be sent; the queries below are documented read/GET commands only. Never send anything else (EQ/ANC/"save"). | H for the listed commands |

### 4.1 Google Fast Pair Message Stream (generic, many brands) — RFCOMM `df21fe2c-2515-4fdb-8886-f12c4d67927c`
- Message: `[group][code][len BE16][data]`.
- Group `0x03` device information: `03 01 00 03 <model id 3B>`, `03 02 00 06 <current LE address 6B, MSB first>`, **`03 03 00 03 <L><R><Case>` battery (same `0bSVVVVVVV` bytes as the advert)**, `03 04 00 01|02 <minutes>` remaining time.
- Spec: battery update is sent **when RFCOMM connects** and on change → nothing has to be sent (H for spec; Google Device Information page).
- Real devices: Marshall Emberton II sends model id + LE address unprompted but **no battery** (BatteryHub hardware check). Which earbuds send `03 03`: **?** (spec says Providers "that support battery notifications" send it).
- Value: this single read-only reader could cover every Fast Pair device that implements battery notification (Pixel Buds, Sony, JBL, Jabra, Nothing, OnePlus, Soundcore, Marshall, Bose …) with L/R/case and charging – **highest potential, unverified per brand**.

### 4.2 Samsung Galaxy Buds — nothing sent (H)
Source: GalaxyBudsClient (Model/Constants.cs, SppMessage.cs, StatusUpdateDecoder, ExtendedStatusUpdateDecoder); re-implemented in BatteryHub.
- Services: Buds2 and later `2e73a4ad-332d-41fc-90e2-16bef06523f2`; Buds+, Live, Pro: SPP `00001101-0000-1000-8000-00805f9b34fb`; original Buds: `00001102-0000-1000-8000-00805f9b34fd` (sic, legacy).
- Frame (Buds+ and later): `FD [size lo][size hi|flags] [id] [payload] [crc lo][crc hi] DD`; size = id+payload+crc (low 10 bits), bit 0x2000 = fragment; CRC-16/XMODEM (poly 0x1021, init 0) over id+payload, little-endian. Original Buds: `FE [type][size] … EE`.
- Pushed on connect: `0x61 EXTENDED_STATUS_UPDATED` payload[2]=L, [3]=R, [7]=case; `0x60 STATUS_UPDATED` payload[1]=L, [2]=R, [6]=case. 0 = bud not connected; 101 = unknown case (Buds+).
- Whether Windows' HFP path shows Galaxy Buds: BatteryHub says "Windows does not show a battery level for them" (M); may vary by model/firmware (?).

### 4.3 Sony (WH-1000XM3/4/5/6, WF-1000XM3/4/5, LinkBuds, ULT, WF-C/CH) — "MDR" protocol (M-H)
Source: Gadgetbridge `devices/sony/headphones` (AGPL); re-implemented in BatteryHub.
- Services: `96cc203e-5068-46ad-b32d-e316f5e069ba` (most), `956c7b26-d49a-4ba8-b03f-b17d393cb6e2` (newer). Sony nodes carry `_VID&0002054C_` (or `_VID&0001054C_`) in the BTHENUM id → reliable brand detection.
- Frame: `3E [type][seq][len BE32][payload][checksum] 3C`; checksum = low byte of sum(type..payload); escape 3C/3D/3E as `3D, b&0xEF`. Type 0x0C command, 0x01 ACK (must ACK replies: seq = 1-seq).
- Read-only queries: `00 00` protocol info (v2 if the reply payload is 8 bytes); battery v1 `10 <t>` → `11 <t> …`; v2 `22 <t>` → `23 <t> …`; t = 00 headphones (`level, charging`), 01 (v2 also 09) earbuds (`L, Lchg, R, Rchg`, 0 = absent), 0A case.
- Windows HFP: WH-1000XM4 battery is on its "Hands-Free AG" node (nikvoronin/xm4battery) → over-ear Sony already work in PilMonitor (H). RFCOMM adds L/R/case + charging for WF models.

### 4.4 Anker Soundcore headphones/earbuds (Life Q, Space, Liberty, Life P, AeroFit…) (M)
Source: OpenSCQ30 (GPL-3) + BatteryHub captures on Life Q30.
- Service: vendor `0cf12d31-fac3-4553-bd80-d6832e7XXXXX` (last digits vary per model), fallback SPP `00001101-…`.
- Out: `08 EE 00 00 00 [g][c] [lenLo][lenHi] [body] [sum]`; In: `09 FF 00 00 01 [g][c] [lenLo][lenHi] [body] [sum]`; len = 10 + body; sum = low byte of all previous bytes. Empty request e.g. `08 EE 00 00 00 01 03 0A 00 <sum>`.
- Read-only commands: `01 03` battery level (raw 0–5 or 0–9 per model, needs a per-model scale → **pitfall**), `01 04` charging, `01 05` serial+fw (model code), `01 01` full state.
- Soundcore **speakers** (Motion, Boom): not covered by this protocol (?) → HFP if they have a mic.

### 4.5 Huawei / Honor FreeBuds, FreeClip, FreeLace (M)
Source: melianmiko/OpenFreebuds (GPL-3).
- RFCOMM channel **16** by default (SPP UUID commented out in the code; per-model overrides may exist).
- Packet: `5A [len BE16 = body+1] 00 [cmd 2B] {[type][len][value]}… [CRC16-XMODEM BE? 2B]` – CRC over everything before it.
- Battery read: cmd `01 08`, params 1,2,3 with empty values. Reply: param 1 = global %, param 2 = 3 bytes L/R/case, param 3 contains `01` when charging. Push: cmd `01 27` same layout.
- CRC byte order: check `openfreebuds/driver/huawei/utils.py` before implementing (?).

### 4.6 JBL Flip 7 / Charge 5 (and likely Charge 6, Go 4, Clip 5) — BLE GATT, not RFCOMM (M)
Source: ffrafat/JBLControl PROTOCOL-FLIP7.md; BatteryHub `jbl_speaker.cpp` (local, "no upstream PR until hardware validation").
- Control service `65786365-6C70-6F69-6E74-2E636F6D0000`; char `…0001` notify/read (speaker→app), `…0002` write (app→speaker) (full 128-bit char UUIDs are abbreviated in the doc → **check**).
- Read-only request: write `AA 11 00`. Reply burst `AA 12 <len> 00 <token> <value…>`; token `44` = battery, low 7 bits %, bit 7 charging (e.g. `94` = charging 20 %). Token `42` = PID (2 B), `48` = address (6 B).
- "No pairing or app-level handshake needed" (Flip 7). Requires subscribing to notifications (CCCD write) – this is a GATT descriptor write, not a device setting.
- Needs the LE address: JBL speakers advertise `57 00 <PID LE>` → match by PID + strongest RSSI.

### 4.7 Marshall Emberton II (and probably other Fast Pair Marshall speakers) — LE BAS (H)
BatteryHub `docs/marshall.md`: no HFP; LE side `EMBERTON II [LE]` has standard BAS; unpaired read works; LE address from the Fast Pair Message Stream (`03 02 …`), model id `15AE46`. Other Marshall (Emberton III, Middleton, Willen, Motif, Major/Monitor headphones): **?** (headphones with mic → HFP likely).

### 4.8 Bose (QC35/QC35 II, 700, QC Earbuds, QC Ultra) — BMAP (M)
Sources: Denton-L/based-connect `based.c`; aaronsb/bosectl (pybmap, conformance case "GET [2.2] battery").
- RFCOMM (QC35 found on channel 8; QC Ultra 2 on channel 2 – probe via SDP, do not hard-code).
- Battery GET: send `02 02 01 00` (function block 2, function 2, operator GET, len 0); reply `02 02 03 01 <level>` (operator STATUS). Read-only.
- Bose over-ear also do HFP → Windows path likely already works (?).

### 4.9 Nothing / CMF (Ear, Ear (2/3/a), CMF Buds) — "NT Link" (M)
Source: radiance-project/ear-web, Vadim-Karpenko/ear-tray (via BatteryHub).
- Service `aeac4a03-dff5-498f-843a-34487cf133eb`.
- Frame `55 60 01 [cmd lo][cmd hi] [len] 00 [seq] [payload] [crc lo][crc hi]`, CRC-16/MODBUS over everything before.
- Read-only query: cmd `0xC007`, len 0 → `55 60 01 07 C0 00 00 <seq> <crc>`. Reply `0xC007` (or push `0xE001`): `N, (id, status)×N`; id 02 L, 03 R, 04 case; status bit 7 charging, bits 0–6 %.

### 4.10 Others
- Motorola Moto Buds: RFCOMM, opcode `0x0005` → `[L, R, case]` (`0bSVVVVVVV`, 0xFF unknown), frame `"HEAD" <len LE16> <frame> <CRC-32 LE> "TAIL"` (Juanipis/motobuds MIT, via BatteryHub, untested). L.
- Jabra Elite (BT): HFP + Fast Pair advert battery (verified Elite 8 Active by BatteryHub). Jabra GN protocol is for USB/Link dongles only.
- Pixel Buds Pro: Google "Maestro" protocol over RFCOMM (pbpctrl) – complex, not needed if Fast Pair works (?).
- Xiaomi/Redmi RFCOMM protocol: exists in third-party apps (e.g. EncoDeck, "not verified on hardware") → **?**.

---

## 5. Brand / model → mechanism table

Legend: **HFP** = Windows property via Hands-Free node (already in PilMonitor). **BLE-A** = Apple advert. **FP-adv** = Fast Pair advert battery. **FP-str** = Fast Pair Message Stream. **RF** = vendor RFCOMM. **GATT** = LE GATT read. ✓ works/confirmed by a source · ~ likely, unverified · ✗ not available · ? unknown.

| Brand / models | HFP (today) | Advert | RFCOMM / GATT | Best path & notes | Conf. |
|---|---|---|---|---|---|
| AirPods (all) | ✗ (skipped on purpose; Windows rarely shows AirPods) | BLE-A ✓ | AAP (L2CAP, not needed) | already done; add 0x2028, 0x202D, (0x2030/0x2036 M) | H |
| Beats earbuds (Powerbeats3/4/Pro/Pro 2/Fit, BeatsX, Flex, Studio Buds/+, Fit Pro, Solo Buds) | ~ but **skipped** by Apple VID rule | BLE-A ✓ (L/R/case) | – | **add PIDs to AirPods table** | H (ids), M (fields on old W1 Beats) |
| Beats headphones (Solo3, Studio3, Solo Pro, Studio Pro, Solo 4) | ~ but skipped | BLE-A ~ (one value) | – | add PIDs; single battery | M |
| Beats Pill / Pill+ | ~ skipped | BLE-A ? | – | add PID, verify | L |
| Samsung Galaxy Buds (all gens) | ? (BatteryHub: not shown) | 0x0075 ✗ (obfuscated) | RF ✓ (nothing sent, L/R/case) | RFCOMM reader | H |
| Google Pixel Buds (A, Pro, Pro 2, 2a) | ~ | FP-adv ~ | FP-str ~, Maestro | FP-adv / FP-str | M |
| Sony WH-1000XM3/4/5/6, WH-CH, ULT Wear | ✓ (XM4 confirmed) | FP-adv ? | RF ✓ (MDR) | already via HFP; RF adds charging | H |
| Sony WF-1000XM3/4/5, LinkBuds, WF-C | ~ | FP-adv ? | RF ✓ (MDR, L/R/case) | RF for L/R/case | M-H |
| Bose QC35/700/QC45/QC Ultra headphones | ~ | ? | RF BMAP ✓ (QC35, QC Ultra 2) | HFP first, BMAP optional | M |
| Bose QC Earbuds / Ultra Earbuds | ~ | FP-adv ? | BMAP ? | HFP | L |
| Bose SoundLink speakers (Flex, Micro, Revolve) | ~ (have mic) | ? | ? | HFP | L |
| Sennheiser Momentum 3/4, Momentum TW | ~ | FP-adv ? | ✗ public | HFP | L |
| JBL Tune / Live / Tour earbuds & headphones | ~ | FP-adv ? | ✗ public | HFP; FP-adv/-str | L |
| JBL Flip 6/7, Charge 5/6 | ✗ (no mic) | 0x0057 no battery | GATT `AA 11 00` ✓ Flip 7, ✓ Charge 5 | JBL GATT reader | M |
| JBL Go 3/4, Clip 4/5, Xtreme, Boombox, PartyBox | ? (Go/Clip no mic → ✗) | ? | GATT ? (same AA protocol on Auracast gen ?) | needs captures | L |
| Marshall Emberton II | ✗ (no mic) | – | FP-str (address) + GATT BAS ✓ | BatteryHub-proven | H |
| Marshall Major IV/V, Motif, Minor | ~ (mic) | FP-adv ? | – | HFP | L |
| Marshall Stanmore/Acton | mains powered, no battery | – | – | n/a | H |
| Ultimate Ears Boom/Megaboom/Wonderboom/Everboom | ✗ (no mic on most) | ? | ✗ public battery read | **not possible today** | L |
| Anker Soundcore Liberty/Life/Space/AeroFit | ~ | FP-adv ? | RF ✓ (scale per model) | HFP; RF adds L/R + charging | M |
| Anker Soundcore Motion/Boom speakers | ~ if mic | ? | ? | HFP | L |
| Xiaomi / Redmi Buds | ~ | 0x038F ~ (Haylou W1 only), FP-adv ? | ? | HFP; Xiaomi advert experimental | L |
| Huawei / Honor FreeBuds, FreeClip | ~ | ? | RF ✓ (cmd 01 08) | RF | M |
| Nothing Ear / CMF Buds | ? (BatteryHub: not shown) | FP-adv ? | RF ✓ (C007) | RF | M |
| OnePlus Buds / OPPO Enco | ~ | HeyTap ? , FP-adv ? | ? | HFP | L |
| Jabra Elite (BT) | ✓ (typical) | FP-adv ✓ (Elite 8 Active) | – | HFP + FP-adv for L/R/case | M-H |
| Bang & Olufsen Beoplay | ~ | FP-adv ? | ✗ public | HFP | L |
| Edifier, Tribit, ttec, Harman Kardon, Skullcandy, Shokz | ✓ ttec Dynamite Quattro (repo); others ~ if mic | Skullcandy FP ? | ✗ public | HFP only | M (ttec H) |
| Motorola Moto Buds | ? | ? | RF (0x0005) L | RF | L |

---

## 6. Not possible (without vendor app / pairing / writes)
- Devices with **no microphone and no LE side/protocol** (UE Boom family, older JBL Flip/Charge without the BLE control service, many cheap speakers): nothing to read.
- Samsung / Huawei / OPPO / Sony / Bose **BLE adverts**: no public battery layout.
- Swift Pair: no battery.
- BAS that requires encryption on an LE side Windows cannot pair.
- Fast Pair model-id → product name lookup: needs Google's online Nearby API (network) – use the Windows device name instead.
- Any Classic device that is **not connected** to this PC: reading would page/connect it (must not).

## 7. Sources
- Microsoft Learn – Bluetooth accessory guidelines, Battery profiles and services: https://learn.microsoft.com/en-us/windows-hardware/design/accessory-guidelines/bluetooth-accessory-guidelines/bluetooth-accessory-guidelines-battery-profiles-services
- Microsoft Learn – Swift Pair: https://learn.microsoft.com/en-us/windows-hardware/design/component-guidelines/bluetooth-swift-pair
- Google Fast Pair – Provider spec / Battery Notification / Message Stream / Device Information: https://developers.google.com/nearby/fast-pair/specifications/service/provider , …/extensions/batterynotification , …/extensions/messagestream , …/extensions/deviceinformation
- furiousMAC/continuity proximity_pairing.md: https://github.com/furiousMAC/continuity/blob/master/messages/proximity_pairing.md
- SpriteOvO/AirPodsDesktop AppleCP.h
- ocopus-labs/ReUI `crates/reui-hub/src/modules/devices/catalog/apple.rs` (AppleDB + The Apple Wiki PIDs); netspooky/dissectors `acble.lua`; annoyedmilk/airpods-tui `apple_models.rs`; raulgg/pods-control `docs/compatibility.md`
- krisgfx9/Wireless-Device-Battery-Monitor (BatteryHub, GPL-3): `src/drivers/{ble_adverts,fastpair,fastpair_stream.h,galaxy_buds*,sony_headphones*,soundcore*,nothing_ear*,jbl_speaker*,marshall,moto_buds,bt_session_gate.h}`, `docs/marshall.md`
- ffrafat/JBLControl docs/PROTOCOL-FLIP7.md
- timschneeb/GalaxyBudsClient; Freeyourgadget/Gadgetbridge (Sony); Oppzippy/OpenSCQ30; melianmiko/OpenFreebuds (`spp_commands.py`, `package.py`, `handler/battery.py`, `generic/spp.py`); Denton-L/based-connect; aaronsb/bosectl
- erfanium/sound-output-tiles `budBattery.js` (Xiaomi 0x038F)
- dkamioka/bluetooth-battery-tray; nikvoronin/xm4battery; SpartanX1/bluetooth_classic_battery_windows; inthehand.com "12 Days of Bluetooth – Hands-Free" (XAPL/IPHONEACCEV)
- Eddie02345/seuil (Samsung 0x0075 advert structure)
