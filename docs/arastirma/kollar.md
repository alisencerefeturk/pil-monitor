# Game controllers — battery research for PilMonitor (2026-12-12)

Scope: game controllers, all brands. Target: Windows 10/11, C# 5 / .NET Framework 4, raw HID (`ReadFile`, `HidD_GetFeature`), XInput, WinRT, Windows Bluetooth battery property.

**Offset convention (whole file):** offsets are for the **raw Windows HID buffer**: byte `[0]` = report ID (`0x00` for devices with unnumbered reports). hidapi on Windows uses the same layout, so SDL `data[n]` offsets carry over 1:1. Linux `hid-*` drivers also get the report ID in `data[0]` for numbered reports. Offsets taken from **struct definitions** that start after the report ID were shifted by +1 here; each case says so.

**Rule check legend (AGENTS.md: read/query commands only, no mode changes):**
- PASSIVE: read input reports only, nothing sent.
- QUERY: a get/read-only command (feature GET or output "get" command) that does not change any setting or mode.
- MODE: changes the report mode or format (even through a GET), so **not allowed** under the current rule. Noted when Steam or SDL usually does it anyway.
- WRITE-SETUP: needs a setup or handshake write. Not allowed.

Confidence: **high** = matches 2+ independent source implementations; **medium** = one solid implementation (usually SDL); **low** = inference or a single user report. "Unverified" = nobody here tested it on real hardware.

Sources were downloaded and read as source code (2026-12-12):
- SDL `main`: `src/joystick/hidapi/SDL_hidapi_{ps4,ps5,switch,switch2,xboxone,xbox360w,8bitdo,gamesir,flydigi,steam,steam_triton,steam_hori,luna,stadia}.c`, `steam/controller_structs.h`, `usb_ids.h`, `controller_list.h`, `windows/SDL_xinputjoystick.c`, `gdk/SDL_gameinputjoystick.cpp`; SDL `release-3.2.x`: `windows/SDL_windows_gaming_input.c` — https://github.com/libsdl-org/SDL
- Linux `drivers/hid/hid-playstation.c`, `hid-nintendo.c`, `hid-steam.c`, `hid-ids.h`, `drivers/input/joystick/xpad.c` — https://github.com/torvalds/linux
- xpadneo `hid-xpadneo/src/xpadneo/power.c` — https://github.com/atar-axis/xpadneo
- xone `transport/dongle.c`, `bus/protocol.c`, `driver/common.c` — https://github.com/medusalix/xone
- dekuNukem `bluetooth_hid_notes.md`, `bluetooth_hid_subcommands_notes.md`, `USB-HID-Notes.md` — https://github.com/dekuNukem/Nintendo_Switch_Reverse_Engineering
- XBatteryStatus `BleBattery.cs`, `XInputBattery.cs` — https://github.com/tommaier123/XBatteryStatus
- Razer Insider thread on the Wolverine V3 Pro and Windows battery APIs — https://insider.razer.com/razer-support-45/wolverine-v3-pro-always-reports-10-battery-to-windows-apis-90378
- Microsoft docs: IGameControllerBatteryInfo.TryGetBatteryReport, Gamepad.Gamepads ("initially empty"), BatteryReport — https://learn.microsoft.com/en-us/uwp/api/windows.gaming.input.igamecontrollerbatteryinfo.trygetbatteryreport , https://learn.microsoft.com/en-us/uwp/api/windows.devices.power.batteryreport
- Switchbrew "Switch 2: Pro Controller" — https://switchbrew.org/wiki/Switch_2:_Pro_Controller
- Microsoft Q&A on XInputGetBatteryInformation not working over Bluetooth — https://learn.microsoft.com/en-us/answers/questions/1643418/xinputgetbatteryinformation-api-does-not-operate-w

---

## 1. Device table

