# Battery research: Logitech (incl. G headsets, Astro) and Corsair

Research date: 2026-12-12. Read-only research; nothing in the PilMonitor repo was changed.

## Offset convention

All byte offsets below use the **Windows raw HID buffer**, the way PilMonitor's `HidConn` sees it: byte 0 is the report ID, or 0x00 when the collection has no numbered reports.
- Linux hidraw and hidapi strip the leading 0x00 of an unnumbered report on read. Their offsets therefore become **+1** on Windows.
- Numbered reports keep the same offsets everywhere.

Where a source used another convention, I converted the offsets and say so.

Confidence:
- **high**: two independent sources agree, or a source states it verified the value on hardware.
- **medium**: one good source.
- **low**: inferred, or unclear on Windows.

---

## 1. Device table

| Brand / model | Connection | VID:PID | HID interface (Windows TLC) | Protocol (section) | Value type | Read-only? | Vendor app must close? | Confidence |
|---|---|---|---|---|---|---|---|---|
| Logitech Unifying receiver | 2.4 GHz receiver | 046D:C52B, C532 | FF00/0001 (short, 7 B) + FF00/0002 (long, 20 B) | HID++ 2.0 (§2.2), HID++ 1.0 registers (§2.4) | % / level / mV | yes | no | high |
| Logitech Bolt receiver | receiver | 046D:C548 | same | same | | yes | no | high |
| Logitech LIGHTSPEED receivers | receiver | 046D:C539, C53A (PowerPlay), C53F, C541, C543, C545, C547, C54D | same | HID++ 2.0 | | yes | no | high (kernel hid-ids.h + Solaar) |
| Logitech Nano receivers (often HID++ 1.0 devices) | receiver | 046D:C52F, C534 (kernel/Solaar); Solaar also C518, C51A, C51B, C521, C525, C526, C52E, C531 (G700), C535 (Dell), C537 (G602), C517 (27 MHz) | same | HID++ 1.0 registers 0x07/0x0D (§2.4); HID++ 2.0 when supported | coarse / % | yes | no | high (PIDs), medium (which register each one has) |
| Logitech wired-mode USB HID++ devices (mouse/keyboard on cable) | USB | 046D:C08D G502 LS, C095 G502 X Plus, C098 G502 X LS, C087/C090 G703, C081 G900, C086/C091 G903, C088 G Pro, C08A MX Vertical, C094 PRO X Superlight, C09B Superlight 2, C09A PRO 2 LS, C343 G915 TKL (kernel); Solaar range C07D–C094, C32B–C344 | FF00/0002 (+0001) | HID++ 2.0, **device index 0xFF** (§2.3) | % / mV | yes | no | high |
| Logitech Bluetooth Classic HID++ devices | BT | 046D:B0xx/B3xx (Bluetooth PIDs) | FF00/0002 | HID++ 2.0, index 0xFF (reply may carry 0x00) | | yes | no | medium (openlogi) |
| Logitech BLE devices: MX Master 2S/3/3S/4, MX Anywhere 3/3S, MX Ergo, MX Vertical, Lift, Signature M650/K650, MX Keys S/Mini, Pebble K380S, Pop Icon Keys, Wave Keys, K950, K980, Keys-To-Go 2, Casa | BLE | 046D:B012, B015, B019, B01D, B01E, B020, B023, B025, B034, B037, B038, B042, B369, B36E, B36F, B370, B371, B374, B377, B378, B380, B383, B384, B386, B388, B38C, B38F, B391, B35F (G915 TKL) | **FF43/0202, long-only (0x11)** | HID++ 2.0, index 0xFF (§2.3) | % | yes | no (Options+ shares the handle) | medium-high (kernel PIDs + openlogi page pair) |
| Logitech G533 | own dongle | 046D:0A66 | FF43/0202 iface 3 | HID++ 2.0 at 0xFF; HeadsetControl hardcodes idx 0x07 func 0 → voltage | mV → curve | yes | no | high |
| Logitech G535 | own dongle | 046D:0AC4 | **000C/0001 iface 3** (HeadsetControl) | HID++ 2.0 at 0xFF (idx 0x05 func 0) | mV → curve | yes | no | medium |
| Logitech G633 / G635 / G933 / G935 | own dongle | 046D:0A5C, 0A89, 0A5B, 0A87 | FF43/0202 | 0x1F20 ADC (idx 0x08 in HeadsetControl; the kernel uses feature 0x1F20 for G935) | mV | yes | no | high |
| Logitech G733 | own dongle | 046D:0AB5, 0AFE, 0B1F | FF43/0202, long-only (openlogi) | same as G633 | mV (G633 curve) | yes | no | high |
| Logitech G PRO / PRO X Wireless | own dongle | 046D:0AA7 (G PRO), 0AAA, 0ABA (PRO X), 0AFB, 0AFC (HeadsetControl calls these "G PRO X2 variant 0/1") | FF43/0202 | HID++ 2.0 (idx 0x06 func 0) | mV | yes | no | high |
| Logitech G431/G432/G433 | USB wired (7.1) | 046D:0A9B, 0A9C, 0A6D | — | no battery | — | — | — | high |
| Logitech G930 | own dongle | 046D:0A1F | FF00/0001 | opaque SetFeature `FF 09 00 FD F4 10 05 B1 BF A0 04`, 3× GetFeature, [13] raw 44..91 | raw → % | **unclear** (looks like a memory read; not documented) | ? | low; do not add |
| **Logitech G PRO X 2 LIGHTSPEED** | own dongle | 046D:**0AF7** | **FFA0/0001 iface 3**, report 0x51, 64 B | Centurion (§3), fixed frame or discovery | % | yes | no (G HUB can share) | high (HeadsetControl, merged 2026-03-03; kernel patch on LWN; Solaar) |
| **Logitech G522 LIGHTSPEED** | dongle / USB | 046D:**0B18** dongle, **0B19** wired (Solaar) | FFA0/0001 iface 3, report 0x50, addr 0x23 | Centurion 0x50 variant (§3) | % | yes | no | high (HeadsetControl verified + Solaar) |
| **Logitech G PRO X 3 LIGHTSPEED** | dongle | 046D:**0B45** | FFA0/0001 iface 3, 0x50 0x23 | Centurion 0x50 (§3) | % | yes | no | medium-high (HeadsetControl, verified on rev 1.02) |
| **Logitech ASTRO A20 X** | transmitter | 046D:**0B35** (wireless, iface 5); **0B2E** (USB wired, iface 3, no bridge) | FFA0/0001 | Centurion 0x50 0x23 (§3) | % | yes | no | medium-high (HeadsetControl, verified on Windows) |
| **Logitech ASTRO A50 Gen 5 base** | base station | 046D:**0B1C** | FF32/0074 iface 8, report 0x02, 64 B | Astro vendor protocol (§4.1) | % + dock flag | yes (GET) | not stated; probably shares | high (HeadsetControl, hardware-verified) |
| **ASTRO A50 Gen 4 base** | base station (switch set to PC) | **9886:002C** (console mode re-enumerates as 9886:002B with no HID) | FF32/0074 iface 6, report 0x02 | Astro eh-fifty protocol (§4.2) | % + charge bit | yes (GETs only; never 0x61 SAVE) | not stated | medium (HeadsetControl, verified on Linux only) |
| ASTRO A50 X | base | ? | ? (HeadsetControl comment: "Centurion, report 0x51") | probably Centurion | — | — | — | low: no PID found |
| ASTRO A50 Gen 3, A20 Gen 1/2, A30 | — | ? | ? | no source found | — | — | — | — |
| Logitech G435 | dongle 046D:0ACB (+ BT) | 046D:0ACB | FFC0/FFC3 vendor pages | **no battery path known** (author: needs bootloader mode) | — | — | — | medium (dev.to teardown) |
| Corsair Void / Void Pro / Void Elite Wireless, HS70 Wireless | own dongle | 1B1C:0A0C, 0A2B, 1B23, 1B25, 1B27, 0A14, 0A16, 0A1A, 0A51, 0A55, 0A75 (kernel); 0A38, 0A4F HS70 (HeadsetControl) | FFC5/0001 iface 3 | legacy `C9 64` (§6.1) | % (+mic bit) | yes | no | high |
| Corsair Void USB/Surround (wired) | USB | 1B1C:0A0F, 1B1C, 1B29, 1B2A, 0A30, 0A31, 0A17, 0A1D, 0A18, 0A1E, 0A1F, 0A52, 0A56, 0A53, 0A57 | — | no battery (wired) | — | — | — | high (kernel) |
| Corsair Virtuoso XT / SE (Wireless) | dongle | 1B1C:0A64 (XT), 0A3E (SE) | FF42/0001 iface 3 | Bragi, report OUT 0x02 / IN 0x01 (§6.2) | 0..1000 | yes (GET) | no | high |
| Corsair Virtuoso XT / SE on USB cable | USB | 1B1C:0A62 (XT), 0A3D (SE) | FF42/0001 iface 3, target **0x08** | Bragi | 0..1000 | yes | no | high (HeadsetControl) |
| Corsair Virtuoso RGB Wireless / HS80 RGB Wireless / other SE dongles | dongle | 1B1C:0A40, 0A42, 0A44, 0A6B, 0A73 (OpenLinkHub "HEADSET DONGLE"); headset PIDs behind them: 0A41/0A43 Virtuoso, 0A69/0A71 HS80 RGB W, 0A3F SE | iface 3 (0A3E/0A40 explicitly FF42) | same Bragi as Virtuoso XT; battery also pushed as report 0x03 | 0..1000 | yes | no | medium (OpenLinkHub). **Which dongle PID is which model is inferred.** |
| Corsair Void Wireless V2 / Void MAX V2 / Virtuoso MAX / HS80 MAX (+ Xbox variants, HS80 MAX V2) | dongle | 1B1C:2A08 Void W V2, 2A12 Void MAX V2, 2A05 Void MAX V2 Xbox, 2A02 Virtuoso MAX, 2A03 Virtuoso MAX Xbox, 0A97 / 2A0F HS80 MAX, 2A0C HS80 MAX Xbox, 2A1A HS80 MAX V2 | iface 4 (some iface 3) | Bragi + GET-only "wake" handshake (§6.3) | 0..1000 | **yes, without software mode** | no | medium-high (HeadsetControl for 2A08/2A02/0A97; OpenLinkHub for the rest) |
| Corsair Slipstream dongles (mice/keyboards): Dark Core RGB Pro (SE), Ironclaw RGB W, Harpoon RGB W, M65 RGB Ultra W, M75 W, M75 Air, Katar Elite W, Nightsabre, Sabre RGB Pro W, Nightsword V2, Darkstar, Scimitar Elite W, K57, K70 Pro/Core TKL W, K100 Air, Vanguard W, MAKR 75 … | dongle | 1B1C:1BDC, 1B7F, 1BA6, 2B00, 1B65 (Harpoon), 1B81 (Dark Core RGB Pro), 1B66 (Ironclaw, ckb), 1B62 (K57, ckb) | iface 1 (commands), iface 2 (events) | Bragi, unnumbered (§6.4) | 0..1000 | GET yes; works in hardware mode? **unverified** | iCUE should be closed (shared session state) | medium (protocol), low (hardware-mode reads) |
| Corsair Slipstream V2 dongles | dongle | 1B1C:2B1B, 2B42 (Sabre v3 Pro) | iface 1 | Bragi V2 framing with a "login" command `1B 01` | — | **unclear; skip** | — | low |
| Corsair Sabre V2 Pro dongles | dongle | 1B1C:2B2A, 2B34, 2B35 | ? | own handler in OpenLinkHub (not examined) | — | — | — | low |
| Corsair wireless mice/keyboards on USB cable (Bragi direct) | USB | e.g. 1B1C:1B80 Dark Core RGB Pro, 1B7E Pro SE, 1B4C Ironclaw W, 1B5E Harpoon W, 1BB5/1BD6 M65 Ultra W, 1BF1/2B08 M75 W, 1BF2 M75 Air, 1BB8 Nightsabre, 1B94 Katar Pro W, 1BAB K100 Air, 1B6E K57, 2B02 K70 Core TKL W, 2B14 K70 Pro TKL W, 1BB6 K70 Pro Mini … | iface 1 | Bragi target 0x08 | 0..1000 | GET | iCUE | medium |
| Corsair older "NXP" wireless: Dark Core RGB / RGB SE, K63 Wireless | dongle / USB | 1B1C:1B64, 1B51 (dongles), 1B35, 1B4B (wired); K63 WL 1B45, 1B50, 1B8C, 1B8F | Corsair vendor iface (64 B) | NXP `0E 50` (§6.5) | 5-step level | GET (read-only field) | iCUE | low on Windows (ckb-next talks raw USB) |
| Corsair HS55 Wireless, HS65 Wireless, HS75 XB | — | ? | ? | no source | — | — | — | — |

