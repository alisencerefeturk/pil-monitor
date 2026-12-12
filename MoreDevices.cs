// PilMonitor — additional battery readers added from public protocol documentation.
// Every query here is a read-only "get" command (or a passive read); nothing changes a device setting.
// Sources (protocol facts, re-implemented; no code copied): Linux hid-playstation / hid-nintendo /
// hid-logitech-hidpp / hid-corsair-void, SDL, Microsoft XInput docs, HeadsetControl docs,
// openrazer, rivalcfg. Details and caveats: docs/PROTOKOLLER.md. Readers marked UNTESTED were not
// verified on real hardware yet.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace PilMonitor
{
    static class HidUtil
    {
        // Interface number from a device path ("...&mi_03#..."), -1 if none.
        public static int Iface(HidInfo h)
        {
            string p = h.Path.ToLowerInvariant();
            int i = p.IndexOf("&mi_");
            if (i < 0 || i + 6 > p.Length) return -1;
            int v;
            return int.TryParse(p.Substring(i + 4, 2), System.Globalization.NumberStyles.HexNumber, null, out v) ? v : -1;
        }

        public static DeviceStatus New(string key, string name, string kind, string icon)
        {
            var st = new DeviceStatus();
            st.Key = key; st.Name = name; st.Kind = kind; st.Icon = icon ?? ""; st.Updated = DateTime.Now;
            return st;
        }

        // Li-ion voltage curve (mV -> %): key points of the Linux kernel's HID++ 0x1001 table (hidpp20_map_battery_capacity).
        static readonly int[,] LiIon = { { 4186, 100 }, { 4067, 90 }, { 3989, 80 }, { 3922, 70 }, { 3859, 60 }, { 3811, 50 }, { 3778, 40 }, { 3751, 30 }, { 3717, 20 }, { 3671, 10 }, { 3646, 5 }, { 3579, 2 }, { 3537, 1 }, { 3500, 0 } };

        // HID++ 0x1F20 ADC_MEASUREMENT curve (kernel hidpp20_map_adc_measurement_1f20_capacity): entry i = 100 - i %.
        static readonly int[] Adc1F20 = {
            4030, 4024, 4018, 4011, 4003, 3994, 3985, 3975, 3963, 3951, 3937, 3922, 3907, 3893, 3880, 3868, 3857, 3846, 3837, 3828,
            3820, 3812, 3805, 3798, 3791, 3785, 3779, 3773, 3768, 3762, 3757, 3752, 3747, 3742, 3738, 3733, 3729, 3724, 3720, 3716,
            3712, 3708, 3704, 3700, 3696, 3692, 3688, 3685, 3681, 3677, 3674, 3670, 3667, 3663, 3660, 3657, 3653, 3650, 3646, 3643,
            3640, 3637, 3633, 3630, 3627, 3624, 3620, 3617, 3614, 3611, 3608, 3604, 3601, 3598, 3595, 3592, 3589, 3585, 3582, 3579,
            3576, 3573, 3569, 3566, 3563, 3560, 3556, 3553, 3550, 3546, 3543, 3539, 3536, 3532, 3529, 3525, 3499, 3466, 3433, 3399 };

        public static int AdcToPct(int mv)
        {
            for (int i = 0; i < Adc1F20.Length; i++) if (mv >= Adc1F20[i]) return 100 - i;
            return 0;
        }

        public static int VoltToPct(int mv, int[,] table)
        {
            if (table == null) table = LiIon;
            int n = table.GetLength(0);
            if (mv >= table[0, 0]) return table[0, 1];
            for (int i = 1; i < n; i++)
            {
                if (mv >= table[i, 0])
                {
                    double t = (double)(mv - table[i, 0]) / (table[i - 1, 0] - table[i, 0]);
                    return (int)Math.Round(table[i, 1] + t * (table[i - 1, 1] - table[i, 1]));
                }
            }
            return table[n - 1, 1];
        }

        public static bool In(ushort v, params ushort[] list) { return Array.IndexOf(list, v) >= 0; }

        // Two identical controllers must not share a key: the second gets "#2", and so on.
        public static string UniqueKey(List<DeviceStatus> list, string key)
        {
            if (!list.Any(d => d.Key == key)) return key;
            for (int n = 2; ; n++) if (!list.Any(d => d.Key == key + "#" + n)) return key + "#" + n;
        }
    }

    // ------------------------------------------------------------------ Xbox (XInput)
    // Xbox controllers on the Xbox Wireless Adapter (and some others). Coarse levels only.
    public static class XInputPads
    {
        [StructLayout(LayoutKind.Sequential)]
        struct XINPUT_BATTERY_INFORMATION { public byte BatteryType; public byte BatteryLevel; }
        [DllImport("xinput1_4.dll")]
        static extern int XInputGetBatteryInformation(int userIndex, byte devType, out XINPUT_BATTERY_INFORMATION info);

        public static void Poll(List<DeviceStatus> outList)
        {
            for (int i = 0; i < 4; i++)
            {
                for (byte type = 0; type <= 1; type++) // 0 gamepad, 1 headset
                {
                    try
                    {
                        XINPUT_BATTERY_INFORMATION b;
                        if (XInputGetBatteryInformation(i, type, out b) != 0) continue;
                        // 0 disconnected, 1 wired (no battery info), 2 alkaline, 3 NiMH, 0xFF unknown
                        if (b.BatteryType == 0 || b.BatteryType == 1 || b.BatteryType == 0xFF) continue;
                        var st = HidUtil.New("xi:" + i + ":" + type, type == 0 ? "Xbox kumandası" : "Xbox kulaklığı", type == 0 ? "pad" : "headset", "");
                        if (i > 0) st.Name += " " + (i + 1);
                        int[] mid = { 10, 40, 70, 100 };   // Microsoft's mapping (GameInput, Game Bar)
                        st.Percent = mid[Math.Min((int)b.BatteryLevel, 3)];
                        st.Connected = true; st.ChargeKnown = false;
                        st.Rechargeable = b.BatteryType == 3;
                        st.Detail = "yaklaşık (Xbox yalnız 4 seviye bildirir)";
                        outList.Add(st);
                    }
                    catch (DllNotFoundException) { return; }
                    catch { }
                }
            }
        }
    }

    // ------------------------------------------------------------------ DualShock 4
    public static class DualShock4
    {
        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x054C && HidUtil.In(x.Pid, 0x05C4, 0x09CC, 0x0BA0) && x.UsagePage == 0x01 && x.Usage == 0x05))
            {
                try
                {
                    var st = HidUtil.New(HidUtil.UniqueKey(outList, "ds4:" + hi.Pid.ToString("X4")), "DualShock 4", "pad", "");
                    bool bt = hi.InLen > 64, adapter = hi.Pid == 0x0BA0;
                    using (var c = new HidConn(hi))
                    {
                        byte want = bt ? (byte)0x11 : (byte)0x01;
                        int idx = bt ? 32 : 30;
                        // Bluetooth 0x11: bit 7 of [1] says the report carries input data.
                        Func<byte[], bool> isState = b => b.Length > idx + 1 && b[0] == want && (!bt || (b[1] & 0x80) != 0);
                        var r = c.Request(null, isState, 600);
                        if (r == null && bt)
                        {
                            // Bluetooth starts in the reduced report; reading feature 0x05 switches to the full report (as Steam/SDL do).
                            var f = new byte[Math.Max(hi.FeatLen, 64)]; f[0] = 0x05;
                            Hid.HidD_GetFeature(c.Handle, f, hi.FeatLen);
                            r = c.Request(null, isState, 800);
                        }
                        if (r == null) continue;
                        if (hi.Pid == 0x0BA0 && (r[31] & 0x04) != 0) continue; // dongle without a controller
                        int s = r[idx]; int lvl = s & 0x0F; bool cable = (s & 0x10) != 0;
                        st.Connected = true;
                        if (!cable) st.Percent = lvl >= 10 ? 100 : lvl * 10 + 5;
                        else if (lvl < 10) { st.Percent = lvl * 10 + 5; st.Charging = true; }
                        else if (lvl == 10) { st.Percent = 100; st.Charging = true; }
                        else if (lvl == 11) { st.Percent = 100; st.Full = true; }
                        else st.Detail = "pil durumu bilinmiyor";
                        string link = adapter ? "kablosuz adaptör" : bt ? "" : "USB";
                        if (link.Length > 0) st.Detail = st.Detail.Length > 0 ? st.Detail + ", " + link : link;
                    }
                    outList.Add(st);
                }
                catch { }
            }
        }
    }

    // ------------------------------------------------------------------ Nintendo Switch Pro / Joy-Con (passive)
    // Battery is only in the full report 0x30/0x21; getting it would need a subcommand (a write), so we
    // only read it when another program (Steam, BetterJoy) has already switched the controller to 0x30.
    public static class SwitchPads
    {
        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x057E && HidUtil.In(x.Pid, 0x2009, 0x2006, 0x2007, 0x200E) && x.UsagePage == 0x01))
            {
                try
                {
                    byte[] r;
                    using (var c = new HidConn(hi)) r = c.Request(null, b => b.Length > 3 && (b[0] == 0x30 || b[0] == 0x21), 300);
                    if (r == null) continue;
                    string name = hi.Pid == 0x2009 ? "Switch Pro Controller" : hi.Pid == 0x2006 ? "Joy-Con (L)" : hi.Pid == 0x2007 ? "Joy-Con (R)" : "Joy-Con";
                    var st = HidUtil.New(HidUtil.UniqueKey(outList, "nx:" + hi.Pid.ToString("X4")), name, "pad", "");
                    int b2 = r[2]; int lvl = (b2 >> 4) & 0x0E; bool charging = (b2 & 0x10) != 0;
                    st.Percent = lvl >= 8 ? 100 : lvl == 6 ? 75 : lvl == 4 ? 50 : lvl == 2 ? 25 : 5;
                    st.Full = charging && lvl >= 8; st.Charging = charging && !st.Full; st.Connected = true;
                    st.Detail = "yaklaşık (5 seviye)";
                    outList.Add(st);
                }
                catch { }
            }
        }
    }

    // ------------------------------------------------------------------ SteelSeries headsets (other than Nova 7 Gen 2)
    // UNTESTED. Offsets are raw Windows buffers (byte 0 = report ID). Sources: HeadsetControl, Linux-Arctis-Manager,
    // Linux hid-steelseries-arctis.c (see docs/arastirma/steelseries-hyperx.md). Only the "get" commands below are sent.
    public static class SteelSeriesHeadsets
    {
        enum Mode { NovaPct, NovaLevel, Arctis7Plus, Nova5, NovaPro, Arctis1, Arctis7, Arctis9, ProWireless }
        class Model { public ushort[] Pids; public string Name; public Mode M; public Model(string n, Mode m, params ushort[] p) { Name = n; M = m; Pids = p; } }

        static readonly Model[] Models = {
            new Model("Arctis Nova 7", Mode.NovaPct, 0x22A1, 0x22A9, 0x22A5, 0x22A7, 0x2298, 0x2258, 0x229E, 0x22AD, 0x22AB),
            new Model("Arctis Nova 7", Mode.NovaLevel, 0x2202, 0x2206, 0x220A, 0x223A, 0x227A, 0x22A4),
            new Model("Arctis Nova 4", Mode.NovaLevel, 0x12F2, 0x12F6),
            new Model("Arctis 7+", Mode.Arctis7Plus, 0x220E, 0x2212, 0x2216, 0x2236),
            new Model("Arctis Nova 5", Mode.Nova5, 0x2232, 0x2253, 0x2264),
            new Model("Arctis Nova 3 Wireless", Mode.Nova5, 0x2269, 0x226D),
            new Model("Arctis Nova Pro Wireless", Mode.NovaPro, 0x12E0, 0x12E5, 0x225D),
            new Model("Arctis 1 / 7X / 7P Wireless", Mode.Arctis1, 0x12B3, 0x12B6, 0x12D7, 0x12D5, 0x12D0, 0x12D2),
            new Model("Arctis 7", Mode.Arctis7, 0x1260, 0x12AD),
            new Model("Arctis 9", Mode.Arctis9, 0x12C2, 0x12C4),
            new Model("Arctis Pro Wireless", Mode.ProWireless, 0x1290),
        };

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var m in Models)
                foreach (var pid in m.Pids)
                {
                    var cands = hids.Where(x => x.Vid == 0x1038 && x.Pid == pid).ToList();
                    if (cands.Count == 0) continue;
                    HidInfo hi = Pick(cands, m.M);
                    var st = HidUtil.New("ss:" + pid.ToString("X4"), m.Name, "headset", m.Name.Contains("Nova 7") ? "arctis-nova7" : "");
                    // A known headset whose interface is missing is still listed, so the user sees it was found.
                    if (hi == null) { st.Detail = "tanındı, pil arayüzü bulunamadı"; outList.Add(st); break; }
                    try { using (var c = new HidConn(hi)) Read(c, m.M, st); } catch { }
                    if (!st.Connected && st.Detail.Length == 0) st.Detail = "kulaklık kapalı";
                    outList.Add(st);
                    break;
                }
        }

        static HidInfo Pick(List<HidInfo> c, Mode m)
        {
            switch (m)
            {
                case Mode.NovaPro: return c.FirstOrDefault(x => HidUtil.Iface(x) == 4 && x.UsagePage >= 0xFF00 && x.OutLen >= 2);
                // Arctis 1 / 7: the interface has several collections; only FF43:0202 answers (HeadsetControl PR #616).
                case Mode.Arctis1: return c.FirstOrDefault(x => HidUtil.Iface(x) == 3 && x.UsagePage == 0xFF43 && x.Usage == 0x0202 && x.OutLen >= 2);
                case Mode.Arctis7: return c.FirstOrDefault(x => HidUtil.Iface(x) == 5 && x.UsagePage == 0xFF43 && x.Usage == 0x0202 && x.OutLen >= 2);
                case Mode.Arctis9: return c.Where(x => x.UsagePage >= 0xFF00 && x.OutLen >= 2).OrderBy(x => HidUtil.Iface(x) == 0 ? 0 : 1).ThenBy(x => HidUtil.Iface(x)).FirstOrDefault();
                case Mode.ProWireless: return c.FirstOrDefault(x => HidUtil.Iface(x) == 0 && x.UsagePage == 0xFF00 && x.OutLen >= 2);
                default: return c.FirstOrDefault(x => x.UsagePage == 0xFFC0 && x.OutLen >= 2);
            }
        }

        static void Read(HidConn c, Mode m, DeviceStatus st)
        {
            byte[] r;
            switch (m)
            {
                case Mode.NovaPct: // [2]=3 connected, [3]=%, [4]: 1 charging, 2 plugged in and full, 3 on battery
                    r = c.Request(new byte[] { 0x00, 0xB0 }, b => b.Length > 4 && b[1] == 0xB0, 800);
                    if (r == null) return;
                    st.Connected = r[2] == 0x03;
                    if (st.Connected) { if (r[3] <= 100) st.Percent = r[3]; st.Charging = r[4] == 0x01; st.Full = r[4] == 0x02; }
                    return;
                case Mode.NovaLevel: // [3]=level 0..4, [4]: 0 off, 1 charging, 2 plugged in and full, 3 on battery
                    r = c.Request(new byte[] { 0x00, 0xB0 }, b => b.Length > 4 && b[1] == 0xB0, 800);
                    if (r == null) return;
                    st.Connected = r[4] != 0x00;
                    if (st.Connected) { st.Percent = Math.Min(r[3], (byte)4) * 25; st.Charging = r[4] == 0x01; st.Full = r[4] == 0x02; st.Detail = "yaklaşık (5 seviye)"; }
                    return;
                case Mode.Arctis7Plus: // [2]=3 connected, [3]=level 0..4, [4] as above
                    r = c.Request(new byte[] { 0x00, 0xB0 }, b => b.Length > 4 && b[1] == 0xB0, 800);
                    if (r == null) return;
                    st.Connected = r[2] == 0x03;
                    if (st.Connected) { st.Percent = Math.Min(r[3], (byte)4) * 25; st.Charging = r[4] == 0x01; st.Full = r[4] == 0x02; st.Detail = "yaklaşık (5 seviye)"; }
                    return;
                case Mode.Nova5: // [2]=3 connected, [4]=%, [5]: 1 charging, 2 plugged in and full
                    r = c.Request(new byte[] { 0x00, 0xB0 }, b => b.Length > 5 && b[1] == 0xB0, 800);
                    if (r == null) return;
                    st.Connected = r[2] == 0x03;
                    if (st.Connected) { if (r[4] <= 100) st.Percent = r[4]; st.Charging = r[5] == 0x01; st.Full = r[5] == 0x02; }
                    return;
                case Mode.NovaPro: // write 06 B0: [6]=0..8, [15]: 1 offline, 2 charging, 4 charged, 8 on battery
                    r = c.Request(new byte[] { 0x06, 0xB0 }, b => b.Length > 15 && b[0] == 0x06 && b[1] == 0xB0, 800);
                    if (r == null) return;
                    st.Connected = r[15] != 0x01;
                    if (st.Connected) { st.Percent = (int)Math.Round(Math.Min(r[6], (byte)8) * 12.5); st.Charging = r[15] == 0x02; st.Full = r[15] == 0x04; }
                    return;
                case Mode.Arctis1: // write 06 12: [2]=1 offline / 3 connected, [3]=%
                    r = c.Request(new byte[] { 0x06, 0x12 }, b => b.Length > 3 && b[0] == 0x06 && b[1] == 0x12, 800);
                    if (r == null) return;
                    st.Connected = r[2] != 0x01; st.ChargeKnown = false;
                    if (st.Connected && r[3] <= 100) st.Percent = r[3];
                    return;
                case Mode.Arctis7: // write 06 14: [2]=3 connected; then 06 18: [2]=%
                    r = c.Request(new byte[] { 0x06, 0x14 }, b => b.Length > 2 && b[0] == 0x06 && b[1] == 0x14, 800);
                    if (r != null && r[2] != 0x03) return;   // headset off (no answer at all: older firmware, try the battery query)
                    r = c.Request(new byte[] { 0x06, 0x18 }, b => b.Length > 2 && b[0] == 0x06 && b[1] == 0x18, 800);
                    if (r == null) return;
                    st.ChargeKnown = false;
                    if (r[2] <= 100) { st.Percent = r[2]; st.Connected = true; }
                    return;
                case Mode.Arctis9: // write 00 20: the reply does not echo 0x20. [1]=AA [2]=01 online, [4]=raw 0x64..0x9A, [5]=1 charging
                    r = c.Request(new byte[] { 0x00, 0x20 }, b => b.Length > 5 && (b[1] == 0xAA || b[1] == 0x55 || b[1] == 0x03), 800);
                    if (r == null || r[1] != 0xAA || r[2] != 0x01) return;
                    int raw = r[4];
                    if (raw < 0x64 || raw > 0x9A) return;
                    st.Connected = true; st.Percent = (raw - 0x64) * 100 / (0x9A - 0x64); st.Charging = r[5] == 0x01;
                    return;
                case Mode.ProWireless: // unnumbered, no echo: 00 41 AA -> [1] 04 online / 02 offline; 00 40 AA -> [1] level 0..4
                    // Never send 09 AA or 90 AA here: both save to the headset's memory.
                    r = c.Request(new byte[] { 0x00, 0x41, 0xAA }, b => b.Length > 1, 800);
                    if (r == null || r[1] != 0x04) return;
                    r = c.Request(new byte[] { 0x00, 0x40, 0xAA }, b => b.Length > 1, 800);
                    if (r == null || r[1] > 4) return;
                    st.Connected = true; st.Percent = r[1] * 25; st.ChargeKnown = false; st.Detail = "yaklaşık (5 seviye)";
                    return;
            }
        }
    }

    // ------------------------------------------------------------------ HyperX headsets
    // UNTESTED. Cloud II Wireless (HP) and Cloud Alpha Wireless.
    public static class HyperX
    {
        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            // Cloud II Wireless (HP): usage FF90:0303, report 06
            foreach (var hi in hids.Where(x => x.Vid == 0x03F0 && HidUtil.In(x.Pid, 0x0696, 0x018B) && x.UsagePage == 0xFF90 && x.OutLen >= 4))
            {
                var st = HidUtil.New("hx:" + hi.Pid.ToString("X4"), "HyperX Cloud II Wireless", "headset", "");
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        var r = c.Request(new byte[] { 0x06, 0xFF, 0xBB, 0x02 }, b => b.Length > 7 && b[0] == 0x06 && b[1] == 0xFF && b[2] == 0xBB && b[3] == 0x02, 800);
                        if (r != null && r[7] <= 100) { st.Percent = r[7]; st.Connected = true; }
                        Thread.Sleep(100);
                        var q = c.Request(new byte[] { 0x06, 0xFF, 0xBB, 0x03 }, b => b.Length > 4 && b[0] == 0x06 && b[1] == 0xFF && b[2] == 0xBB && b[3] == 0x03, 800);
                        if (q != null) st.Charging = q[4] == 0x01;
                    }
                }
                catch { }
                if (!st.Connected) st.Detail = "kulaklık kapalı";
                outList.Add(st);
                break;
            }
            // Cloud Alpha Wireless: report 21
            foreach (var hi in hids.Where(x => x.Vid == 0x03F0 && x.Pid == 0x098D && x.UsagePage >= 0xFF00 && x.OutLen >= 3))
            {
                var st = HidUtil.New("hx:098D", "HyperX Cloud Alpha Wireless", "headset", "");
                bool answered = false;
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        var on = c.Request(new byte[] { 0x21, 0xBB, 0x03 }, b => b.Length > 3 && b[0] == 0x21 && b[1] == 0xBB && b[2] == 0x03, 800);
                        if (on == null) continue; // not the right collection
                        answered = true;
                        if (on[3] == 0x01) { st.Detail = "kulaklık kapalı"; }
                        else
                        {
                            var p = c.Request(new byte[] { 0x21, 0xBB, 0x0B }, b => b.Length > 3 && b[0] == 0x21 && b[1] == 0xBB && b[2] == 0x0B, 800);
                            var ch = c.Request(new byte[] { 0x21, 0xBB, 0x0C }, b => b.Length > 3 && b[0] == 0x21 && b[1] == 0xBB && b[2] == 0x0C, 800);
                            st.Connected = true;
                            if (p != null && p[3] <= 100) st.Percent = p[3];
                            if (ch != null) st.Charging = ch[3] == 0x01;
                        }
                    }
                }
                catch { }
                if (answered) { outList.Add(st); break; }
            }
        }
    }

    // ------------------------------------------------------------------ Logitech G headsets (own dongle, HID++ 2.0 at index 0xFF)
    // UNTESTED. Feature 0x1F20 ADC_MEASUREMENT (voltage) or 0x1004 UNIFIED_BATTERY.
    public static class LogitechHeadsets
    {
        static readonly int[,] G533 = { { 4200, 100 }, { 3850, 50 }, { 3790, 30 }, { 3750, 20 }, { 3680, 5 }, { 3330, 0 } };
        static readonly int[,] G535 = { { 4175, 100 }, { 3817, 50 }, { 3766, 30 }, { 3730, 20 }, { 3664, 5 }, { 3310, 0 } };
        static readonly int[,] G633 = { { 4100, 100 }, { 3950, 80 }, { 3850, 60 }, { 3750, 40 }, { 3650, 20 }, { 3500, 10 }, { 3300, 5 }, { 3150, 0 } };
        static readonly int[,] GPro = { { 4150, 100 }, { 3830, 50 }, { 3780, 30 }, { 3740, 20 }, { 3670, 5 }, { 3320, 0 } };

        static string Name(ushort pid)
        {
            switch (pid)
            {
                case 0x0A66: return "Logitech G533";
                case 0x0AC4: return "Logitech G535";
                case 0x0A5C: case 0x0A89: return "Logitech G633/G635";
                case 0x0A5B: case 0x0A87: return "Logitech G933/G935";
                case 0x0AB5: case 0x0AFE: case 0x0B1F: return "Logitech G733";
                case 0x0AA7: case 0x0AAA: case 0x0ABA: case 0x0AFB: case 0x0AFC: return "Logitech G Pro X";
            }
            return null;
        }

        static int[,] Curve(ushort pid)
        {
            if (pid == 0x0A66) return G533;
            if (pid == 0x0AC4) return G535;
            if (HidUtil.In(pid, 0x0AA7, 0x0AAA, 0x0ABA, 0x0AFB, 0x0AFC)) return GPro;
            return G633;
        }

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x046D && Name(x.Pid) != null && x.OutLen >= 20 && (x.UsagePage == 0xFF43 || x.UsagePage == 0xFF00)))
            {
                if (outList.Any(d => d.Key == "logihs:" + hi.Pid.ToString("X4"))) continue;
                try
                {
                    var st = HidUtil.New("logihs:" + hi.Pid.ToString("X4"), Name(hi.Pid), "headset", "");
                    using (var c = new HidConn(hi))
                    {
                        int adc = Logitech.FeatureIndexRaw(c, 0xFF, 0x1F20);
                        if (adc < 0) continue; // no answer on this collection
                        if (adc > 0)
                        {
                            var r = Logitech.Call(c, 0xFF, (byte)adc, 0);
                            if (r == null || r[2] != adc) { st.Detail = "kulaklık kapalı"; outList.Add(st); continue; }
                            int mv = (r[4] << 8) | r[5]; int fl = r[6];
                            if (mv == 0) { st.Detail = "kulaklık kapalı"; outList.Add(st); continue; }
                            st.Connected = true;
                            st.Percent = HidUtil.VoltToPct(mv, Curve(hi.Pid));
                            st.Charging = fl == 0x03; st.Full = fl == 0x07;
                        }
                        else
                        {
                            int ub = Logitech.FeatureIndexRaw(c, 0xFF, 0x1004);
                            if (ub <= 0) continue;
                            var r = Logitech.Call(c, 0xFF, (byte)ub, 1);
                            if (r == null || r[2] != ub) { st.Detail = "kulaklık kapalı"; outList.Add(st); continue; }
                            st.Connected = true;
                            if (r[4] <= 100) st.Percent = r[4];
                            st.Charging = r[6] == 1 || r[6] == 2; st.Full = r[6] == 3;
                        }
                    }
                    outList.Add(st);
                }
                catch { }
            }
        }
    }

    // ------------------------------------------------------------------ Corsair headsets
    // UNTESTED. Void family (report C9 64 -> input 0x64) and Virtuoso XT/SE (report 02, property GET).
    public static class CorsairHeadsets
    {
        static readonly ushort[] VoidPids = { 0x0A0C, 0x0A2B, 0x1B23, 0x1B25, 0x1B27, 0x0A14, 0x0A16, 0x0A1A, 0x0A51, 0x0A55, 0x0A75, 0x0A38, 0x0A4F };

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x1B1C && VoidPids.Contains(x.Pid) && x.UsagePage == 0xFFC5 && x.OutLen >= 2))
            {
                var st = HidUtil.New("cor:" + hi.Pid.ToString("X4"), hi.Pid == 0x0A38 || hi.Pid == 0x0A4F ? "Corsair HS70 Wireless" : "Corsair Void Wireless", "headset", "");
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        var r = c.Request(new byte[] { 0xC9, 0x64 }, b => b.Length > 4 && b[0] == 0x64, 800);
                        if (r != null)
                        {
                            // [3]: 177 wireless and connected, 16 on the cable (no battery data then). [4]: 0 = no battery data.
                            int conn = r[3], status = r[4];
                            st.Connected = conn == 177 || conn == 16;
                            if (conn == 16) { st.Charging = true; st.Detail = "kabloda (pil bilgisi yok)"; }
                            else if (st.Connected && status == 0) st.Detail = "pil bilgisi yok";
                            else if (st.Connected)
                            {
                                st.Charging = status == 5; st.Full = status == 4;
                                // While charging the reported capacity is unreliable (reads high).
                                if (!st.Charging) st.Percent = Math.Min(r[2] & 0x7F, 100);
                                else st.Detail = "şarjda (yüzde güvenilir değil)";
                            }
                        }
                    }
                }
                catch { }
                if (!st.Connected && st.Detail.Length == 0) st.Detail = "kulaklık kapalı";
                outList.Add(st);
                break;
            }
            foreach (var hi in hids.Where(x => x.Vid == 0x1B1C && (x.Pid == 0x0A64 || x.Pid == 0x0A3E) && x.UsagePage == 0xFF42 && x.OutLen >= 5))
            {
                var st = HidUtil.New("cor:" + hi.Pid.ToString("X4"), hi.Pid == 0x0A64 ? "Corsair Virtuoso XT" : "Corsair Virtuoso SE", "headset", "");
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        // Reply 01 <01 = from headset> 02 <status> v0 v1: only GET (02) of properties 0F/10 is ever sent.
                        Func<byte[], bool> ok = b => b.Length > 5 && b[0] == 0x01 && b[1] == 0x01 && b[2] == 0x02;
                        var r = c.Request(new byte[] { 0x02, 0x09, 0x02, 0x0F, 0x00 }, ok, 800);
                        if (r != null && r[3] == 0x00)
                        {
                            int v = r[4] | (r[5] << 8);
                            if (v > 0 && v <= 1000) { st.Percent = v / 10; st.Connected = true; }
                        }
                        if (st.Connected)
                        {
                            var q = c.Request(new byte[] { 0x02, 0x09, 0x02, 0x10, 0x00 }, ok, 800);
                            // 1 charging, 2 discharging, 3 charged
                            if (q != null && q[3] == 0x00) { st.Charging = q[4] == 0x01; st.Full = q[4] == 0x03; }
                        }
                    }
                }
                catch { }
                if (!st.Connected) st.Detail = "kulaklık kapalı";
                outList.Add(st);
                break;
            }
        }
    }

    // ------------------------------------------------------------------ Razer mice / keyboards
    // UNTESTED. 90-byte feature report (91 with report ID 0): class 0x07, id 0x80 battery (0..255), 0x84 charging.
    public static class Razer
    {
        // Wait: ms between SetFeature and GetFeature (openrazer: 400 for Orochi V2). AA: replaceable battery, no charging query.
        class Model
        {
            public ushort Pid; public string Name; public byte Tx; public string Kind; public bool Wired; public int Wait; public bool AA;
            public Model(ushort p, string n, byte t, string k, bool w, int wait = 60, bool aa = false) { Pid = p; Name = n; Tx = t; Kind = k; Wired = w; Wait = wait; AA = aa; }
        }

        static readonly Model[] Models = {
            new Model(0x007A, "Razer Viper Ultimate", 0xFF, "mouse", true), new Model(0x007B, "Razer Viper Ultimate", 0xFF, "mouse", false),
            new Model(0x0083, "Razer Basilisk X HyperSpeed", 0xFF, "mouse", false, 60, true),
            new Model(0x007C, "Razer DeathAdder V2 Pro", 0x3F, "mouse", true), new Model(0x007D, "Razer DeathAdder V2 Pro", 0x3F, "mouse", false),
            new Model(0x0072, "Razer Mamba Wireless", 0x3F, "mouse", false), new Model(0x0073, "Razer Mamba Wireless", 0x3F, "mouse", true),
            new Model(0x00B6, "Razer DeathAdder V3 Pro", 0x1F, "mouse", true), new Model(0x00B7, "Razer DeathAdder V3 Pro", 0x1F, "mouse", false),
            new Model(0x00C2, "Razer DeathAdder V3 Pro", 0x1F, "mouse", true), new Model(0x00C3, "Razer DeathAdder V3 Pro", 0x1F, "mouse", false),
            new Model(0x00C4, "Razer DeathAdder V3 HyperSpeed", 0x1F, "mouse", true), new Model(0x00C5, "Razer DeathAdder V3 HyperSpeed", 0x1F, "mouse", false),
            new Model(0x00AA, "Razer Basilisk V3 Pro", 0x1F, "mouse", true), new Model(0x00AB, "Razer Basilisk V3 Pro", 0x1F, "mouse", false),
            new Model(0x00B9, "Razer Basilisk V3 X HyperSpeed", 0x1F, "mouse", false, 60, true),
            new Model(0x00A5, "Razer Viper V2 Pro", 0x1F, "mouse", true), new Model(0x00A6, "Razer Viper V2 Pro", 0x1F, "mouse", false),
            new Model(0x00C0, "Razer Viper V3 Pro", 0x1F, "mouse", true), new Model(0x00C1, "Razer Viper V3 Pro", 0x1F, "mouse", false),
            new Model(0x008F, "Razer Naga Pro", 0x1F, "mouse", true), new Model(0x0090, "Razer Naga Pro", 0x1F, "mouse", false),
            new Model(0x00A7, "Razer Naga V2 Pro", 0x1F, "mouse", true), new Model(0x00A8, "Razer Naga V2 Pro", 0x1F, "mouse", false),
            new Model(0x00AF, "Razer Cobra Pro", 0x1F, "mouse", true), new Model(0x00B0, "Razer Cobra Pro", 0x1F, "mouse", false),
            new Model(0x0086, "Razer Basilisk Ultimate", 0x1F, "mouse", true), new Model(0x0088, "Razer Basilisk Ultimate", 0x1F, "mouse", false),
            new Model(0x0080, "Razer Pro Click", 0x1F, "mouse", true), new Model(0x0077, "Razer Pro Click", 0x1F, "mouse", false),
            new Model(0x0094, "Razer Orochi V2", 0x1F, "mouse", false, 400, true),
            new Model(0x00B3, "Razer HyperPolling", 0x1F, "mouse", false),
            new Model(0x0258, "Razer BlackWidow V3 Mini HyperSpeed", 0x1F, "keyboard", true), new Model(0x0271, "Razer BlackWidow V3 Mini HyperSpeed", 0x9F, "keyboard", false),
            new Model(0x0292, "Razer DeathStalker V2 Pro", 0x1F, "keyboard", true), new Model(0x0290, "Razer DeathStalker V2 Pro", 0x9F, "keyboard", false),
            new Model(0x0298, "Razer DeathStalker V2 Pro TKL", 0x1F, "keyboard", true), new Model(0x0296, "Razer DeathStalker V2 Pro TKL", 0x9F, "keyboard", false),
            new Model(0x02B9, "Razer BlackWidow V4 Mini HyperSpeed", 0x1F, "keyboard", true), new Model(0x02BA, "Razer BlackWidow V4 Mini HyperSpeed", 0x9F, "keyboard", false),
            new Model(0x02D7, "Razer BlackWidow V4 TKL HyperSpeed", 0x1F, "keyboard", true), new Model(0x02D5, "Razer BlackWidow V4 TKL HyperSpeed", 0x9F, "keyboard", false),
            new Model(0x02D4, "Razer BlackWidow V4 Low-profile TKL HyperSpeed", 0x1F, "keyboard", true), new Model(0x02D2, "Razer BlackWidow V4 Low-profile TKL HyperSpeed", 0x9F, "keyboard", false),
            new Model(0x02CD, "Razer Joro", 0x1F, "keyboard", false),
            new Model(0x025A, "Razer BlackWidow V3 Pro", 0x3F, "keyboard", true), new Model(0x025C, "Razer BlackWidow V3 Pro", 0x9F, "keyboard", false),
        };

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var m in Models)
            {
                var cands = hids.Where(x => x.Vid == 0x1532 && x.Pid == m.Pid && x.FeatLen >= 91).ToList();
                if (cands.Count == 0) continue;
                string key = "rz:" + m.Name;
                if (outList.Any(d => d.Key == key && d.Connected)) continue; // wired + dongle both present
                var st = HidUtil.New(key, m.Name, m.Kind, "");
                foreach (var hi in cands)
                {
                    int bat = Query(hi, m.Tx, 0x80, m.Wait);
                    if (bat == -2) { st.Detail = "uykuda / kapalı"; continue; }
                    if (bat < 0) continue;
                    st.Connected = true; st.Percent = Math.Min(100, (bat * 100 + 127) / 255);
                    if (m.AA) { st.Rechargeable = false; st.ChargeKnown = false; break; }
                    int ch = Query(hi, m.Tx, 0x84, m.Wait);
                    st.Charging = ch > 0 || (m.Wired && ch < 0);
                    if (ch < 0 && !m.Wired) st.ChargeKnown = false;
                    break;
                }
                outList.RemoveAll(d => d.Key == key && !d.Connected);
                if (st.Connected || st.Detail.Length > 0) outList.Add(st);
            }
        }

        // Returns arg[1] (0..255), -1 on no/invalid answer, -2 when the device reports timeout (asleep/off).
        static int Query(HidInfo hi, byte tx, byte cmd, int wait)
        {
            var h = Hid.CreateFile(hi.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid) { h.Dispose(); h = Hid.CreateFile(hi.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); }
            using (h)
            {
                if (h.IsInvalid) return -1;
                for (int attempt = 0; attempt < 5; attempt++)
                {
                    var req = new byte[91];
                    req[2] = tx; req[6] = 0x02; req[7] = 0x07; req[8] = cmd;
                    byte crc = 0; for (int i = 3; i <= 88; i++) crc ^= req[i];
                    req[89] = crc;
                    if (!Hid.HidD_SetFeature(h, req, 91)) return -1;
                    Thread.Sleep(wait);
                    var resp = new byte[91];
                    // Status 00 = "new, not processed yet": read again a little later before sending anew.
                    byte status = 0;
                    for (int read = 0; read < 3; read++)
                    {
                        if (!Hid.HidD_GetFeature(h, resp, 91)) return -1;
                        status = resp[1];
                        if (status != 0x00) break;
                        Thread.Sleep(Math.Max(50, wait / 2));
                    }
                    if (status == 0x01 || status == 0x00) { Thread.Sleep(100); continue; } // busy / still not processed
                    if (status == 0x04) return -2;                                         // timeout: asleep
                    if (status != 0x02) return -1;
                    if (resp[7] != 0x07 || resp[8] != cmd) return -1;
                    return resp[10];
                }
                return -1;
            }
        }
    }

    // ------------------------------------------------------------------ SteelSeries wireless mice
    // UNTESTED. Interface MI_03. Aerox/Prime: 0xD2 via dongle (0x92 wired) -> [2]: bit7 charging, ((b&0x7F)-1)*5 %.
    // Rival 3 Wireless: AA 01 -> [1] %, [3] != 0 charging.
    public static class SteelSeriesMice
    {
        class Model { public ushort Pid; public string Name; public int Kind; public Model(ushort p, string n, int k) { Pid = p; Name = n; Kind = k; } }
        // Kind: 1 Aerox/Prime wireless (dongle), 2 Aerox/Prime wired, 3 Rival 3 Wireless
        static readonly Model[] Models = {
            new Model(0x1838, "SteelSeries Aerox 3 Wireless", 1), new Model(0x183A, "SteelSeries Aerox 3 Wireless", 2),
            new Model(0x1878, "SteelSeries Aerox 3 Wireless", 1), new Model(0x187A, "SteelSeries Aerox 3 Wireless", 2),
            new Model(0x1852, "SteelSeries Aerox 5 Wireless", 1), new Model(0x1854, "SteelSeries Aerox 5 Wireless", 2),
            new Model(0x185C, "SteelSeries Aerox 5 Wireless", 1), new Model(0x185E, "SteelSeries Aerox 5 Wireless", 2),
            new Model(0x1860, "SteelSeries Aerox 5 Wireless", 1), new Model(0x1862, "SteelSeries Aerox 5 Wireless", 2),
            new Model(0x1858, "SteelSeries Aerox 9 Wireless", 1), new Model(0x185A, "SteelSeries Aerox 9 Wireless", 2),
            new Model(0x1874, "SteelSeries Aerox 9 Wireless", 1), new Model(0x1876, "SteelSeries Aerox 9 Wireless", 2),
            new Model(0x1840, "SteelSeries Prime Wireless", 1), new Model(0x1842, "SteelSeries Prime Wireless", 2),
            new Model(0x1848, "SteelSeries Prime Mini Wireless", 1), new Model(0x184A, "SteelSeries Prime Mini Wireless", 2),
            new Model(0x1830, "SteelSeries Rival 3 Wireless", 3), new Model(0x1872, "SteelSeries Rival 3 Wireless", 3),
        };

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var m in Models)
            {
                var hi = hids.FirstOrDefault(x => x.Vid == 0x1038 && x.Pid == m.Pid && HidUtil.Iface(x) == 3 && x.OutLen >= 2);
                if (hi == null) continue;
                string key = "ssm:" + m.Name;
                if (outList.Any(d => d.Key == key)) continue;
                var st = HidUtil.New(key, m.Name, "mouse", "");
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        if (m.Kind == 3)
                        {
                            var r = c.Request(new byte[] { 0x00, 0xAA, 0x01 }, b => b.Length > 3 && b[1] <= 100, 300);
                            if (r != null) { st.Percent = r[1]; st.Charging = r[3] != 0; st.Connected = true; }
                        }
                        else
                        {
                            byte cmd = m.Kind == 1 ? (byte)0xD2 : (byte)0x92;
                            var r = c.Request(new byte[] { 0x00, cmd }, b => b.Length > 2, 300);
                            if (r != null)
                            {
                                int lvl = ((r[2] & 0x7F) - 1) * 5;
                                if (lvl >= 0 && lvl <= 100) { st.Percent = lvl; st.Charging = (r[2] & 0x80) != 0 || m.Kind == 2; st.Connected = true; }
                            }
                        }
                    }
                }
                catch { }
                if (st.Connected) outList.Add(st);
            }
        }
    }
}