| Brand / model | Connection | VID:PID | How battery is read | Scale / charging | Sent to device | Conf. |
|---|---|---|---|---|---|---|
| Sony DualSense | USB | 054C:0CE6 | in report 0x01, `[53]` | low nibble 0–10 → `min(n*10+5,100)`; high nibble 0 discharging, 1 charging, 2 full, other = error | PASSIVE | high (verified in PilMonitor) |
| Sony DualSense | BT | 054C:0CE6 | in report 0x31, `[54]` | same | PASSIVE only when already in 0x31; otherwise feature 0x05 GET = **MODE** (see §7) | high |
| Sony DualSense Edge | USB/BT | 054C:0DF2 | same as DualSense (SDL/Linux treat it identically) | same | same | high |
| Sony Access Controller | USB/BT | 054C:0E5F | SDL classes it as a PS5 controller and parses it with the DualSense code (Sony VID → standard packet, `report_battery`). Layout not confirmed separately | as DualSense (unverified) | same as DualSense | low |
| Sony DualShock 4 v1 / v2 | USB | 054C:05C4 / 09CC | in report 0x01, `[30]` | low nibble level; bit4 (0x10) cable. No cable: `n<10 → n*10+5`, else 100. Cable: `<10` charging n*10+5; 10 → 100 charging; 11 → full; 14/15 → error/unknown | PASSIVE | high |
| Sony DualShock 4 v1 / v2 | BT | same | in report 0x11 (78 B), `[32]` (BT has 2 extra bytes: `[1]` bit 0x80 = "HID data present"). 0x12–0x19 also exist (SDL accepts 0x11–0x19) | same | PASSIVE only when already 0x11; reading feature 0x05 = **MODE** | high |
| Sony DS4 USB Wireless Adaptor | USB dongle | 054C:0BA0 | as DS4 USB; `[31] & 0x04` set = no controller connected | same | PASSIVE | high |
| Sony DS4 STRIKEPAD grip | USB | 054C:05C5 | no battery | — | — | — |
| Sony PS Portal | — | — | Not a PC controller (Remote Play device). Not applicable | — | — | — |
| Microsoft Xbox One / Series / Elite 1/2 / Adaptive | Xbox Wireless Adapter | adapter 045E:02E6 (old), 02FE (new), 02F9 (built-in, ASUS/Lenovo), 091E (built-in, Surface Book 2) | XInput `XInputGetBatteryInformation`. Source is the GIP status packet: 4 levels | type 2 alkaline / 3 NiMH; level 0–3. Microsoft GameInput doc mapping (used by SDL, Game Bar-like tools, XBatteryStatus): **10 / 40 / 70 / 100 %** | PASSIVE (API) | high |
| Xbox One S | BT classic | 045E:02E0 (rev1), 02FD (rev2) | (a) Windows BT battery property, if Windows fills it; (b) HID input report 0x04, `[1]` flags (see §3); (c) XInput battery is unreliable over BT | flags: bits0-1 level, bits2-3 power mode, bit4 charging, bit7 online | PASSIVE | (b) medium (xpadneo + SDL); Windows readability of 0x04 **unverified** |
| Xbox One S (BLE fw) / Series X|S / Elite 2 (BLE) / Adaptive (BLE) | BLE | 045E:0B20 / 0B13 / 0B22 / 0B21 | (a) GATT Battery Service 0x180F, char 0x2A19 (1 byte %); XBatteryStatus does exactly this on a Series X pad; (b) Windows BT battery property (users report Settings shows it); (c) HID report 0x04 as above | 0–100 (GATT); coarseness unknown | QUERY (GATT read) / PASSIVE | (a) medium, (b) low-medium |
| Xbox Elite 2 | BT classic | 045E:0B05 | as One S BT | | PASSIVE | medium |
| Xbox Adaptive | BT classic | 045E:0B0C | as One S BT | | | low |
| Xbox Elite 1 | USB / adapter | 045E:02E3 | XInput (adapter) | 4 levels | PASSIVE | high |
| Xbox (any) | USB cable | 045E:02D1, 02DD, 02EA, 0B00, 0B12, 0B0A… | XInput type = WIRED, no level. Windows creates a virtual HID 045E:**02FF** (`IG_00`) for GIP pads; SDL ignores it ("fake HID endpoint") | none | — | high |
| Xbox 360 wireless (receiver) | 2.4 GHz | 045E:0719 (+ clones 0291, 02A9) | XInput (on Windows this is XUSB, not HID; SDL's HID path uses a raw 0–255 byte, not reachable for us) | 4 levels | PASSIVE | high |
| Nintendo Switch Pro | BT | 057E:2009 | full report 0x30 / 0x31 / 0x21, `[2]` high nibble | `(b & 0xE0) >> 4` = 0,2,4,6,8 → 0/25/50/75/100 (SDL: `level/8*100`); bit4 (0x10) charging; charging && 8 → full; low nibble bit0 = USB/grip powered | PASSIVE only if Steam/BetterJoy already set 0x30. Default BT mode is 0x3F (no battery). Alternatives in §4 | high |
| Nintendo Switch Pro | USB | 057E:2009 | same, but USB needs the `80 02`/`80 03`/`80 02`/`80 04` handshake first (WRITE-SETUP). Readable only if Steam did it | same | PASSIVE only | high |
| Joy-Con L / R | BT | 057E:2006 / 2007 | same as Pro | same | same | high |
| Joy-Con Charging Grip | USB | 057E:200E (2 interfaces, one per Joy-Con) | same, needs USB handshake | same | WRITE-SETUP | high |
| Nintendo NSO SNES/N64/Genesis | BT | 057E:2017 / 2019 / 201E | same protocol family, battery not checked | — | — | low |
| Switch 2 Pro Controller | USB / BLE | 057E:2069 | **not possible**: USB needs an init sequence on a *bulk* endpoint (libusb/WinUSB, not HID); BLE uses a proprietary pairing/GATT layer. SDL's Switch 2 driver has no battery parsing at all | — | WRITE-SETUP | high (that it isn't possible) |
| Joy-Con 2 L / R / pair, NSO GameCube (Switch 2) | BLE / USB | 057E:2067 / 2066 / 2068, 2073 | same: not possible | — | — | high |
| 8BitDo SF30 Pro / SN30 Pro (D-input) | USB / BT | 2DC8:6000 / 6100, 6001 / 6101 | after feature 0x06 GET ("ENABLE_SDL_REPORTID"): enhanced report 0x04 (USB) / 0x01 (BT), `[14]` | bits0-6 = %, 0–100; bit7 charging; 100 → full | **MODE** (the GET switches report ID/format) | medium |
| 8BitDo Pro 2 (D-input) | USB / BT | 2DC8:6003 / 6006 | same | same | MODE | medium |
| 8BitDo Pro 3 (D-input) | BT | 2DC8:6009 | same | same | MODE | medium |
| 8BitDo Ultimate 2 Wireless | 2.4G / BT | 2DC8:6012 / 6011 | firmware v1.03+ (reports ≥34 B) by default: `[14]` as above | same | PASSIVE (SDL sends nothing extra) | medium |
| 8BitDo Ultimate 3 | BT / 2.4G | 2DC8:202F | default reports, `[14]`; SDL also reads feature 0x30 (capabilities/serial) | same | PASSIVE (+ optional QUERY) | low-medium |
| 8BitDo Ultimate 2C | wired / 2.4G / BT | 2DC8:301D / 301C / 301B | no battery in the report | — | — | medium |
| 8BitDo (Xbox/XInput mode) | 2.4G / wired | 2DC8:3106, 3109, 310A, 310B, 200F, 2000, 201E, 200A, 2002 | only XInput. Third-party XUSB dongles usually report type WIRED (no level) | — | — | low (unverified) |
| 8BitDo (Switch mode) | BT / USB | shows up as **057E:2009** | Switch rules apply (needs 0x30). SDL: low nibble of `[2]` is always 0 on 8BitDo | 5 levels | as Switch | medium |
| Flydigi Apex 5 / Vader 5 Pro / Apex 6 ("V2", enhanced interface) | 2.4G dongle / wired | 37D7:2501, 2401, 2502 | output command GET_INFO `[03] 5A A5 01 02 00` (2401/2502 use unnumbered reports → `[00] 5A A5 01 02 00`); 32-byte reply. After dropping the report ID: `[0]=5A [1]=A5 [2]=01`, battery at `[11]` → **Windows raw buffer `[12]`** when a report ID is present (`[12]`, or `[11]` if the 0x5A magic is at `[0]`; check the magic) | high nibble 0 discharging / 1 charging / 2 full; low nibble ×20 % (Apex 6: ×10 %) | QUERY (no ACQUIRE needed: SDL gets the GET_INFO reply before acquiring). The enhanced interface only exists when "enhanced mode" is enabled in Flydigi Space Station | medium |
| Flydigi older (Vader 2/3/4 Pro, Apex 2-4; "V1") | dongle | 04B4:2412 | SDL V1 path has no battery parsing | — | — | low |
| Flydigi (XInput mode) | — | 37D7:2501 (xpad 360 type) | XInput only | — | — | low |
| GameSir G7 SE / T4 Kaleid | wired | 3537:1010 / 1004 | no battery (wired) | — | — | high |
| GameSir G7 Pro, G7 Pro 8K, Tarantula 8K, Nova Lite, Nova 2 Lite, Supernova dongle | 2.4G / BT | 3537:109C, 10B8, 103C, 1040, 100F, 103E | **no public battery protocol** (SDL GameSir driver reports none) | — | — | medium |
| GameSir Cyclone 2 | — | PID not found in SDL/xpad | — | — | — | — |
| Nacon Revolution 5 Pro (PS5 mode) | dongle / wired | 3285:0D18 / 0D19 | feature 0x03 GET (48 B, `[2]==0x28`); if `[20] & 0x01`, the "alternate" PS5 report carries battery at packet offset 29 → **raw buffer `[30]`** in report 0x01 | DualSense-style nibbles; level 0x0C = "not reporting" | QUERY (feature GET) | low-medium |
| Nacon Revolution 5 Pro (PS4 mode), other Nacon PS4 | dongle / wired | 3285:0D16 / 0D17; 146B:0D01, 0D02, 0D08, 0D10, 0D13 | SDL turns battery off for non-Sony PS4 pads (`report_battery` only for Sony VID) | — | — | medium |
| Razer Wolverine V2 Pro (PS5) / Raiju V3 Pro | dongle / wired | 1532:100C / 100B; 1026 / 1024 | SDL: no battery (no capability response) | — | — | medium |
| Razer Wolverine V3 Pro (Xbox) | dongle / wired | SDL 1532:0A3F; xpad 0A57 wired, 0A59 dongle | GIP status always reports level 0 → XInput/WGI/GameInput show 10 % or "wired". Real level only via a driver IOCTL → **not possible** | — | — | medium (Razer Insider analysis) |
| Turtle Beach Recon / REACT-R | wired | 10F5:7005, 7008, 7009, 7013 | wired, no battery | — | — | high |
| Turtle Beach Stealth Ultra | dongle / wired | 10F5:7073 (xpad: wired/XboxOne type) | GIP → XInput 4 levels if anything; unverified | — | — | low |
| PowerA MOGA XP-Ultra | — | 20D6:890B | GIP/XInput if anything; unverified | — | — | low |
| Thrustmaster eSwap X Pro / Hori fight pads | wired | 044F:D00E, 0F0D:… | wired, no battery | — | — | high |
| Hori Wireless HORIPAD for Steam | dongle / BT | 0F0D:01AB / 0196 | input report (USB header `0x07`, BT `0x00`), `[24]` | low nibble ×10 %; bit4 charging | PASSIVE | medium |
| Hori Wireless Switch Pad | BT | 0F0D:00F6 | Switch protocol (needs 0x30) | 5 levels | as Switch | low |
| Valve Steam Controller (2015) | wireless dongle | 28DE:1142, interfaces MI_01–MI_04 (one per pad) | unnumbered vendor report (raw `[0]=0x00`): `[1]=01 [2]=00 [3]=type`. Type **0x04** = status: mV le16 at `[13..14]`, level 0–100 % at **`[15]`** (Linux `data[12..14]` +1) | 0–100, no charge flag (AA batteries) | PASSIVE (sent periodically per Linux; frequency and Windows behaviour unverified) | medium |
| Valve Steam Controller (2015) | wired / BLE | 28DE:1102 / 1105, 1106 | wired: no battery; BLE format not checked | — | — | low |
| Valve Steam Controller (2026, "Triton/Ibex") | USB / BLE / dongles | 28DE:1302, 1303, 1304 (Proteus), 1305 (Nereid) | report **0x43** (15 B): `[1]` charge state (0 reset, 1 discharging, 2 charging, 3 src-validate, 4 done), `[2]` level 0–100, `[3..4]` battery mV, then system/input V, current, temp | 0–100 + state | PASSIVE | medium (SDL + Linux agree) |
| Steam Deck | built-in | 28DE:1205 | out of scope (not wireless) | — | — | — |
| Google Stadia (BT mode) | BLE | 18D1:9400 | no battery in HID (SDL). Maybe the Windows BT battery property or GATT 0x180F; unverified | — | — | low |
| Amazon Luna (bonus) | BT | 1949:0419 | report 0x04, `[1]` = 0–255 → `round(v/255*100)` | no charge flag | PASSIVE | medium |
| Backbone | — | 358A:… | skipped (phone controller) | — | — | — |