---

## 2. Logitech HID++

### 2.1 Windows collections

openlogi `crates/openlogi-hid/src/transport.rs` (a project that runs on Windows) and the Unifying DJ specification list these HID++ collections:

| Usage page / usage | What | Reports |
|---|---|---|
| FF00 / 0001 | receivers, wired USB, BT-classic: **short** collection | 0x10, 7 bytes |
| FF00 / 0002 | same devices: **long** collection | 0x11, 20 bytes |
| FF43 / 0202 | **BLE-direct** devices (Lift, Signature, MX over BLE) **and the G733 headset**: long only | 0x11 only; short requests must be sent as long |
| FF43 / 0602 | wired G keyboards (e.g. G513): both widths in one collection | 0x10 + 0x11 |
| FF43 / 1A02 | MX Creative Keypad | |

On Windows each top-level collection is its own handle.
- **Short reports (0x10) are delivered only on the FF00/0001 handle; long reports (0x11) only on FF00/0002.** LGSTrayBattery (a Windows app) opens both and runs a reader thread on each.
- HID++ 2.0 requests may go out as short or long. The reply comes back as **long** (0x11) on the long handle. LGSTrayBattery sends 7-byte requests on the short handle and receives the long reply.
- HID++ 1.0 error replies (`10 dd 8F …`) and HID++ 1.0 notifications (`10 dd 41 …` device connected, `40` disconnected) are **short**. They arrive on FF00/0001.