Count: about 55 PID/mode rows. **New readable candidates** beyond what PilMonitor already has: Xbox BT/BLE (GATT or HID 0x04), 8BitDo Ultimate 2 / Ultimate 3 (passive), Flydigi V2 (query), Steam Controller 2015 dongle and 2026 (passive), Hori Steam pad (passive), Luna (passive), Switch BT via subcommand query (§4), DualSense Access (low).

---

## 2. Sony (DualSense / DualShock 4)

Report layouts (Linux `hid-playstation.c` structs + SDL `PS4StatePacket_t` / `PS5StatePacket_t`):
- **DS4 common block** (32 B, starts after the report ID on USB, after report ID + 2 bytes on BT): x, y, rx, ry, buttons[3], z, rz, timestamp(2), temperature, gyro(6), accel(6), reserved(5), **status[0] at +29**, status[1] at +30 (dongle: bit2 = no controller). → USB `[30]`, BT `[32]`, dongle "connected" bit `[31] & 0x04` (SDL uses exactly `data[31] & 0x04`). PilMonitor's offsets are **correct**.
- **DualSense**: status byte at struct offset 52 → USB `[53]`, BT (0x31 + 1 sequence byte) `[54]`. Correct (and verified). Byte 53/55 = connect state (0x08 USB, 0x01 headphones), not needed.
- DS4 scale (Linux comment): no cable 0–10 ×10 %; cable 0–10 ×10 %, 11 = full, 14 = voltage/temperature error, 15 = charge error. Linux and SDL use the midpoint `n*10+5` ("matches official platform behavior").
- DualSense charging nibble: 0 discharging, 1 charging, 2 full, 0xA voltage/temperature out of range (not charging), 0xB temperature error, 0xF charge error.
- BT simple mode: DS4/DualSense start in report 0x01 (10 B, no battery). Linux reads feature 0x05 (calibration) to get full reports; SDL reads 0x09 (serial) / 0x20 (firmware), noting "This will also enable enhanced reports over Bluetooth". **SDL deliberately stays in simple mode on BT unless the application uses enhanced features** (hint `auto`): "Connected over Bluetooth, using simple reports (DirectInput enabled)". In SDL's WGI driver: "Initializing the gamepad interface will switch Bluetooth PS4 controllers into enhanced mode, breaking DirectInput". → Switching is a mode change with a user-visible side effect; see Bugs §7.1.
- Third-party PS4-layout pads (Razer Raiju, Nacon): SDL reports battery only for Sony VID. Third-party PS5-layout pads answer feature 0x03 (capabilities) with an "alternate" report; battery at packet offset 29.