Device index:
- Receiver slots are 1..6.
- Receiver itself and any directly connected device (USB cable, BT, BLE, G headset dongle) use 0xFF.
- Solaar: a BT device may answer with index **0x00** instead of 0xFF (`reply_devnumber == devnumber ^ 0xFF`).

### 2.2 HID++ 2.0 battery features (long report)

Request: `11 dd ii (fn<<4 | swid) p0 p1 p2 …` (20 bytes). Reply: `11 dd ii (fn<<4|swid) r0 r1 …`, so r0 is buffer[4].
Error reply: `11 dd FF ii (fn<<4|swid) err` (HID++ 2.0 error).
Use root `getFeature` first: `11 dd 00 (0<<4|swid) FH FL`. Reply buffer[4] is the index (0 means the feature is absent).

| Feature | Function | Reply layout (buffer offsets) | Status values | Source |
|---|---|---|---|---|
| 0x1000 BATTERY_STATUS | 0 getBatteryLevelStatus | [4] level %, [5] next level %, [6] status | 0 discharging, 1 recharging, 2 almost full (charging), 3 full, 4 slow recharge, 5 invalid battery, 6 thermal error (Solaar); kernel 5-7 errors. **The kernel says capacity is reported as 0 (unknown) in every state except discharging.** When status=3, show 100%. | kernel `hidpp20_batterylevel_map_status_capacity`, Solaar `decipher_battery_status` (high) |
| 0x1001 BATTERY_VOLTAGE | 0 getBatteryInfo | [4..5] mV big-endian, [6] flags | bit7 set = external power. Then (kernel/LGSTray) bits0-2: 0 charging, 1 full, 2 not charging; Solaar uses bits0-1 the same way. bit3 fast, bit4 slow, bit5 critical (Solaar). bit7 clear = discharging. | kernel, LGSTrayBattery `Battery1001.cs`, Solaar (high) |
| 0x1004 UNIFIED_BATTERY | 0 getCapabilities | [4] supported level mask, [5] flags: bit0 rechargeable, bit1 state-of-charge supported | | kernel (high) |
| | 1 getStatus | [4] SoC %, [5] level bits (8 full, 4 good, 2 low, 1 critical), [6] charging status, [7] external power | [6]: 0 discharging, 1 charging, 2 slow charging, 3 complete, 4 error | kernel `hidpp20_unifiedbattery_map_status` (high). Our code matches. |
| 0x1F20 ADC_MEASUREMENT | 0 | [4..5] mV big-endian, [6] flags | 0x01 discharging, 0x03 charging, 0x07 full, 0x0F/other unknown. Solaar: bit0 = present, bit1 = charging. | kernel `hidpp20_map_adc_measurement_1f20` (high) |
| 0x0005 DEVICE_NAME | 2 getDeviceType | [4] type | 0 keyboard, 2 numpad, 3 mouse, 4 trackpad, 5 trackball, 8 headset, 11/12 joystick/gamepad | (already implemented) |

The kernel probes features in this order: 0x1000, 0x1001, 0x1004, 0x1F20.

#### Voltage → % curves