## 3. Microsoft Xbox

- **Xbox Wireless Adapter / USB**: GIP. Battery comes from the GIP "status" packet: `status & 0x03` level, `(status >> 2) & 0x03` type (xone: `GIP_BATT_LEVEL GENMASK(1,0)`, `GIP_BATT_TYPE GENMASK(3,2)`; types none/standard(AA)/kit(Play&Charge)/unknown). Windows exposes it through XInput (and WGI/GameInput, which mirror the same 4 levels; see the Razer analysis). Desktop apps can't reach GIP directly (the HID node 045E:02FF is synthetic).
- **XInput percent mapping**: SDL `SDL_xinputjoystick.c` and XBatteryStatus both use **EMPTY 10, LOW 40, MEDIUM 70, FULL 100** (SDL cites Microsoft's GameInput `GetBatteryState` doc). PilMonitor uses 5/25/55/85.
- **Bluetooth (classic and BLE firmware)**: the HID descriptor has a battery-strength usage (Generic Device Controls 0x06 / 0x20) in **input report 0x04**; SDL reads `data[1]` of report 0x04, xpadneo decodes the same byte: bit7 online, bit4 charging, bits2-3 power mode (0 USB, 1 battery, 2 Play&Charge kit), bits0-1 level 0–3. SDL maps the level to 10/40/70/100 and treats mode 0 as "charging/USB".
  - **Windows caveat (unverified)**: SDL rejects *all* `\\?\HID#` Xbox paths on Windows ("Windows provides a fake HID endpoint for XGIP controllers"), so nobody here confirmed that `ReadFile` on a BT Xbox HID collection delivers report 0x04 through `xinputhid.sys`. Must be tested.
  - **GATT Battery Service (BLE firmware pads)**: XBatteryStatus enumerates paired BLE devices with Appearance subcategory *Gamepad*, opens service `0000180f-…`, characteristic `00002a19-…`, `ReadValueAsync()` → 1 byte %. Tested by its author on an Xbox Series X controller. Strictly read-only. PilMonitor already references `Windows.Devices.winmd`, so this is feasible in C# 5 (async via `AsTask().Wait()`).
  - Windows Settings shows a percentage for BT Xbox pads (users report 100 % in Settings vs 10 % in Game Bar / Steam on the same pad, Win11 25H2), so PilMonitor's existing WMI DEVPKEY reader may already pick it up. Check first.
  - XInput battery over BT: Microsoft Q&A report says `XInputGetBatteryInformation` "does not operate" over BT (no details). PilMonitor already prefers the Windows property and drops XInput entries for BT Xbox pads.

## 4. Nintendo Switch (1st gen)

- Standard input report (0x21 / 0x30 / 0x31): `[1]` timer, `[2]` high nibble battery (8 full, 6 medium, 4 low, 2 critical, 0 empty; LSB = charging), low nibble connection info. PilMonitor's decoding is **correct**. SDL: `level = (b & 0xE0) >> 4; percent = round(level/8*100)`; charging && level 8 → "charged".
- Default after BT connect: 0x3F simple HID report, **no battery**. Getting 0x30 needs subcommand 0x03 (*Set input report mode*) = MODE, not allowed. Steam Input and BetterJoy do it, so passive reading works while those run.
- **Read-only alternatives (QUERY, BT only):** every subcommand reply is input report **0x21**, whose `[2]` has the battery nibble.
  - Output report 0x01: `[0]=01 [1]=packet counter (0–F) [2..9]=neutral rumble 00 01 40 40 00 01 40 40 [10]=subcommand`.
  - Subcommand **0x00** "Get Only Controller State": "Does nothing actually, but can be used to get Controller state" → reply ACK 0x80 0x00 plus battery in `[2]`. Most harmless.
  - Subcommand **0x50** "Get regulated voltage": reply ACK 0xD0 0x50 + LE uint16 (1320–1680, ×2.5 = mV, 3300–4200 mV): finer than 5 levels. Table: 0x0528–059F critical, 05A0–05DF low, 05E0–0617 medium, 0618–0690 full.
  - Subcommand **0x02** "Request device info" (SDL and Linux send it on connect): firmware version and type; read-only.
  - These are *writes of an output report*, but semantically read-only queries. They don't fit "passive"; under AGENTS.md ("yalnız okuma/sorgu komutları") they qualify as queries. The owner should decide. Risk: interleaving with Steam/BetterJoy's packet counter (harmless; the controller doesn't validate it strictly — low confidence).
- **Feature report 0x02** "Get last subcommand reply" (dekuNukem): returns the latest 0x21 report, i.e. the battery at the time of the last subcommand anyone sent. Stale if nobody sends subcommands; not checked on Windows. Low value.
- **USB** (Pro, Charging Grip): nothing flows until the `80 02` handshake (+ `80 04` "force USB, no timeout") = WRITE-SETUP. Not allowed; readable only if Steam did it.
- 8BitDo pads in Switch mode enumerate as 057E:2009.

## 5. Nintendo Switch 2 — not possible

057E:2069 Pro 2, 2066/2067/2068 Joy-Con 2, 2073 NSO GameCube. Switchbrew: commands go "over the USB bulk out endpoint" on interface 1, and an init sequence (`03 91 00 0D 00 08 00 00 01 00` + console MAC) is "required to start receiving input". SDL needs libusb for USB. BLE uses a proprietary pairing (crypto) layer. SDL's `SDL_hidapi_switch2.c` contains **no battery parsing**. → Not possible with HID-only, read-only access.

## 6. Windows.Gaming.Input / GameInput feasibility

- **Compiles and runs from .NET 4 csc (C# 5)**: tested here (2026-12-12) with `/r:Windows.Gaming.winmd /r:Windows.Devices.winmd /r:Windows.Foundation.winmd /r:Windows.System.winmd` + `System.Runtime.dll` + `System.Runtime.InteropServices.WindowsRuntime.dll` (exactly PilMonitor's build style plus `Windows.Gaming.winmd` and `Windows.System.winmd` for `BatteryStatus`). `RawGameController.RawGameControllers`, `Gamepad.Gamepads` and `IGameControllerBatteryInfo.TryGetBatteryReport()` all bind. (Deneme kodu geçiciydi, depoda yok.)
- **Values not verified**: no controller was connected during the test (a DualSense is paired over BT but was off). Lists were 0 immediately and 0 after 3 s.
- Lists start **empty** and fill asynchronously (MS docs: "initially empty… After a short period this will return a complete list"). In a tray app, subscribe to `RawGameControllerAdded/Removed` and keep the WGI objects alive; don't create/poll once.
- Percent = `Remaining / FullCharge` (both nullable mWh); `Status` = `Windows.System.Power.BatteryStatus` (NotPresent / Discharging / Idle / Charging). SDL's old WGI driver did exactly this.
- **Xbox (GIP)**: WGI, GameInput and XInput all reflect the same GIP status → no more precision than XInput's 4 levels (Razer analysis; SDL maps GameInput to 10/40/70/100). Possible benefit: may report BT Xbox pads where XInput battery fails — **unverified**.
- **DualSense / DS4 / Switch / generic HID** via RawGameController: no evidence that WGI provides a battery report (expected `null`). **Unverified**.
- **Side effects**: SDL: initializing the WGI *Gamepad* interface switches **BT DualShock 4 pads into enhanced mode, breaking DirectInput**. Use `RawGameController` only, or accept the side effect. MS docs: Win32/desktop apps only receive *input* while focused; battery queries are probably unaffected (unverified).
- SDL **removed** its WGI and RawInput drivers ("functionally replaced by GameInput and are not enabled by default due to various limitations"). In SDL's GameInput driver, `GetBatteryState` is compiled out (`#if 0`). GameInput is a COM API (GameInput.dll redistributable), not callable through WinRT metadata. Not recommended.
- **Verdict**: WGI is feasible to compile, low value for Xbox (same 4 levels as XInput), unknown for others. A real-device test is cheap with the probe. For BT Xbox, GATT 0x180F (§3) or the existing Windows property is the better path.

## 7. Bugs / issues in the current code (`MoreDevices.cs`, `PilMonitor.cs`, `tools/detect.ps1`)

1. **BT feature-0x05 trick is a mode change with a side effect (DualShock4.Poll, DualSense.Poll)** — medium-high. Reading feature 0x05 on BT switches the pad from report 0x01 (which the HID descriptor maps as the gamepad, used by DirectInput/joy.cpl/older games) to vendor reports 0x11/0x31. Until the pad reconnects, DirectInput apps see no input. The code comment "(as Steam/SDL do)" is only half true: SDL keeps BT pads in simple mode unless the app uses enhanced features ("using simple reports (DirectInput enabled)"), and its WGI note calls this "breaking DirectInput". This conflicts with AGENTS.md's "mod değiştiren komut yok" (no mode-changing commands). Options: read only passively (battery shown only when Steam/a game already switched it, like Switch), or make the switch opt-in. Confidence: mechanism high (SDL comments, HID descriptor); practical DirectInput impact medium (not tested here).
2. **XInput percent mapping 5/25/55/85** (XInputPads) — low severity. Microsoft's GameInput mapping (SDL, XBatteryStatus) is 10/40/70/100. "FULL" shown as 85 % looks wrong to users and disagrees with Game Bar/Steam. Suggest 10/40/70/100.
3. **Key collisions** — medium. `"ds:"+PID`, `"ds4:"+PID`, `"nx:"+PID` → two identical controllers (two DualSense, two DS4, two Pro, or **Joy-Con Charging Grip 057E:200E, which exposes both Joy-Cons under one PID on two interfaces**) produce the same key; one overwrites or duplicates the other. (Merging DualSense USB+BT is intentional; add an instance suffix, e.g. the HID serial / BT address hash, without writing the address to disk.)
4. **DS4 USB Wireless Adaptor labelled "USB"** — low. `bt = InLen > 64` is false for 054C:0BA0, so a wireless pad on the dongle gets Detail "USB" (looks wired/charging).
5. **DS4 BT: `[1] & 0x80` ("HID data present") not checked** — low. SDL accepts 0x11 only when that bit is set; otherwise `[32]` may not be input data.
6. **Switch: "full" never set** — cosmetic. Charging (0x10) with level 8 = charged (SDL `SDL_POWERSTATE_CHARGED`).
7. **detect.ps1 Xbox PID list incomplete** — low. Missing: 02E0 (One S BT rev1), 02E3 (Elite 1), 0B0A / 0B0C / 0B21 (Adaptive USB/BT/BLE), adapters 02F9 and 091E (built-in), and 02FF (Windows' virtual XBOXGIP HID node, useful for detection). The present list is otherwise correct (all PIDs confirmed in SDL `controller_list.h`/`usb_ids.h`).
8. **DualSense filter lacks the Access Controller 054C:0E5F** — optional (low confidence on layout).
9. Offsets checked and **correct**: DS4 USB `[30]`, BT `[32]`, dongle `[31]&0x04`, level/cable decoding (identical to Linux); DualSense `[53]`/`[54]`; Switch `[2]` nibble decoding; XInput struct (2 bytes), type constants (0 disconnected, 1 wired, 2 alkaline, 3 NiMH, 0xFF unknown).

## 8. Not possible (read-only, HID/WinRT only)

- Switch 2 Pro / Joy-Con 2 / NSO GameCube (bulk-endpoint init or proprietary BLE).
- Switch Pro / Charging Grip **over USB** without Steam (handshake required).
- Switch Pro / Joy-Con over BT **passively** (needs mode change), unless subcommand queries are accepted (§4).
- Xbox pads on USB cable (no battery; XInput "wired").
- Precise % for Xbox pads on the Wireless Adapter (protocol only carries 4 levels).
- Razer Wolverine V3 Pro (GIP status always level 0; real value only via a driver IOCTL).
- GameSir G7 Pro / Tarantula / Nova / Supernova / Cyclone 2 (no public battery protocol).
- Third-party PS4-layout pads (Nacon, Razer Raiju PS4, Hori PS4): no trustworthy battery field (SDL disables it).
- Razer Wolverine V2 Pro / Raiju V3 Pro in PS5 mode (no capability response, no battery).
- 8BitDo SF30/SN30/Pro 2/Pro 3 in D-input mode **without** the mode-switching feature 0x06 GET.
- PS Portal, Backbone, Steam Deck (not applicable).

## 9. Open items to test on real hardware

1. DualSense BT: does the 0x05 switch break joy.cpl/DirectInput until reconnect? (decides bug 1)
2. Xbox BLE pad: (a) is the WMI battery property set; (b) GATT 0x180F/0x2A19 value and how fine-grained it is; (c) is HID report 0x04 readable through `xinputhid`.
3. WGI probe with Xbox pad (adapter + BT) and DualSense: `TryGetBatteryReport` values (null vs numbers).
4. Switch Pro BT: subcommand 0x00 / 0x50 reply and battery, if the owner accepts query-type output reports.