- **0x1001** (kernel `hidpp20_map_battery_capacity`; same 100-entry table in LGSTrayBattery): 100 entries for 100%..1%. Key points:
  - 4186 = 100
  - 4067 = 90
  - 3989 = 80
  - 3922 = 70
  - **3859 = 60**
  - **3811 = 50**
  - **3778 = 40**
  - **3751 = 30**
  - **3717 = 20**
  - **3671 = 10**
  - 3646 = 5
  - 3579 = 2
  - 3537 = 1
  - Solaar's linear table is the same, with 3500 = 0.
- **0x1F20** (kernel `hidpp20_map_adc_measurement_1f20_capacity`, taken from HeadsetControl's G633 code; first value is 100%, each next one is 1% less):
  - `4030 4024 4018 4011 4003 3994 3985 3975 3963 3951 3937 3922 3907 3893 3880 3868 3857 3846 3837 3828 3820 3812 3805 3798 3791 3785 3779 3773 3768 3762 3757 3752 3747 3742 3738 3733 3729 3724 3720 3716 3712 3708 3704 3700 3696 3692 3688 3685 3681 3677 3674 3670 3667 3663 3660 3657 3653 3650 3646 3643 3640 3637 3633 3630 3627 3624 3620 3617 3614 3611 3608 3604 3601 3598 3595 3592 3589 3585 3582 3579 3576 3573 3569 3566 3563 3560 3556 3553 3550 3546 3543 3539 3536 3532 3529 3525 3499 3466 3433 3399`
  - percent = 100 − index of the first entry ≤ mV.
  - This is **very different** from a Li-ion 4.2 V curve: 3700 mV ≈ 57% here, ≈ 11% on our `HidUtil.LiIon`.
- **G headset curves** (HeadsetControl `protocols/logitech_calibrations.hpp`; mV → %, spline):
  - G533: 4200/3850/3790/3750/3680/3330 → 100/50/30/20/5/0
  - G535: 4175/3817/3766/3730/3664/3310
  - G633 = G635 = G933 = G935 = **G733**: 4100/3950/3850/3750/3650/3500/3300/3150 → 100/80/60/40/20/10/5/0
  - G PRO = PRO X = "PRO X2" (0AFB/0AFC): 4150/3830/3780/3740/3670/3320
  - DEFAULT: 4100/3850/3780/3730/3650/3300
  - HeadsetControl reports "unavailable" when mV is below the last point of the curve. Our existing curves match these.

### 2.3 Direct devices (USB cable, BT, BLE): index 0xFF

- Same HID++ 2.0 calls, with `dd = 0xFF`.
- BLE (FF43/0202) has **long reports only**: never send 0x10.
- Accept replies with `dd == 0xFF` **or 0x00** (Solaar).
- **Windows built-in battery: likely available for BLE Logitech devices, not verified by me.** They expose the GATT Battery Service, and if Windows shows % in Settings, PilMonitor's existing WMI path already sees it. HID++ over FF43/0202 gives % plus the charging state. Avoid listing the same device twice: match on the Bluetooth address or name.

### 2.4 HID++ 1.0 battery registers (old devices, read-only)

Source: Solaar `hidpp10.py` and `hidpp10_constants.py` (high confidence for the layout).

- **Request**, short report on **FF00/0001**: `10 dd 81 RR 00 00 00`. 0x81 = GET_REGISTER (short register), RR = 0x0D or 0x07.
- **Reply**, short on FF00/0001: `10 dd 81 RR b4 b5 b6`.
- **Error:** `10 dd 8F 81 RR err 00`.
  - err 0x01 = invalid sub-id (register missing)
  - 0x08 = unknown device (slot empty)
  - 0x09 = resource error, or 0x04 = connection failed (device asleep / unreachable)
- Solaar tries **0x0D** first, then 0x07.

| Register | Layout | Meaning |
|---|---|---|
| 0x0D BATTERY_CHARGE | [4] = charge %, [6] & 0xF0 = status | 0x30 discharging, 0x50 recharging, 0x90 full |
| 0x07 BATTERY_STATUS | [4] = level code, [5] = charging byte | level: 7 → FULL (Solaar 90%), 5 → GOOD (50%), 3 → LOW (20%), 1 → CRITICAL (5%), other → EMPTY (0). Charging: 0x00 discharging; `&0x21==0x21` recharging; `&0x22==0x22` full. If `charging & 0x03` and level==0, there is no level (charging-only report). |

HID++ protocol ping: `10 dd 00 1x 00 00 MM`, which is root getProtocolVersion with a ping byte.
- HID++ 2.0 devices answer `11 dd 00 1x maj min MM` (long).
- HID++ 1.0 devices answer the short error `10 dd 8F 00 1x 01 …`.
- Error 0x08 means no device in the slot; 0x09 or 0x04 means it is unreachable.

Receiver registers that are read-only and useful (send to dd = 0xFF):
- `10 FF 81 02 00 00 00`: RECEIVER_CONNECTION. The reply's [5] is the number of connected devices (LGSTrayBattery uses [5]; Solaar `extract_connection_count`).
- `10 FF 83 B5 2N 00 00`: read long register 0x2B5 (pairing info). **The reply is long (0x11) on FF00/0002.** For slot N = 1..6, send sub 0x20+N−1 (Unifying / LIGHTSPEED) or 0x50+N (Bolt).
  - Unifying layout: pair_info[7] & 0x0F = kind, [3..4] = wpid.
  - Bolt layout: [1] & 0x0F = kind.
  - Reply offsets: buffer = `11 FF 83 B5 <data>`, so pair_info[k] is buffer[4+k]. Medium confidence on the exact offsets.
  - This tells which slots are paired without waking the devices.
- **Do not send** `10 FF 80 02 02 00 00` (write register 0x02 = "trigger device arrival notifications"). LGSTrayBattery and Solaar use it. It is harmless and non-persistent, but it is a SET, so it is outside our rule.

### 2.5 Existing PIDs in detect.ps1

- Ours: C52B, C532, C534, C539, C53A, C53D, C53F, C541, C543, C545, C547, C548, C54D. All appear in kernel/Solaar. C53D is in Solaar as LIGHTSPEED (usb.ids says "G631 Keyboard").
- **No source for receiver PIDs newer than C54D.** `Logitech.Poll` does not filter by PID, so new receivers are read anyway.
- Possible label-only additions for detect.ps1: C52F, C531, C537, C518, C51A, C51B, C521, C525, C526, C52E, C535, C517 (nano / old).

---

## 3. Logitech Centurion (G PRO X 2, G522, PRO X 3, A20 X)

Sources:
- HeadsetControl `lib/devices/protocols/logitech_centurion_protocol.hpp`, `logitech_gpro_x2_lightspeed.hpp`, `logitech_g522_lightspeed.hpp`, `logitech_gpro_x3_lightspeed.hpp`, `logitech_astro_a20x.hpp`
- Solaar `base.py` and `centurion.py`
- kernel patch `hid-logitech-headset` (LWN 1093805)

Transport: usage page **0xFFA0**, usage 0x0001, 64-byte input and output reports.

| Variant | Frame header | PIDs |
|---|---|---|
| 0x51 | `[0]=0x51 [1]=len [2]=flags [3..]=payload` | 0AF7 PRO X 2 |
| 0x50 (addressed) | `[0]=0x50 [1]=device_addr (0x23 seen on all) [2]=len [3]=flags [4..]=payload` | 0B18/0B19 G522, 0B45 PRO X 3, 0B35/0B2E A20 X |

- `len` = payload bytes + 1 (it counts the flags byte). flags = 0x00 for one frame.
- Solaar learns device_addr from the first frame it receives. It can also brute-force it with a read-only ROOT.GetProtocolVersion: payload `00 10 00 00 00`, 5 ms per address.

Payload:
- Direct call: `feat_idx, (fn & 0xF0) | swid, params…`
- Bridged call to the headset behind the dongle (the battery lives there):
  - `bridge_idx, 0x10|swid, sizeHi(0x0F mask), sizeLo, 00, sub_feat_idx, (fn&0xF0)|swid, params…`
  - size = 3 + params.
- Replies:
  1. The dongle first sends an ACK: `bridge_idx, 0x1|swid …`.
  2. Then the answer: `bridge_idx, 0x10 (sw 0), …, [4]=0x00, [5]=sub_feat_idx (0xFF means error), [6]=fn|sw, [7..]=params`. Indices are relative to the payload start.
  - Bridge connection event: `bridge_idx, 0x00, 0x00, connected(0/1)`. 0 means headset off.
- Feature lookup is read-only:
  - Root getFeature on the dongle: `00 (0x00|swid) 00 03` gives the bridge index (0x0003 = CENTURION_BRIDGE).
  - Then bridged root getFeature `00 04` (0x0104 = CENTURION_BATTERY_SOC) gives the sub index.
  - A20 X USB-wired (0B2E) has no bridge: use a direct getFeature(0x0104).
- Battery 0x0104 function 0. Reply params: [0] = % (0..100), [1] = % again, [2] = charging status.
  - 0 discharging, 1 charging, 2 charging via USB, 3 charge complete (Solaar).
  - HeadsetControl counts only 1/2 as charging.
- Offline:
  - bridge event connected = 0, or
  - bridge rejects the request (`FF bridge_idx 0x1x …`) / ACK with no answer. Then the bridge status function 0, a direct read, replies `03 E8 00 00 01` when the headset is off and `03 E8 00 01 01` when on (params [2..3] = connected count).

**PRO X 2 shortcut** (fixed frame, no discovery; kernel patch and HeadsetControl "legacy" path, verified):
- Send OUT `51 08 00 03 1A 00 03 00 04 0A`, zero-padded to 64.
  - This is the bridge (idx 3) call to sub-feature idx 4 = battery, swid 0xA.
- Read up to ~4 frames:
  - `[1]==0x03`: ACK, skip.
  - `[1]==0x05`: power event. `[6]==0x00` means the headset is off.
  - `[1]==0x0B && [8]==0x04`: battery frame. **[10] = %** (≤100), **[12] = 0x02 charging**.
- Windows offsets equal these (numbered report 0x51).
- The kernel polls every 120 s and says one request is enough, no handshake.

Read-only: yes. Only getFeature, GetProtocolVersion, bridge status and battery getters are used. The writes in these sources (sidetone 0x0604 fn 1, auto-sleep 0x0108 fn 1, EQ, lights) must never be sent.

---

## 4. Astro

### 4.1 ASTRO A50 Gen 5 base, 046D:0B1C (HeadsetControl `logitech_astro_a50.hpp`, hardware-verified)

- Interface 8, usage page 0xFF32, usage 0x0074, report ID 0x02, 64-byte interrupt reports.
- GET battery: `02 0C 03 00 06 0C` + zeros (64 B).
  - [1] = 0x0C marker, [2] = len = 3, [4] = CMD 0x06, [5] = handle (echo token, any value).
- Reply, matched on [0]=02, [1]=0C, [4]=06, [2]>3: `02 0C 06 00 06 00 <pct> <pct2> <dock/charging>`.
  - **[6] = %**, [8] ≠ 0 means docked / charging.
- The device also pushes these frames unsolicited. Skip frames with another CMD.

### 4.2 ASTRO A50 Gen 4 base, 9886:002C (HeadsetControl `logitech_astro_a50_gen4.hpp`, from eh-fifty; verified on Linux only)

- Interface 6, FF32/0074, report 0x02, 64 B, strictly one reply per request.
- Request: `02 CMD [LEN PAYLOAD]`, 0-padded. Reply: `02 STATUS LEN PAYLOAD…`.
  - STATUS 0x02 = OK with data, 0x00 = accepted, 0x01 = error.
  - The payload starts at [3].
- Step 1, link: `02 54`. Reply [3] bit1 = headset linked (bit0 = docked).
  - **The base serves the last level after the headset powers off**, so gate on this bit.
- Step 2, battery: `02 7C`. Reply [3]: bit7 = charging, bits0-6 = %.
- After a timeout, read and discard one stale reply before the next request.
- **Never send 0x61 (SAVE_VALUES)** or any setter.

---

## 5. Read-only review of our current Logitech code

See the "Bugs" section at the end. In short, the HID++ 2.0 parsing in `PilMonitor.cs` is right for 0x1004 and 0x1001. It is wrong or incomplete for:
- 0x1000 while charging
- 0x1F20 curve
- short-collection handling
- direct and BLE devices

---

## 6. Corsair

### 6.1 Legacy Void family (kernel `hid-corsair-void.c`, HeadsetControl `corsair_void_rich.hpp`)

- UsagePage FFC5 / 0001, interface 3.
- OUT report 0xC9, 2 bytes: `C9 64`, sent as an output report (`hid_hw_raw_request(..., HID_OUTPUT_REPORT)`).
- The status input report is 0x64, 5 bytes (Windows offsets = kernel offsets, numbered).
  - [1] bit7 = power button.
  - [2] bits0-6 = % (reads ~54 too high while charging, capped at 100), bit7 = mic boom up.
  - **[3] connection:** 16 wired, 38 initialising, 49 lost, 51 disconnected searching, 52 disconnected not searching, **177 normal**.
  - **[4] battery status:** 0 unavailable/disconnected, 1 normal, 2 low, 3 critical (shutdown), 4 fully charged, 5 charging.
- The kernel shows battery **only if [3]==177 and [4]!=0**.
- The headset also pushes 0x64 by itself on mic or power events.
- Firmware query `C9 66` → report 0x66 is also read-only (not needed).
- Never send: 0xCA (notification sound), 0xC8 (lights), 0xFF feature (sidetone).

### 6.2 Bragi headsets with numbered reports: Virtuoso XT/SE and the "HEADSET DONGLE" family

Sources: HeadsetControl `corsair_virtuoso_xt.hpp` (hardware-tested), OpenLinkHub `headsetdongle.go`.

- Collection FF42/0001, interface 3. OUT report **0x02**, IN report **0x01**, 64 bytes.
- GET: `02 TT 02 PP 00` + zeros.
  - TT = 0x09 headset behind the receiver, 0x08 the device itself (wired headset).
  - PP = property: **0x0F battery level 0..1000**, **0x10 battery status**.
- Reply: `01 SS 02 ST v0 v1 v2 v3`.
  - SS = 0x01 when relayed from the headset, 0x00 when from the device itself.
  - [2] = command echo 0x02.
  - **[3] status:** 0x00 ok, 0x05 no such property, 0x09 write refused.
  - [4..7] = little-endian value.
- Battery = value / 10. Charge status (ckb-next `BATT_STATUS` enum): **1 charging, 2 discharging, 3 charged**. HeadsetControl only tests 1.
- Unsolicited reports to skip:
  - 0x0E volume events.
  - Report **0x03** pushes from OpenLinkHub: `03 01 01 0F 00 LL HH` = battery (value at [5..6]/10); `03 xx xx 10 xx ST` = charge status at [5]; `[3]==0x36` = connection (data[5]: 0x00 off, 0x02 on).
- **HeadsetControl: reading battery and charge state does NOT need software mode.**
  - Writes are refused until property 0x03 is set to 2 (software mode), and that pops the audio.
  - Settings written in software mode persist. **We never send SET (0x01) or property 0x03.**
- Plugging the USB-C cable into a Virtuoso XT re-enumerates it as 0A62. The receiver then says no headset.

### 6.3 Bragi V2 headsets (Void Wireless V2, Virtuoso MAX, HS80 MAX, …)

Sources: HeadsetControl `corsair_void_v2w.hpp`, OpenLinkHub `voidV2dongle.go`, `voidV2W.go`.

- Interface 4 (OpenLinkHub uses 3 for some PIDs). HeadsetControl writes 65 bytes `00 02 EP CMD PROP …`. With the hidapi report-ID-0 convention, the bytes on the wire are `02 EP CMD PROP`. That is identical to the Virtuoso XT frame (report 0x02).
- The replies are parsed at [4..5] like the Virtuoso. So it is **probably the same numbered OUT 0x02 / IN 0x01 framing**.
  - **Unverified on Windows (low-medium).** Decide from HidP caps: OutLen 64 and a report-ID-0x02 OUT means numbered; OutLen 65 means unnumbered, so prepend 0x00 and the value shifts +1.
- GET-only "wake" handshake. HeadsetControl does it so the headset answers **without** software mode, "avoids an audible pop". Order:
  1. `02 08 02 13` (GET receiver firmware)
  2. `02 08 02 12` (GET receiver PID; ckb-next names 0x12 BRAGI_PID)
  3. flush input
  4. `02 09 02 12` (GET headset PID); read one reply. An empty reply or timeout means the headset is offline.
  5. `02 09 02 0F` (GET battery). [4..5] LE 1..1000, /10.
- The receiver sometimes answers with the paired-headset ID instead of the level. Retry up to 3 times while the value is 0 or >1000.
- Charge status: `02 09 02 10`, reply [4] (OpenLinkHub `voidV2W.go`).
- Everything here is a GET → read-only.
- HeadsetControl's **initializeDevice** sends `01 03 00 02` (SET mode = software). That is only for setters. **Never use it.**

### 6.4 Slipstream dongles for mice/keyboards (Bragi, unnumbered)

Sources: OpenLinkHub `slipstream.go`, ckb-next `bragi_proto.h`, `bragi_common.c`, `device_bragi.c`.

- Command interface 1 (64-byte reports, no report ID). Event/listener interface 2.
- On the wire, the ckb-next convention: request `DD CMD PROP 00`, reply `DD CMD STATUS v0 v1 v2`.
  - DD = 0x08 the dongle or a wired device; 0x09+ a wireless subdevice.
- **Windows buffer:** request `[0]=00 [1]=DD [2]=02 (GET) [3]=PP`, padded to OutLen (65).
  - Reply `[0]=00 [1]=DD [2]=02 [3]=status (0 ok, 5 not supported) [4..5]=value LE`.
  - OpenLinkHub reads hidapi [3:5], which is Windows [4..5]. ckb-next's value is at raw [3..5].
- Subdevice endpoint:
  - OpenLinkHub reads the device list with `0x24`, which needs the handle commands open `0D`, `09`, read `08`, close `05`. Those are session writes, not settings, but **we should avoid them**.
  - endpoint = 0x08 + deviceType; with a single paired device it is always **0x09**.
  - So: try DD=0x09 (and 0x0A for a second device) and accept only status 0x00.
- Properties: 0x0F battery 0..1000 (÷10), 0x10 status (1 charging, 2 discharging, 3 charged), 0x12 PID, 0x13 firmware, **0x03 mode (never SET)**. Ping command = single byte 0x12 (`DD 12`).
- Unsolicited charge events on interface 2: data[2]==0x10, data[4]=status, hidapi offsets, so +1 on Windows.
- **Open question:** do GET 0x0F/0x10 work while the device is in hardware mode?
  - ckb-next and OpenLinkHub always switch to software mode first.
  - ckb-next itself first does GET 0x03 (mode) before setting it, which shows GETs work in hardware mode for at least that property.
  - **Unverified for battery (low-medium).** If the status is not 0, give up. Do **not** switch modes.
- iCUE keeps the dongle in software mode and runs its own transactions. Replies are broadcast to every open handle, so our GETs could be mis-read by iCUE and vice versa. I recommend **skipping when iCUE.exe is running**, or testing first.

### 6.5 NXP (older wireless: Dark Core RGB/SE, K63 Wireless)

Source: ckb-next `device.c` `nxp_get_battery_info`, `nxp_proto.h`.

- Request (raw USB, 64 B): `0E 50` (CMD_GET 0x0E, FIELD_BATTERY 0x50, "read only").
- Reply raw: [4] = level code 0..4, mapped by LUT {0, 15, 30, 50, 100}; [5] raw status: 1 discharging, 2 charging, 3 charged (ckb swaps 1/2 into its enum).
- **ckb-next talks raw USB endpoints, not Windows HID.** The Windows collection and whether a report ID is needed are unknown. If the report is unnumbered, the Windows offsets are +1: [5] level, [6] status. **Low confidence; needs a real device.**

### 6.6 Corsair: other notes

- **Software mode** (Bragi property 0x03 = 2, NXP `07 04 02`/lighting): reversible by setting 1/hardware. Side effects:
  - lighting freezes or stops
  - macros or keys route to software
  - headsets pop
  - if PilMonitor dies mid-session, the device stays in software mode until replugged or iCUE resets it
  - settings written in software mode persist (HeadsetControl)
  - **Verdict: must be avoided.** Battery GET does not need it on headsets (verified by HeadsetControl). On mice/keyboards it is unverified.
- **iCUE**: not required to close for the headset GETs (HeadsetControl docs don't mention it). Responses are shared, so expect occasional mismatched replies and match on command echo and target.

---

## 7. Bugs / weaknesses in our current code

Files: `PilMonitor.cs` (Logitech class), `MoreDevices.cs`.

1. **HID++ short collection is never opened** (`Logitech.Poll` filters FF00 / Usage 0x02 only). On Windows, every HID++ 1.0 reply goes to the separate FF00/0001 handle and is never seen. That covers the receiver's **error for an empty, unknown or asleep slot** (`10 dd 8F 00 1A 08/09`) and the connect notification `10 dd 41`. Consequences:
   - HID++ 1.0 devices are impossible to support.
   - Empty slots can only be detected by timeout. That explains the "LIGHTSPEED empty slot never answers" note in PROTOKOLLER.md. It is most likely wrong: the answer arrives on the short handle.
   - `IsBatteryEvent`'s `b[0]==0x10` branch is dead code on Windows.
   - The `CallT` match on `r[0]==0x10 && r[2]==0x8F` can never fire on the long handle.
   - Confidence: medium-high (LGSTrayBattery opens both handles; openlogi notes collections are separate on Windows).
2. **Direct HID++ devices are never read.**
   - `Logitech.Poll` also matches wired-mode USB devices (C08D, C095, C09B …) and BT-classic devices on FF00/0002, but polls only indices 1..6. They need **0xFF**.
   - BLE devices on **FF43/0202** (MX Master 3/3S/4, Lift, MX Keys S …) are not matched at all.
   - BT replies may carry index 0x00, which `CallT`'s `r[1]==dev` check rejects.
3. **0x1000 while charging shows 0%.** The kernel says capacity is 0 in every state except discharging. We set `Percent = r[4]` → "0% şarjda". Fix:
   - status 3 → 100
   - status 1/2/4 with r[4]==0 → unknown (-1)
4. **0x1F20 in the receiver path uses the Li-ion curve.** The kernel 1F20 curve tops out at 4030 mV, so a full 1F20 device reads ~85% and 3700 mV reads ~11% instead of ~57%. Use the kernel 1F20 table (§2.2), or the model curve when known.
5. **The 0x1001 curve (`HidUtil.LiIon`) differs from kernel/Solaar** below 70%: ours 3866/3822/3787/3760/3735/3695/3600/3500, kernel 3859/3811/3778/3751/3717/3671/3646/3537. Effect: a few % low; a small error.
6. **LogitechHeadsets interface filter excludes the G535.** HeadsetControl talks HID++ to the G535 on usage page **0x000C** usage 0x0001, interface 3. Our filter accepts only FF43/FF00. Medium confidence (the Windows TLC was not checked).
7. **LogitechHeadsets has no 0x1001 fallback, and the offline check is incomplete.** If a model's battery feature is 0x1001 (unknown for G533/G Pro), it is silently skipped. HeadsetControl also treats `mV < curve minimum` as unavailable; we show 0%. The kernel's 1F20 flags value 0x0F (unknown) is not handled.
8. **Corsair Void parse:**
   - `Connected = [3]==177 || [3]==16`. 16 = wired; the kernel reports no battery then.
   - `[4]==0` (battery unavailable) with [3]==177 is not treated as unknown, so it can show 0%.
   - Fix: battery only when `[3]==177 && [4]!=0`.
9. **Virtuoso reply match is loose.** We accept any `b[0]==0x01`. We should also check `b[2]==0x02` (GET echo) and `b[1]==0x01` (from headset).
   - Status 0x10 value 3 (charged) is not mapped to Full.
   - Wired PIDs 0A62/0A3D (target 0x08) and the other FF42 "HEADSET DONGLE" PIDs are missing.
10. **PROTOKOLLER.md says** Bragi V2 needs a "wake handshake" so it was not added. The handshake is GET-only (firmware 0x13, PID 0x12), no software mode. It is addable read-only.
11. **detect.ps1:**
    - G Pro X 2 (0AF7) is marked `desteklenmiyor`. A documented read-only protocol now exists (§3).
    - 0AFB/0AFC are named "G Pro X" (HeadsetControl names them PRO X2 variants of the HID++ protocol). Name only.
12. Minor: `LogitechHeadsets` filters `OutLen >= 20`. For BLE/FF43 that is fine. For a 000C collection on the G535, OutLen might be 20 only if report 0x11 belongs to it. Verify on a real device.

---

## 8. Not possible / no source

- Logitech **G435** (046D:0ACB): no battery read known. A teardown says it needs bootloader mode. Over BT, Windows may show it.
- **ASTRO A50 X** (Centurion per a HeadsetControl comment): no PID or frames found.
- **ASTRO A50 Gen 3, A20 (old), A30, G321, G335/G535 variants other than 0AC4**: no source.
- **Logitech G930** (0A1F): only an opaque magic SetFeature sequence. Not clearly read-only. Skip.
- Logitech **receiver PIDs after C54D**: none found in kernel or Solaar as of 2026-12. The code does not filter by PID anyway.
- **Corsair HS55 Wireless, HS65 Wireless, HS75 XB, Virtuoso RGB Wireless SE (MAX done), HS80 RGB Wireless mapping to dongle PID**: no confirmed source. OpenLinkHub "HEADSET DONGLE" PIDs are only inferred.
- **Corsair Slipstream V2** (2B1B, 2B42): needs an unexplained "login" command (`1B 01`). Not clearly read-only. Skip.
- **Corsair Sabre V2 Pro dongles** (2B2A/2B34/2B35): own handler, not examined.
- **Corsair NXP devices on Windows**: protocol known (ckb-next), but the Windows collection and report framing are unverified.
- **Corsair Bragi mice/keyboards in hardware mode**: battery GET not confirmed to work without software mode. Needs a real-device test with GET only.

---

## Sources

- HeadsetControl (Sapd/HeadsetControl, master): `lib/devices/logitech_*.hpp`, `protocols/hidpp_protocol.hpp`, `protocols/logitech_calibrations.hpp`, `protocols/logitech_centurion_protocol.hpp`, `logitech_gpro_x2_lightspeed.hpp`, `logitech_g522_lightspeed.hpp`, `logitech_gpro_x3_lightspeed.hpp`, `logitech_astro_a20x.hpp`, `logitech_astro_a50.hpp`, `logitech_astro_a50_gen4.hpp`, `logitech_g930.hpp`, `corsair_device.hpp`, `corsair_void_rich.hpp`, `corsair_virtuoso_xt.hpp`, `corsair_void_v2w.hpp` — https://github.com/Sapd/HeadsetControl ; PR #478 (G PRO X 2, merged 2026-03-03) https://github.com/Sapd/HeadsetControl/pull/478
- Linux kernel: `drivers/hid/hid-logitech-hidpp.c`, `hid-logitech-dj.c`, `hid-ids.h`, `hid-corsair-void.c` — https://github.com/torvalds/linux/tree/master/drivers/hid
- Kernel patch "hid-logitech-headset" (PRO X 2): https://lwn.net/Articles/1093805/
- Solaar: `lib/logitech_receiver/base.py`, `base_usb.py`, `hidpp10.py`, `hidpp10_constants.py`, `hidpp20.py`, `hidpp20_constants.py`, `common.py`, `receiver.py`, `centurion.py`, `descriptors.py`; `lib/hidapi/udev_impl.py` — https://github.com/pwr-Solaar/Solaar
- LGSTrayBattery (Windows): `LGSTrayHID/HidppDevices.cs`, `Features/Battery1001.cs`, `HidApi/HidDeviceInfoHelpers.cs` — https://github.com/andyvorld/LGSTrayBattery
- openlogi `crates/openlogi-hid/src/transport.rs` (Windows usage-page table) — https://github.com/aprilnea/openlogi
- OpenLinkHub: `src/devices/devices.go`, `slipstream/slipstream.go`, `slipstreamV2/slipstreamV2.go`, `headsetdongle/headsetdongle.go`, `voidV2dongle/voidV2dongle.go`, `voidV2W/voidV2W.go`, `voidelitedongle/voidelitedongle.go` — https://github.com/jurkovic-nikola/OpenLinkHub
- ckb-next: `src/daemon/bragi_proto.h`, `bragi_common.c`, `device_bragi.c`, `device.c`, `nxp_proto.h`, `usb.h`, `usb.c`, `structures.h` — https://github.com/ckb-next/ckb-next
- G435 dongle teardown: https://dev.to/endes/usb-hid-down-the-rabbit-hole-logitech-g435-dongle-33if
- usb.ids: http://www.linux-usb.org/usb.ids
