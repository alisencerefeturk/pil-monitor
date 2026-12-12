// PilMonitor — kablosuz cihazların pil durumunu tek yerde gösteren tepsi uygulaması.
// Derleme: build.ps1 (.NET Framework 4.x csc, ek indirme gerektirmez).
// Kaynaklar (hepsi salt okuma sorgusu):
//   Logitech LIGHTSPEED  : HID++ 2.0, UNIFIED_BATTERY (0x1004) / BATTERY_STATUS (0x1000)
//   SteelSeries Arctis Nova 7 Gen 2 : HID rapor 00 B0 -> [2]=3 bağlı, [3]=%
//   DualSense (BT/USB)   : giriş raporu 0x31 (BT) / 0x01 (USB), durum baytı
//   AirPods              : Apple BLE yakınlık yayını (üretici 0x004C, tip 0x07)
//   Diğer BT cihazları   : Windows pil özelliği {104EA319-...} 2 (WMI)
//   Ek okuyucular (Xbox, DualShock 4, Switch, Razer, SteelSeries/HyperX/Logitech/Corsair kulaklıklar…): MoreDevices.cs
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using Windows.Devices.Bluetooth.Advertisement;

namespace PilMonitor
{
    // ------------------------------------------------------------------ model
    public class DeviceStatus
    {
        public string Key;
        public string Name;
        public int Percent = -1;        // -1 = bilinmiyor
        public bool Charging;
        public bool Connected;
        public string Detail = "";
        public DateTime Updated;
        public string Kind = "";        // mouse, headset, pad, earbuds, other
        public bool Full;               // şarj tamamlandı (kablo takılı, dolu)
        public bool Rechargeable = true;// false = değiştirilebilir pil (ör. AA)
        public bool ChargeKnown = true; // cihaz şarj durumunu bildiriyor mu
        public List<SubBattery> Parts = new List<SubBattery>(); // AirPods: sol/sağ/kutu
        public string Icon = "";        // modele özel simge (icons\<Icon>.svg), yoksa Kind
        public bool Remembered;         // şu an görünmüyor, son bilinen değer gösteriliyor
    }

    public class SubBattery
    {
        public string Label; public int Percent; public bool Charging;
        public SubBattery(string l, int p, bool c) { Label = l; Percent = p; Charging = c; }
    }

    // ------------------------------------------------------------------ HID
    public class HidInfo
    {
        public string Path;
        public ushort Vid, Pid, UsagePage, Usage;
        public int InLen, OutLen, FeatLen;
    }

    public static class Hid
    {
        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)]
        struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID; public ushort ProductID; public ushort VersionNumber; }
        [StructLayout(LayoutKind.Sequential)]
        struct HIDP_CAPS
        {
            public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort a, b, c, d, e, f, g, h, i, j;
        }

        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES a);
        [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr pp);
        [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr pp);
        [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr pp, out HIDP_CAPS caps);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int len);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, int len);
        [DllImport("setupapi.dll", SetLastError = true)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr en, IntPtr hwnd, int flags);
        [DllImport("setupapi.dll", SetLastError = true)] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr di, ref Guid g, int idx, ref SP_DEVICE_INTERFACE_DATA d);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA d, IntPtr detail, int size, out int req, IntPtr di);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sa, uint disp, uint flags, IntPtr tmpl);

        public static List<HidInfo> Enumerate()
        {
            var list = new List<HidInfo>();
            Guid g; HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12); // PRESENT | DEVICEINTERFACE
            if (set == IntPtr.Zero || set == new IntPtr(-1)) return list;
            try
            {
                for (int i = 0; ; i++)
                {
                    var d = new SP_DEVICE_INTERFACE_DATA(); d.cbSize = Marshal.SizeOf(d);
                    if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) break;
                    int req;
                    SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out req, IntPtr.Zero);
                    IntPtr buf = Marshal.AllocHGlobal(req);
                    try
                    {
                        Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                        if (!SetupDiGetDeviceInterfaceDetail(set, ref d, buf, req, out req, IntPtr.Zero)) continue;
                        string path = Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4));
                        var info = Describe(path);
                        if (info != null) list.Add(info);
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return list;
        }

        static HidInfo Describe(string path)
        {
            using (var h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (h.IsInvalid) return null;
                var a = new HIDD_ATTRIBUTES(); a.Size = Marshal.SizeOf(a);
                if (!HidD_GetAttributes(h, ref a)) return null;
                IntPtr pp; if (!HidD_GetPreparsedData(h, out pp)) return null;
                HIDP_CAPS c; HidP_GetCaps(pp, out c); HidD_FreePreparsedData(pp);
                var r = new HidInfo();
                r.Path = path; r.Vid = a.VendorID; r.Pid = a.ProductID;
                r.UsagePage = c.UsagePage; r.Usage = c.Usage;
                r.InLen = c.InputReportByteLength; r.OutLen = c.OutputReportByteLength; r.FeatLen = c.FeatureReportByteLength;
                return r;
            }
        }
    }

    // Açık bir HID bağlantısı: yaz, sonra koşula uyan yanıtı bekle.
    public class HidConn : IDisposable
    {
        SafeFileHandle h; FileStream fs; HidInfo info;
        Task<int> pending; byte[] pendingBuf;

        public HidConn(HidInfo i)
        {
            info = i;
            h = Hid.CreateFile(i.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (h.IsInvalid) throw new IOException("açılamadı");
            fs = new FileStream(h, FileAccess.ReadWrite, 1, true);
        }

        public SafeFileHandle Handle { get { return h; } }

        public void Write(byte[] data)
        {
            var o = new byte[Math.Max(info.OutLen, data.Length)];
            Array.Copy(data, o, data.Length);
            fs.WriteAsync(o, 0, o.Length).Wait(1000);
        }

        public byte[] Read(int timeoutMs)
        {
            if (pending == null)
            {
                pendingBuf = new byte[info.InLen];
                pending = fs.ReadAsync(pendingBuf, 0, pendingBuf.Length);
            }
            try { if (!pending.Wait(timeoutMs)) return null; }
            catch { pending = null; return null; }
            int n = pending.Result; var b = pendingBuf; pending = null;
            if (n <= 0) return null;
            if (n < b.Length) Array.Resize(ref b, n);
            return b;
        }

        public byte[] Request(byte[] send, Func<byte[], bool> match, int timeoutMs)
        {
            if (send != null) Write(send);
            var end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (true)
            {
                int left = (int)(end - DateTime.UtcNow).TotalMilliseconds;
                if (left <= 0) return null;
                var r = Read(left);
                if (r == null) return null;
                if (match(r)) return r;
            }
        }

        public void Dispose()
        {
            try { if (fs != null) fs.Dispose(); } catch { }
            try { if (h != null) h.Dispose(); } catch { }
        }
    }

    // ------------------------------------------------------------------ Logitech
    public static class Logitech
    {
        const byte SW = 0x0A;
        static Dictionary<string, string> nameCache = new Dictionary<string, string>();

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x046D && x.UsagePage == 0xFF00 && x.Usage == 0x02 && x.OutLen >= 20))
            {
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        for (byte dev = 1; dev <= 6; dev++) PollDevice(c, hi, dev, outList);
                    }
                }
                catch { }
            }
        }

        internal static byte[] Call(HidConn c, byte dev, byte feat, byte func, params byte[] args)
        {
            return CallT(c, 2000, dev, feat, func, args);
        }

        static byte[] CallT(HidConn c, int timeoutMs, byte dev, byte feat, byte func, params byte[] args)
        {
            var req = new byte[20]; req[0] = 0x11; req[1] = dev; req[2] = feat; req[3] = (byte)((func << 4) | SW);
            Array.Copy(args, 0, req, 4, Math.Min(args.Length, 16));
            return c.Request(req, r => r.Length >= 7 && (r[0] == 0x11 || r[0] == 0x10) && r[1] == dev &&
                ((r[2] == feat && r[3] == req[3]) || (r[2] == 0xFF && r[3] == feat && r[4] == req[3]) || (r[0] == 0x10 && r[2] == 0x8F)), timeoutMs);
        }

        // -1 = yanıt yok (yuva boş / cihaz uyuyor), 0 = özellik yok
        internal static int FeatureIndexRaw(HidConn c, byte dev, ushort id) { return FeatureIndexRaw(c, dev, id, 2000); }

        static int FeatureIndexRaw(HidConn c, byte dev, ushort id, int timeoutMs)
        {
            var r = CallT(c, timeoutMs, dev, 0x00, 0, (byte)(id >> 8), (byte)(id & 0xFF));
            if (r == null) return -1;
            if (r[2] != 0x00) return 0;
            return r[4];
        }

        static byte FeatureIndex(HidConn c, byte dev, ushort id)
        {
            int i = FeatureIndexRaw(c, dev, id);
            return i > 0 ? (byte)i : (byte)0;
        }

        // Boş yuvaları her seferinde beklememek için: yanıt veren yuvaları hatırla, hepsini 10 dk'da bir tara.
        static Dictionary<string, HashSet<byte>> known = new Dictionary<string, HashSet<byte>>();
        static DateTime lastFullScan = DateTime.MinValue;
        /// <summary>A device (re)connected to a receiver: look at every slot on the next poll.</summary>
        public static void ForceScan() { lastFullScan = DateTime.MinValue; }

        // Feature indexes whose notifications matter for the battery view, per receiver slot:
        // the battery feature and 0x1D4B WIRELESS_DEVICE_STATUS (sent when the device wakes / reconnects).
        static readonly HashSet<string> eventFeatures = new HashSet<string>();
        static void NoteEventFeature(HidInfo hi, byte dev, byte idx)
        {
            if (idx == 0) return;
            lock (eventFeatures) if (eventFeatures.Add(hi.Path + "|" + dev + "|" + idx)) TraceLog.Write("logi olay özelliği: yuva " + dev + " indeks 0x" + idx.ToString("X2"));
        }
        /// <summary>True for an unsolicited receiver report that can change what we show.</summary>
        public static bool IsBatteryEvent(string path, byte[] b)
        {
            if (b.Length < 4) return false;
            if (b[0] == 0x10) return b[2] == 0x40 || b[2] == 0x41;              // HID++ 1.0: device disconnected / connected
            if (b[0] != 0x11 || b[2] == 0xFF || (b[3] & 0x0F) != 0) return false; // not a notification (answers carry our software id)
            lock (eventFeatures) return eventFeatures.Contains(path + "|" + b[1] + "|" + b[2]);
        }
        static readonly Dictionary<string, byte> wdsCache = new Dictionary<string, byte>();

        static void PollDevice(HidConn c, HidInfo hi, byte dev, List<DeviceStatus> outList)
        {
            HashSet<byte> k;
            if (!known.TryGetValue(hi.Path, out k)) { k = new HashSet<byte>(); known[hi.Path] = k; }
            bool full = (DateTime.Now - lastFullScan).TotalMinutes > 10;
            if (dev == 6 && full) lastFullScan = DateTime.Now;
            if (!full && !k.Contains(dev)) return;

            // An empty slot on a LIGHTSPEED receiver does not answer at all, so probing unknown slots waits
            // less; a device that answers late is found on the next scan or by its "connected" event.
            int raw = FeatureIndexRaw(c, dev, 0x1004, k.Contains(dev) ? 2000 : 500);
            if (raw < 0) return;
            k.Add(dev);
            byte bat = (byte)raw;
            ushort feat = 0x1004;
            // Older devices: 0x1000 BATTERY_STATUS, 0x1001 BATTERY_VOLTAGE, 0x1F20 ADC_MEASUREMENT (voltage).
            if (bat == 0) { bat = FeatureIndex(c, dev, 0x1000); feat = 0x1000; }
            if (bat == 0) { bat = FeatureIndex(c, dev, 0x1001); feat = 0x1001; }
            if (bat == 0) { bat = FeatureIndex(c, dev, 0x1F20); feat = 0x1F20; }
            if (bat == 0) return; // cihaz yok / uyuyor / pil özelliği yok
            bool unified = feat == 0x1004;
            NoteEventFeature(hi, dev, bat);
            string wk = hi.Path + "|" + dev;
            if (!wdsCache.ContainsKey(wk)) { wdsCache[wk] = FeatureIndex(c, dev, 0x1D4B); NoteEventFeature(hi, dev, wdsCache[wk]); }

            var st = new DeviceStatus();
            st.Key = "logi:" + hi.Pid.ToString("X4") + ":" + dev; st.Kind = "mouse"; st.Connected = true; st.Updated = DateTime.Now;
            st.Name = GetName(c, hi, dev);
            st.Kind = GetKind(c, hi, dev);
            if (st.Name.Contains("G309")) st.Icon = "g309";

            var r = Call(c, dev, bat, unified ? (byte)1 : (byte)0);
            if (r == null || r[2] != bat) return;
            if (feat == 0x1001 || feat == 0x1F20)
            {
                int mv = (r[4] << 8) | r[5]; int fl = r[6];
                if (mv == 0) return;
                st.Percent = feat == 0x1F20 ? HidUtil.AdcToPct(mv) : HidUtil.VoltToPct(mv, null);
                st.Detail = "yaklaşık (gerilimden)";
                if (feat == 0x1001)
                {
                    // bit7 set: bits0-2 = 0 charging, 1 full, 2 not charging; bit7 clear: discharging
                    if ((fl & 0x80) != 0) { int s = fl & 0x07; st.Charging = s == 0; st.Full = s == 1; }
                }
                else { st.Charging = fl == 0x03; st.Full = fl == 0x07; }
            }
            else if (unified)
            {
                int soc = r[4]; int level = r[5]; int charge = r[6];
                if (soc > 0 && soc <= 100) st.Percent = soc;
                else st.Percent = (level & 8) != 0 ? 100 : (level & 4) != 0 ? 50 : (level & 2) != 0 ? 20 : (level & 1) != 0 ? 5 : -1;
                // charge: 0 boşalıyor, 1 şarj, 2 yavaş şarj, 3 dolu, 4 hata
                st.Charging = charge == 1 || charge == 2;
                st.Full = charge == 3;
                if (charge == 4) st.Detail = "şarj hatası";
                st.Rechargeable = IsRechargeable(c, hi, dev, bat);
            }
            else
            {
                // 0x1000: [4]=%, [6]: 0 discharging, 1 charging, 2 almost full, 3 full, 4 slow charging, 5-7 errors
                // The level is only meaningful while discharging: devices send 0 in the other states (Linux kernel).
                int s = r[6];
                st.Percent = r[4] <= 100 ? r[4] : -1;
                st.Charging = s == 1 || s == 2 || s == 4;
                st.Full = s == 3;
                if (st.Full) st.Percent = 100;
                else if (s != 0 && st.Percent == 0) st.Percent = -1;
                if (s >= 5 && s <= 7) st.Detail = "şarj hatası";
            }
            outList.Add(st);
        }

        // HID++ 0x0005 DEVICE_NAME function 2 = getDeviceType: 0 keyboard, 2 numpad, 3 mouse, 4 trackpad, 5 trackball, 8 headset, 11/12 joystick/gamepad.
        static Dictionary<string, string> kindCache = new Dictionary<string, string>();
        static string GetKind(HidConn c, HidInfo hi, byte dev)
        {
            string key = hi.Path + "|" + dev;
            string k;
            if (kindCache.TryGetValue(key, out k)) return k;
            k = "mouse";
            try
            {
                byte f = FeatureIndex(c, dev, 0x0005);
                if (f != 0)
                {
                    var r = Call(c, dev, f, 2);
                    if (r != null && r[2] == f)
                    {
                        int t = r[4];
                        k = t == 0 || t == 2 ? "keyboard" : t == 8 ? "headset" : t == 11 || t == 12 ? "pad" : t >= 3 && t <= 5 ? "mouse" : "other";
                    }
                }
            }
            catch { }
            kindCache[key] = k;
            return k;
        }

        static Dictionary<string, bool> rechargeCache = new Dictionary<string, bool>();
        static bool IsRechargeable(HidConn c, HidInfo hi, byte dev, byte bat)
        {
            string key = hi.Path + "|" + dev;
            bool v;
            if (rechargeCache.TryGetValue(key, out v)) return v;
            var r = Call(c, dev, bat, 0); // get_capabilities: [5] bit0 = şarj edilebilir
            if (r == null || r[2] != bat) return true;
            v = (r[5] & 1) != 0;
            rechargeCache[key] = v;
            return v;
        }

        static string GetName(HidConn c, HidInfo hi, byte dev)
        {
            string key = hi.Path + "|" + dev;
            string n;
            if (nameCache.TryGetValue(key, out n)) return n;
            n = "Logitech cihazı";
            try
            {
                byte f = FeatureIndex(c, dev, 0x0005);
                if (f != 0)
                {
                    var r = Call(c, dev, f, 0);
                    if (r != null && r[2] == f)
                    {
                        int len = r[4]; var sb = new System.Text.StringBuilder();
                        for (int off = 0; off < len; off += 16)
                        {
                            var p = Call(c, dev, f, 1, (byte)off);
                            if (p == null || p[2] != f) break;
                            for (int k = 4; k < 20 && sb.Length < len; k++) if (p[k] != 0) sb.Append((char)p[k]);
                        }
                        if (sb.Length > 0) n = "Logitech " + sb.ToString().Trim();
                    }
                }
            }
            catch { }
            nameCache[key] = n;
            return n;
        }
    }

    // ------------------------------------------------------------------ SteelSeries
    public static class SteelSeries
    {
        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x1038 && x.Pid == 0x227E && x.UsagePage == 0xFFC0 && x.OutLen >= 2))
            {
                var st = new DeviceStatus();
                st.Key = "ss:" + hi.Pid.ToString("X4"); st.Name = "Arctis Nova 7 Gen 2"; st.Kind = "headset"; st.Updated = DateTime.Now;
                st.Icon = "arctis-nova7";
                // Kulaklık USB kablosuyla PC'ye takılıyken ayrı bir aygıt olarak görünür (1038:227C).
                bool wired = hids.Any(x => x.Vid == 0x1038 && x.Pid == 0x227C);
                st.ChargeKnown = false;
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        var r = c.Request(new byte[] { 0x00, 0xB0 }, b => b.Length > 4 && b[1] == 0xB0, 800);
                        if (r != null)
                        {
                            st.Connected = r[2] == 0x03;
                            if (st.Connected && r[3] <= 100) st.Percent = r[3];
                            if (st.Connected) { st.ChargeKnown = true; st.Full = r[4] == 0x02; st.Charging = r[4] == 0x01 || (wired && !st.Full); }
                        }
                    }
                }
                catch { }
                if (!st.Connected) st.Detail = "kulaklık kapalı";
                outList.Add(st);
            }
        }
    }

    // ------------------------------------------------------------------ DualSense
    public static class DualSense
    {
        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            foreach (var hi in hids.Where(x => x.Vid == 0x054C && (x.Pid == 0x0CE6 || x.Pid == 0x0DF2) && x.UsagePage == 0x01 && x.Usage == 0x05))
            {
                var st = new DeviceStatus();
                st.Key = "ds:" + hi.Path; st.Name = hi.Pid == 0x0DF2 ? "DualSense Edge" : "DualSense"; st.Kind = "pad"; st.Updated = DateTime.Now;
                st.Icon = "dualsense"; st.Key = "ds:" + hi.Pid.ToString("X4"); // BT ve USB aynı anahtar
                bool bt = hi.InLen > 64;
                try
                {
                    using (var c = new HidConn(hi))
                    {
                        byte want = bt ? (byte)0x31 : (byte)0x01;
                        int idx = bt ? 54 : 53;
                        var r = c.Request(null, b => b.Length > idx && b[0] == want, 600);
                        if (r == null && bt)
                        {
                            // Basit moddaysa (rapor 0x01) özellik raporu 0x05 okunarak tam rapor moduna geçilir (Steam/SDL de bunu yapar).
                            var f = new byte[Math.Max(hi.FeatLen, 64)]; f[0] = 0x05;
                            Hid.HidD_GetFeature(c.Handle, f, hi.FeatLen);
                            r = c.Request(null, b => b.Length > idx && b[0] == want, 800);
                        }
                        if (r != null)
                        {
                            st.Connected = true;
                            int s = r[idx]; int lvl = s & 0x0F; int state = s >> 4;
                            if (state == 2) { st.Percent = 100; st.Full = true; }
                            else if (state == 1) { st.Percent = Math.Min(lvl * 10 + 5, 100); st.Charging = true; }
                            else if (state == 0) st.Percent = Math.Min(lvl * 10 + 5, 100);
                            else st.Detail = "pil hatası";
                            if (!bt) st.Detail = st.Detail.Length > 0 ? st.Detail + ", USB" : "USB";
                        }
                    }
                }
                catch { }
                if (st.Connected) outList.Add(st);
            }
        }
    }

    // ------------------------------------------------------------------ Attack Shark klavye (2.4 GHz alıcı)
    // Attack Shark Driver v4'teki yöntem: alıcının 3. arayüzüne (UsagePage 0xFFFF, Usage 2, 65 baytlık özellik raporu)
    // F7 yaz, sonra özellik raporunu oku. Yanıt (rapor kimliği hariç): [1] klavye pili %, [3]==0 klavye çevrimiçi,
    // [6] 1=klavye 2=mouse 3=ikisi eşli. The reply has no charging flag (checked 2026-12-05 by plugging/unplugging),
    // but the keyboard's reading jumps ~+25 points the moment a cable is plugged in and drops back when unplugged,
    // so a jump of JumpPts or more between two readings marks the charging state. The jump must be confirmed by the
    // next reading: while the keyboard reconnects (e.g. leaving USB mode) the dongle reports 0 % for ~15 s.
    // USB mode: the keyboard shows up as its own USB device (PID 5030) and the dongle reports it offline; its own
    // vendor interface does not answer F7, so the last dongle reading is shown and the keyboard counts as charging.
    public static class AttackShark
    {
        static readonly ushort[] DonglePids = { 0x5026 };
        static readonly ushort[] WiredPids = { 0x5030 };
        const int JumpPts = 10;

        static readonly object gate = new object();
        static int lastPct = -1, pendingPct = -1; static bool charging;

        /// <summary>Last known state from the saved memory, so a restart while charging keeps the charging mark.</summary>
        public static void Seed(int percent, bool wasCharging, DateTime updated)
        {
            lock (gate)
            {
                if (lastPct >= 0 || percent < 1 || percent > 100 || (DateTime.Now - updated).TotalHours > 3) return;
                lastPct = percent; charging = wasCharging;
            }
        }

        // Called under gate. A change of JumpPts or more is taken only when the next reading agrees with it.
        static void Track(int pct)
        {
            if (lastPct < 0) { lastPct = pct; return; }
            int d = pct - lastPct;
            if (Math.Abs(d) < JumpPts) { lastPct = pct; pendingPct = -1; return; }
            if (pendingPct >= 0 && Math.Abs(pct - pendingPct) <= 3) { charging = d > 0; lastPct = pct; pendingPct = -1; }
            else pendingPct = pct;
        }

        static DeviceStatus NewStatus()
        {
            var st = new DeviceStatus();
            st.Key = "as:kb"; st.Name = "Attack Shark X82 Pro HE"; st.Kind = "keyboard"; st.Icon = "x82-pro-he"; st.Updated = DateTime.Now; // kullanıcı modeli doğruladı (2026-12-04)
            return st;
        }

        public static void Poll(List<HidInfo> hids, List<DeviceStatus> outList)
        {
            bool usbMode = hids.Any(x => x.Vid == 0x3151 && WiredPids.Contains(x.Pid) && x.UsagePage == 0x01 && x.Usage == 0x06);
            bool added = false;
            foreach (var hi in hids.Where(x => x.Vid == 0x3151 && DonglePids.Contains(x.Pid) && x.UsagePage == 0xFFFF && x.Usage == 0x02 && x.FeatLen >= 9))
            {
                byte[] r = null;
                try
                {
                    using (var h = Hid.CreateFile(hi.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                    {
                        if (h.IsInvalid) continue;
                        var o = new byte[hi.FeatLen]; o[1] = 0xF7;
                        if (!Hid.HidD_SetFeature(h, o, o.Length)) continue;
                        Thread.Sleep(20);
                        var b = new byte[hi.FeatLen];
                        if (!Hid.HidD_GetFeature(h, b, b.Length)) continue;
                        r = new byte[b.Length - 1]; Array.Copy(b, 1, r, 0, r.Length);
                    }
                }
                catch { continue; }
                if (r == null || r.Length < 9) continue;
                int pair = r[6];
                if (pair != 1 && pair != 3) continue;
                var st = NewStatus();
                bool online = r[3] == 0;
                int pct = r[1] >= 1 && r[1] <= 100 ? r[1] : -1;   // 0 = no reading yet (reconnecting)
                lock (gate)
                {
                    if (online && pct >= 0) Track(pct);
                    if (usbMode)
                    {
                        // The dongle keeps the last value it heard while the keyboard is on the cable.
                        st.Connected = true; st.Charging = true; st.Detail = "USB modunda";
                        st.Percent = pct >= 0 ? pct : lastPct;
                    }
                    else
                    {
                        st.Connected = online; st.Charging = online && charging;
                        if (online) st.Percent = lastPct;
                        else st.Detail = "uyku modunda / kapalı";
                    }
                }
                outList.Add(st);
                added = true;
            }
            if (!added && usbMode)
            {
                // On the cable without the dongle plugged in: no reading at all, show the last known value.
                var st = NewStatus();
                st.Connected = true; st.Charging = true; st.Detail = "USB modunda";
                lock (gate) st.Percent = lastPct;
                outList.Add(st);
            }
        }
    }

    // ------------------------------------------------------------------ AirPods (BLE)
    public class AirPodsWatcher
    {
        static readonly Dictionary<int, string> Models = new Dictionary<int, string> {
            {0x0220,"AirPods"},{0x0F20,"AirPods 2"},{0x1320,"AirPods 3"},{0x1920,"AirPods 4"},{0x1B20,"AirPods 4 ANC"},
            {0x0E20,"AirPods Pro"},{0x1420,"AirPods Pro 2"},{0x2420,"AirPods Pro 2"},{0x2720,"AirPods Pro 3"},
            {0x0A20,"AirPods Max"},{0x1F20,"AirPods Max"}
        };
        BluetoothLEAdvertisementWatcher w;
        readonly object gate = new object();
        public string Model; public int Left = -1, Right = -1, Case = -1; public bool ChL, ChR, ChC;
        public DateTime Seen = DateTime.MinValue; public int AppleAds; short bestRssi = -999; DateTime bestAt = DateTime.MinValue;
        System.Threading.Timer cycle;

        public void Start()
        {
            w = new BluetoothLEAdvertisementWatcher();
            w.ScanningMode = BluetoothLEScanningMode.Active;
            w.Received += OnReceived;
            // Dongle'ı yormamak için aralıklı tarama: 3 dakikada bir 30 sn.
            cycle = new System.Threading.Timer(_ => Burst(30000), null, 0, 180000);
        }

        // Overlapping bursts extend one scan window instead of a short one cutting a longer one off.
        readonly object burstGate = new object();
        DateTime stopAt = DateTime.MinValue; System.Threading.Timer stopper;
        public DateTime LastBurst = DateTime.MinValue;

        public void Burst(int ms)
        {
            lock (burstGate)
            {
                try
                {
                    var until = DateTime.UtcNow.AddMilliseconds(ms);
                    if (until > stopAt) stopAt = until;
                    if (w.Status != BluetoothLEAdvertisementWatcherStatus.Started) w.Start();
                    LastBurst = DateTime.UtcNow;
                    if (stopper == null) stopper = new System.Threading.Timer(_ => StopIfDue(), null, Timeout.Infinite, Timeout.Infinite);
                    stopper.Change(Math.Max(0, (int)(stopAt - DateTime.UtcNow).TotalMilliseconds), Timeout.Infinite);
                }
                catch (Exception ex) { LastError = ex.Message; }
            }
        }

        void StopIfDue()
        {
            lock (burstGate)
            {
                int left = (int)(stopAt - DateTime.UtcNow).TotalMilliseconds;
                if (left > 50) { stopper.Change(left, Timeout.Infinite); return; }
                try { w.Stop(); } catch { }
            }
        }
        public string LastError;

        /// <summary>Raised (on a BLE thread) when a reading differs from the previous one.</summary>
        public event Action Changed;

        void OnReceived(BluetoothLEAdvertisementWatcher s, BluetoothLEAdvertisementReceivedEventArgs a)
        {
            foreach (var m in a.Advertisement.ManufacturerData)
            {
                if (m.CompanyId != 0x004C || m.Data.Length < 9) continue;
                Interlocked.Increment(ref AppleAds);
                var b = new byte[m.Data.Length];
                Windows.Storage.Streams.DataReader.FromBuffer(m.Data).ReadBytes(b);
                if (b[0] != 0x07 || b[2] != 0x01) continue;
                int model = (b[3] << 8) | b[4];
                string name;
                if (!Models.TryGetValue(model, out name)) continue;
                bool changed = false;
                lock (gate)
                {
                    string before = Model + Left + "," + Right + "," + Case + ChL + ChR + ChC;
                    // Yakındaki başka AirPods'ları elemek için en güçlü sinyali tercih et.
                    bool fresh = (DateTime.UtcNow - bestAt).TotalSeconds > 60;
                    if (!fresh && a.RawSignalStrengthInDBm < bestRssi - 15) continue;
                    bestRssi = a.RawSignalStrengthInDBm; bestAt = DateTime.UtcNow;
                    int status = b[5]; bool flip = (status & 0x20) == 0;
                    int hi = b[6] >> 4, lo = b[6] & 0x0F;
                    int l = flip ? hi : lo, r = flip ? lo : hi;
                    int cs = b[7] & 0x0F, ch = b[7] >> 4;
                    Left = l <= 10 ? l * 10 : -1; Right = r <= 10 ? r * 10 : -1; Case = cs <= 10 ? cs * 10 : -1;
                    ChL = (ch & (flip ? 2 : 1)) != 0; ChR = (ch & (flip ? 1 : 2)) != 0; ChC = (ch & 4) != 0;
                    // First sighting after a long gap also counts, so "x dk önce görüldü" clears at once.
                    changed = before != name + Left + "," + Right + "," + Case + ChL + ChR + ChC || (DateTime.Now - Seen).TotalMinutes >= 1;
                    Model = name; Seen = DateTime.Now;
                }
                var h = Changed; if (changed && h != null) try { h(); } catch { }
            }
        }

        public DeviceStatus Snapshot()
        {
            lock (gate)
            {
                if (Model == null) return null;
                var st = new DeviceStatus();
                st.Key = "airpods"; st.Name = Model; st.Kind = "earbuds"; st.Updated = Seen;
                st.Icon = Model == "AirPods Pro 2" ? "airpods-pro2" : Model == "AirPods Pro" ? "airpods-pro" : Model.StartsWith("AirPods Max") ? "airpods-max" : "";
                double age = (DateTime.Now - Seen).TotalMinutes;
                st.Connected = age < 15;
                var parts = new List<int>(); if (Left >= 0) parts.Add(Left); if (Right >= 0) parts.Add(Right);
                st.Percent = parts.Count > 0 ? parts.Min() : -1;
                // Kulaklıklar şarj oluyorsa = kutudalar. Kutu şarjı ayrı gösterilir.
                st.Charging = (Left < 0 || ChL) && (Right < 0 || ChR) && (ChL || ChR);
                st.Parts.Add(new SubBattery("Sol", Left, ChL));
                st.Parts.Add(new SubBattery("Sağ", Right, ChR));
                st.Parts.Add(new SubBattery("Kutu", Case, ChC));
                if (age >= 1) st.Detail = (int)age + " dk önce görüldü";
                return st;
            }
        }
    }

    // ------------------------------------------------------------------ Windows BT pil özelliği
    public static class WinBattery
    {
        const string BatKey = "{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
        const string ConnKey = "{83DA6326-97A6-4088-9453-A1923F573B29} 15";
        const string CodKey = "{2BD67D8B-8BEB-48D5-87E0-6CDA3428040A} 10";   // Bluetooth class of device
        // Classic Bluetooth speakers/headsets often report their battery over the hands-free profile; Windows then keeps
        // the value on the "Hands-Free AG" node (BTHENUM\{0000111E-…}\…&<address>_C…), not on the device node.
        static readonly System.Text.RegularExpressions.Regex HfAddr = new System.Text.RegularExpressions.Regex(@"&([0-9A-F]{12})_C[0-9A-F]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static readonly System.Text.RegularExpressions.Regex SpeakerName = new System.Text.RegularExpressions.Regex(@"speaker|hoparl|soundbar|boombox|soundlink|soundcore|dynamite", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        // One call per key: when a requested key is empty (e.g. no battery on the device node, no class of device on a
        // BLE device) the whole call fails with "Not found", which used to hide the connected flag as well.
        static Dictionary<string, object> Props(ManagementObject o, params string[] keys)
        {
            var r = new Dictionary<string, object>();
            foreach (var k in keys)
            {
                try
                {
                    var inp = o.GetMethodParameters("GetDeviceProperties");
                    inp["devicePropertyKeys"] = new string[] { k };
                    var res = o.InvokeMethod("GetDeviceProperties", inp, null);
                    var props = res["deviceProperties"] as ManagementBaseObject[];
                    if (props != null && props.Length > 0) r[k] = props[0]["Data"];   // KeyName may come back as a DEVPKEY_ name
                }
                catch { }
            }
            return r;
        }

        static int Battery(Dictionary<string, object> p)
        {
            object d;
            if (!p.TryGetValue(BatKey, out d) || !(d is byte || d is sbyte || d is short || d is ushort || d is int || d is uint)) return -1;
            int b = Convert.ToInt32(d);
            return b >= 0 && b <= 100 ? b : -1;
        }

        public static void Poll(List<DeviceStatus> outList)
        {
            // Battery from hands-free nodes, by device address.
            var hf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var s = new ManagementObjectSearcher(@"SELECT DeviceID FROM Win32_PnPEntity WHERE DeviceID LIKE 'BTHENUM\\{0000111E%'"))
                foreach (ManagementObject o in s.Get())
                {
                    try
                    {
                        string hid = (string)o["DeviceID"] ?? "";
                        if (hid.IndexOf("VID&0001004C", StringComparison.OrdinalIgnoreCase) >= 0) continue;   // Apple: AirPods come from BLE
                        var m = HfAddr.Match(hid);
                        if (!m.Success) continue;
                        int b = Battery(Props(o, BatKey));
                        if (b >= 0) hf[m.Groups[1].Value] = b;
                    }
                    catch { }
                }
            }
            catch { }
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT DeviceID, Name FROM Win32_PnPEntity WHERE PNPClass = 'Bluetooth'"))
                foreach (ManagementObject o in s.Get())
                {
                    // Errors stay per device: DualSense/AirPods report the battery key with an empty value
                    // (type 0), and one bad device must not hide the ones after it (e.g. Game Deck).
                    try
                    {
                        string id = (string)o["DeviceID"];
                        if (id == null || !(id.StartsWith(@"BTHLE\DEV_") || id.StartsWith(@"BTHENUM\DEV_"))) continue;
                        var p = Props(o, BatKey, ConnKey, CodKey);
                        object c; bool conn = p.TryGetValue(ConnKey, out c) && c is bool && (bool)c;
                        if (!conn) continue;
                        int bat = Battery(p);
                        int at = id.IndexOf("DEV_") + 4; int hb;
                        if (bat < 0 && id.Length >= at + 12 && hf.TryGetValue(id.Substring(at, 12), out hb)) bat = hb;
                        if (bat < 0) continue;
                        var st = new DeviceStatus();
                        st.Key = "win:" + id; st.Name = (string)o["Name"]; st.Kind = "other";
                        st.Percent = bat; st.Connected = true; st.Updated = DateTime.Now;
                        st.ChargeKnown = false; // Windows'un pil özelliği şarj durumunu vermiyor
                        object cod; uint cv = p.TryGetValue(CodKey, out cod) && cod is uint ? (uint)cod : 0;
                        // Audio/video major class: minor 5 = loudspeaker; speakers with a microphone often claim 1 (headset).
                        if (((cv >> 8) & 0x1F) == 4)
                            st.Kind = ((cv >> 2) & 0x3F) == 5 || SpeakerName.IsMatch(st.Name) ? "speaker" : "headset";
                        if (st.Name == "Game Deck") { st.Icon = "gamedeck"; st.Kind = "deck"; }
                        outList.Add(st);
                    }
                    catch { }
                }
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ toplayıcı
    public class Monitor
    {
        public readonly AirPodsWatcher AirPods = new AirPodsWatcher();
        readonly object gate = new object();
        List<DeviceStatus> last = new List<DeviceStatus>();

        public List<DeviceStatus> Current { get { lock (gate) return new List<DeviceStatus>(last); } }

        // Every reader is a named source. Sources talk to different devices, so they run in parallel:
        // a refresh takes as long as the slowest source, not the sum of all of them.
        class Source { public string Name; public Action<List<HidInfo>, List<DeviceStatus>> Poll; public Source(string n, Action<List<HidInfo>, List<DeviceStatus>> p) { Name = n; Poll = p; } }
        static readonly Source[] Sources = {
            new Source("logi", Logitech.Poll), new Source("ss", SteelSeries.Poll), new Source("ds", DualSense.Poll), new Source("as", AttackShark.Poll),
            // MoreDevices.cs: readers from public protocol docs (most not yet verified on hardware)
            new Source("ds4", DualShock4.Poll), new Source("switch", SwitchPads.Poll), new Source("ssh", SteelSeriesHeadsets.Poll), new Source("ssm", SteelSeriesMice.Poll),
            new Source("hyperx", HyperX.Poll), new Source("logih", LogitechHeadsets.Poll), new Source("corsair", CorsairHeadsets.Poll), new Source("razer", Razer.Poll),
            new Source("xi", (h, l) => XInputPads.Poll(l)), new Source("win", (h, l) => WinBattery.Poll(l)),
        };
        // Source names that only recompose the list (no device I/O): "ap" = new AirPods data.
        public const string Compose = "ap";

        readonly Dictionary<string, List<DeviceStatus>> bySource = new Dictionary<string, List<DeviceStatus>>();
        readonly object runLock = new object();
        List<HidInfo> hids; DateTime hidsAt = DateTime.MinValue; volatile bool hidsDirty = true;
        public readonly Dictionary<string, int> Timings = new Dictionary<string, int>();   // last duration per source, ms (for --dump)
        public int LastMs;

        /// <summary>Raised on a worker thread after each refresh.</summary>
        public event Action Changed;
        /// <summary>Raised after HID interfaces were enumerated again (listeners re-attach here).</summary>
        public event Action<List<HidInfo>> HidEnumerated;

        /// <summary>Device list changed (plug/unplug, BT connect): enumerate HID again on the next refresh.</summary>
        public void InvalidateHid() { hidsDirty = true; }

        // ---- request queue: callers never block and never lose a request; overlapping requests are merged.
        readonly object reqGate = new object();
        HashSet<string> pending; bool pendingAll, running;

        /// <summary>Queue a refresh of the given sources (none = all). Returns at once.</summary>
        public void Request(params string[] only)
        {
            lock (reqGate)
            {
                if (only == null || only.Length == 0) pendingAll = true;
                else { if (pending == null) pending = new HashSet<string>(); pending.UnionWith(only); }
                if (running) return;
                running = true;
            }
            ThreadPool.QueueUserWorkItem(_ => Worker());
        }

        void Worker()
        {
            while (true)
            {
                bool all; HashSet<string> set;
                lock (reqGate)
                {
                    if (!pendingAll && (pending == null || pending.Count == 0)) { running = false; return; }
                    all = pendingAll; set = pending; pendingAll = false; pending = null;
                }
                try { Run(all ? null : set); } catch { }
                var h = Changed; if (h != null) try { h(); } catch { }
            }
        }

        /// <summary>Synchronous full refresh (used by --dump).</summary>
        public void Refresh() { Run(null); }

        void Run(ICollection<string> only)
        {
            lock (runLock)
            {
                var t0 = DateTime.UtcNow;
                if (memory == null) memory = LoadMemory();   // before the first poll: readers may seed from it
                var todo = Sources.Where(s => only == null || only.Contains(s.Name)).ToArray();
                if (todo.Length > 0)
                {
                    // Enumerating opens every HID interface, so it is done only when something was plugged/unplugged
                    // (InvalidateHid) or every 10 minutes as a safety net.
                    if (hids == null || hidsDirty || (DateTime.UtcNow - hidsAt).TotalMinutes > 10)
                    {
                        hidsDirty = false;
                        try { hids = Hid.Enumerate(); } catch { hids = new List<HidInfo>(); }
                        hidsAt = DateTime.UtcNow;
                        Time("enum", t0);
                        var he = HidEnumerated; if (he != null) try { he(hids); } catch { }
                    }
                    var h = hids;
                    var tasks = todo.Select(s => Task.Run(() =>
                    {
                        var l = new List<DeviceStatus>(); var st = DateTime.UtcNow;
                        try { s.Poll(h, l); } catch { }
                        Time(s.Name, st);
                        return l;
                    })).ToArray();
                    // A slow source (a sleeping device timing out) must not hold the others back: show what is
                    // ready after 1.5 s, then the rest when it arrives.
                    bool allDone = false;
                    try { allDone = Task.WaitAll(tasks, 1500); } catch { }
                    if (!allDone)
                    {
                        for (int i = 0; i < todo.Length; i++)
                            if (tasks[i].Status == TaskStatus.RanToCompletion) bySource[todo[i].Name] = tasks[i].Result;
                        ComposeLocked(t0);
                        var ch = Changed; if (ch != null) try { ch(); } catch { }
                        try { Task.WaitAll(tasks); } catch { }
                    }
                    for (int i = 0; i < todo.Length; i++)
                        bySource[todo[i].Name] = tasks[i].Status == TaskStatus.RanToCompletion ? tasks[i].Result : new List<DeviceStatus>();
                }
                ComposeLocked(t0);
            }
        }

        void ComposeLocked(DateTime t0)
        {
            {
                var list = new List<DeviceStatus>();
                foreach (var s in Sources) { List<DeviceStatus> l; if (bySource.TryGetValue(s.Name, out l)) list.AddRange(l); }
                var ap = AirPods.Snapshot(); if (ap != null) list.Add(ap);
                // An Xbox controller on Bluetooth may appear both via XInput (coarse) and the Windows property (exact): keep the exact one.
                if (list.Any(d => d.Key.StartsWith("win:") && d.Name.IndexOf("Xbox", StringComparison.OrdinalIgnoreCase) >= 0))
                    list.RemoveAll(d => d.Key.StartsWith("xi:") && d.Kind == "pad");
                Safe(() => list = Remember(list));
                string[] order = { "mouse", "keyboard", "headset", "pad", "earbuds", "speaker", "deck", "other" };
                list = list.OrderBy(d => Array.IndexOf(order, d.Kind)).ThenBy(d => d.Name).ToList();
                lock (gate) last = list;
                LastMs = (int)(DateTime.UtcNow - t0).TotalMilliseconds;
            }
        }

        void Time(string name, DateTime start)
        {
            lock (Timings) Timings[name] = (int)(DateTime.UtcNow - start).TotalMilliseconds;
        }

        // ---- son bilinen durum hafızası: kapanan cihaz listeden düşmesin (7 gün), dosyada saklanır
        static readonly string MemFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PilMonitor", "son-durum.txt");
        Dictionary<string, DeviceStatus> memory;
        string memSaved = ""; DateTime memSavedAt = DateTime.MinValue;

        List<DeviceStatus> Remember(List<DeviceStatus> list)
        {
            if (memory == null) memory = LoadMemory();
            foreach (var d in list.Where(x => x.Connected && x.Percent >= 0)) memory[d.Key] = Copy(d);
            var result = list.Where(x => x.Connected).ToList();
            foreach (var m in memory.Values)
            {
                if (result.Any(x => x.Key == m.Key)) continue;
                if ((DateTime.Now - m.Updated).TotalDays > 7) continue;
                var r = Copy(m);
                r.Connected = false; r.Remembered = true;
                string when = m.Updated.Date == DateTime.Today ? m.Updated.ToString("HH:mm") : m.Updated.ToString("dd.MM HH:mm");
                var live = list.FirstOrDefault(x => x.Key == m.Key);
                string state = live != null && live.Detail.Length > 0 ? live.Detail : "kapalı / görünmüyor";
                r.Detail = state + " · son okuma " + when + (m.Charging ? ", şarjdaydı" : m.Full ? ", doluydu" : "");
                result.Add(r);
            }
            // Hafızada olmayan ama görünen (yüzdesiz) cihazlar da listede kalsın
            foreach (var d in list.Where(x => !x.Connected && !result.Any(y => y.Key == x.Key))) result.Add(d);
            SaveMemory();
            return result;
        }

        static DeviceStatus Copy(DeviceStatus d)
        {
            var c = new DeviceStatus();
            c.Key = d.Key; c.Name = d.Name; c.Kind = d.Kind; c.Icon = d.Icon; c.Percent = d.Percent; c.Charging = d.Charging;
            c.Full = d.Full; c.Rechargeable = d.Rechargeable; c.ChargeKnown = d.ChargeKnown; c.Updated = d.Updated == DateTime.MinValue ? DateTime.Now : d.Updated;
            c.Connected = d.Connected; c.Detail = "";
            return c;
        }

        Dictionary<string, DeviceStatus> LoadMemory()
        {
            var m = new Dictionary<string, DeviceStatus>();
            try
            {
                if (!File.Exists(MemFile)) return m;
                foreach (var line in File.ReadAllLines(MemFile, System.Text.Encoding.UTF8))
                {
                    var p = line.Split('\t'); if (p.Length < 9) continue;
                    var d = new DeviceStatus();
                    d.Key = p[0]; d.Name = p[1]; d.Kind = p[2]; d.Icon = p[3]; d.Percent = int.Parse(p[4]);
                    d.Charging = p[5] == "1"; d.Full = p[6] == "1"; d.Rechargeable = p[7] == "1"; d.Updated = new DateTime(long.Parse(p[8]));
                    m[d.Key] = d;
                    if (d.Key == "as:kb") AttackShark.Seed(d.Percent, d.Charging, d.Updated);
                }
            }
            catch { }
            return m;
        }

        void SaveMemory()
        {
            try
            {
                // Refreshes are frequent now, so the file is written only when a value changed,
                // or every 10 minutes to keep the "last read" times roughly current.
                var sig = string.Join("\n", memory.Values.Select(d => d.Key + "|" + d.Percent + "|" + d.Charging + "|" + d.Full));
                if (sig == memSaved && (DateTime.UtcNow - memSavedAt).TotalMinutes < 10) return;
                var s = string.Join("\r\n", memory.Values.Select(d => string.Join("\t", new[] { d.Key, d.Name, d.Kind, d.Icon, d.Percent.ToString(), d.Charging ? "1" : "0", d.Full ? "1" : "0", d.Rechargeable ? "1" : "0", d.Updated.Ticks.ToString() })));
                Directory.CreateDirectory(Path.GetDirectoryName(MemFile));
                File.WriteAllText(MemFile, s, System.Text.Encoding.UTF8);
                memSaved = sig; memSavedAt = DateTime.UtcNow;
            }
            catch { }
        }

        static void Safe(Action a) { try { a(); } catch { } }
    }

    // ------------------------------------------------------------------ çizim yardımcıları
    public static class Gfx
    {
        public static readonly Color Green = Color.FromArgb(80, 200, 120), Orange = Color.FromArgb(240, 170, 50),
            Red = Color.FromArgb(232, 72, 85), Gray = Color.FromArgb(140, 140, 140), Bolt = Color.FromArgb(255, 214, 64),
            Blue = Color.FromArgb(90, 170, 255);

        public static Color PctColor(int p)
        {
            if (p < 0) return Gray;
            if (p <= 20) return Red;
            if (p <= 40) return Orange;
            return Green;
        }

        public static GraphicsPath Rounded(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        // Yatay pil simgesi: gövde + uç, doluluk, şarjda şimşek, doluysa fiş.
        public static void Battery(Graphics g, RectangleF r, int pct, bool charging, bool full, bool dim)
        {
            float nubW = Math.Max(2f, r.Height * 0.16f);
            var body = new RectangleF(r.X, r.Y, r.Width - nubW - 1, r.Height);
            Color fillC = dim ? Color.FromArgb(90, 90, 90) : charging || full ? Green : PctColor(pct);
            Color line = dim ? Color.FromArgb(95, 95, 95) : Color.FromArgb(200, 200, 200);
            float pw = Math.Max(1.2f, r.Height / 11f);
            using (var path = Rounded(body, r.Height * 0.2f))
            using (var pen = new Pen(line, pw))
            {
                if (pct > 0)
                {
                    float inset = pw + 1f;
                    var inner = new RectangleF(body.X + inset, body.Y + inset, (body.Width - 2 * inset) * Math.Min(pct, 100) / 100f, body.Height - 2 * inset);
                    if (inner.Width > 0.5f)
                        using (var ip = Rounded(inner, Math.Min(inner.Height, inner.Width) * 0.2f))
                        using (var b = new SolidBrush(fillC)) g.FillPath(b, ip);
                }
                g.DrawPath(pen, path);
            }
            using (var b = new SolidBrush(line))
                g.FillRectangle(b, body.Right + 0.5f, r.Y + r.Height * 0.3f, nubW, r.Height * 0.4f);
            if (charging) BoltShape(g, new RectangleF(body.X + body.Width * 0.3f, r.Y - r.Height * 0.15f, body.Width * 0.4f, r.Height * 1.3f), Bolt, Color.FromArgb(32, 32, 32));
            else if (full) Plug(g, new RectangleF(body.X + body.Width * 0.3f, r.Y + r.Height * 0.12f, body.Width * 0.4f, r.Height * 0.76f), Color.White, Color.FromArgb(32, 32, 32));
        }

        // Şimşek: normalleştirilmiş çokgen, koyu kenarlıkla (her zeminde okunur).
        public static void BoltShape(Graphics g, RectangleF r, Color fill, Color outline)
        {
            float[,] n = { { 0.62f, 0f }, { 0.12f, 0.56f }, { 0.46f, 0.56f }, { 0.34f, 1f }, { 0.90f, 0.40f }, { 0.54f, 0.40f } };
            var pts = new PointF[6];
            for (int i = 0; i < 6; i++) pts[i] = new PointF(r.X + n[i, 0] * r.Width, r.Y + n[i, 1] * r.Height);
            using (var pen = new Pen(outline, Math.Max(1f, r.Height / 9f)) { LineJoin = LineJoin.Round }) g.DrawPolygon(pen, pts);
            using (var b = new SolidBrush(fill)) g.FillPolygon(b, pts);
        }

        // Fiş: iki çatal + gövde (şarj tamamlandı / kabloda).
        public static void Plug(Graphics g, RectangleF r, Color fill, Color outline)
        {
            using (var path = new GraphicsPath())
            {
                float w = r.Width, h = r.Height;
                path.AddRectangle(new RectangleF(r.X + w * 0.22f, r.Y, w * 0.14f, h * 0.35f));
                path.AddRectangle(new RectangleF(r.X + w * 0.64f, r.Y, w * 0.14f, h * 0.35f));
                path.AddRectangle(new RectangleF(r.X + w * 0.08f, r.Y + h * 0.33f, w * 0.84f, h * 0.38f));
                path.AddRectangle(new RectangleF(r.X + w * 0.42f, r.Y + h * 0.70f, w * 0.16f, h * 0.30f));
                using (var pen = new Pen(outline, Math.Max(1f, h / 8f))) g.DrawPath(pen, path);
                using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            }
        }
    }

    // ------------------------------------------------------------------ cihaz simgeleri (vektör, beyaz dolgu)
    public static class Glyphs
    {
        static GraphicsPath RR(float x, float y, float w, float h, float rad)
        {
            var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(w, h));
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        public static void Draw(Graphics g, string icon, string kind, RectangleF r, Color fg, Color bg)
        {
            // Önce icons\<tür>.svg (Codex'in çizdiği simgeler), yoksa yedek çizim.
            var svg = (!string.IsNullOrEmpty(icon) ? SvgIcon.Get(icon) : null) ?? SvgIcon.Get(kind);
            if (svg != null) { svg.Draw(g, r, fg, bg); return; }
            switch (kind)
            {
                case "mouse": Mouse(g, r, fg, bg); break;
                case "headset": Headphones(g, r, fg, bg); break;
                case "pad": Gamepad(g, r, fg, bg); break;
                case "earbuds": AirPods(g, r, fg); break;
                case "case": Case(g, r, fg, bg); break;
                default: Bluetooth(g, r, fg); break;
            }
        }

        static void Mouse(Graphics g, RectangleF r, Color fg, Color bg)
        {
            float w = r.Width * 0.50f, h = r.Height * 0.86f, x = r.X + (r.Width - w) / 2, y = r.Y + (r.Height - h) / 2;
            using (var p = RR(x, y, w, h, w / 2)) using (var b = new SolidBrush(fg)) g.FillPath(b, p);
            using (var pen = new Pen(bg, Math.Max(1.2f, r.Width / 20f)))
            {
                g.DrawLine(pen, x + w / 2, y, x + w / 2, y + h * 0.36f);
                g.DrawLine(pen, x, y + h * 0.36f, x + w, y + h * 0.36f);
            }
        }

        static void Headphones(Graphics g, RectangleF r, Color fg, Color bg)
        {
            float w = r.Width, h = r.Height;
            using (var pen = new Pen(fg, w * 0.10f)) g.DrawArc(pen, r.X + w * 0.12f, r.Y + h * 0.08f, w * 0.76f, h * 0.82f, 180, 180);
            using (var b = new SolidBrush(fg))
            {
                using (var p = RR(r.X + w * 0.04f, r.Y + h * 0.48f, w * 0.26f, h * 0.44f, w * 0.10f)) g.FillPath(b, p);
                using (var p = RR(r.X + w * 0.70f, r.Y + h * 0.48f, w * 0.26f, h * 0.44f, w * 0.10f)) g.FillPath(b, p);
            }
        }

        static void Gamepad(Graphics g, RectangleF r, Color fg, Color bg)
        {
            float w = r.Width, h = r.Height;
            using (var b = new SolidBrush(fg))
            {
                using (var p = RR(r.X + w * 0.06f, r.Y + h * 0.24f, w * 0.88f, h * 0.40f, h * 0.16f)) g.FillPath(b, p);
                // tutamaklar
                using (var p = new GraphicsPath())
                {
                    p.AddPolygon(new[] { new PointF(r.X + w * 0.08f, r.Y + h * 0.40f), new PointF(r.X + w * 0.36f, r.Y + h * 0.50f), new PointF(r.X + w * 0.26f, r.Y + h * 0.84f), new PointF(r.X + w * 0.04f, r.Y + h * 0.80f) });
                    p.AddEllipse(r.X + w * 0.02f, r.Y + h * 0.62f, w * 0.24f, h * 0.24f);
                    p.AddPolygon(new[] { new PointF(r.X + w * 0.92f, r.Y + h * 0.40f), new PointF(r.X + w * 0.64f, r.Y + h * 0.50f), new PointF(r.X + w * 0.74f, r.Y + h * 0.84f), new PointF(r.X + w * 0.96f, r.Y + h * 0.80f) });
                    p.AddEllipse(r.X + w * 0.74f, r.Y + h * 0.62f, w * 0.24f, h * 0.24f);
                    p.FillMode = FillMode.Winding;
                    g.FillPath(b, p);
                }
            }
            using (var b = new SolidBrush(bg))
            {
                // yön tuşu
                g.FillRectangle(b, r.X + w * 0.20f, r.Y + h * 0.40f, w * 0.15f, h * 0.05f);
                g.FillRectangle(b, r.X + w * 0.25f, r.Y + h * 0.34f, w * 0.05f, h * 0.17f);
                // düğmeler
                float d = w * 0.065f;
                g.FillEllipse(b, r.X + w * 0.70f - d / 2, r.Y + h * 0.34f - d / 2, d, d);
                g.FillEllipse(b, r.X + w * 0.70f - d / 2, r.Y + h * 0.50f - d / 2, d, d);
                g.FillEllipse(b, r.X + w * 0.62f - d / 2, r.Y + h * 0.42f - d / 2, d, d);
                g.FillEllipse(b, r.X + w * 0.78f - d / 2, r.Y + h * 0.42f - d / 2, d, d);
            }
        }

        static void Pod(Graphics g, Brush b, float x, float y, float w, float h, bool left)
        {
            // baş (yuvarlak) + sap
            g.FillEllipse(b, x, y, w * 0.62f, h * 0.36f);
            float sx = left ? x + w * 0.40f : x + w * 0.10f;
            using (var p = RR(sx, y + h * 0.18f, w * 0.20f, h * 0.80f, w * 0.10f)) g.FillPath(b, p);
        }

        static void AirPods(Graphics g, RectangleF r, Color fg)
        {
            float w = r.Width, h = r.Height;
            using (var b = new SolidBrush(fg))
            {
                Pod(g, b, r.X + w * 0.02f, r.Y + h * 0.06f, w * 0.48f, h * 0.88f, true);
                // sağ: aynalı
                var st = g.Save();
                g.TranslateTransform(r.X + w, 0); g.ScaleTransform(-1, 1); g.TranslateTransform(-r.X, 0);
                Pod(g, b, r.X + w * 0.02f, r.Y + h * 0.06f, w * 0.48f, h * 0.88f, true);
                g.Restore(st);
            }
        }

        static void Case(Graphics g, RectangleF r, Color fg, Color bg)
        {
            float w = r.Width, h = r.Height, x = r.X + w * 0.10f, y = r.Y + h * 0.20f, cw = w * 0.80f, ch = h * 0.62f;
            using (var p = RR(x, y, cw, ch, cw * 0.26f)) using (var b = new SolidBrush(fg)) g.FillPath(b, p);
            using (var pen = new Pen(bg, Math.Max(1.2f, w / 22f))) g.DrawLine(pen, x, y + ch * 0.36f, x + cw, y + ch * 0.36f);
            using (var b = new SolidBrush(bg)) { float d = w * 0.07f; g.FillEllipse(b, x + cw / 2 - d / 2, y + ch * 0.58f, d, d); }
        }

        static void Bluetooth(Graphics g, RectangleF r, Color fg)
        {
            float w = r.Width, h = r.Height, cx = r.X + w / 2;
            var pts = new[] {
                new PointF(cx - w * 0.20f, r.Y + h * 0.30f), new PointF(cx + w * 0.18f, r.Y + h * 0.68f), new PointF(cx, r.Y + h * 0.88f),
                new PointF(cx, r.Y + h * 0.12f), new PointF(cx + w * 0.18f, r.Y + h * 0.32f), new PointF(cx - w * 0.20f, r.Y + h * 0.70f) };
            using (var pen = new Pen(fg, w * 0.09f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLines(pen, pts);
        }
    }

    // ------------------------------------------------------------------ açılır pencere (Apple "Piller" tarzı)
    public class Popup : Form
    {
        class Cell { public string Name, Kind, Icon = "", Status; public int Pct; public bool Charging, Full, Dim; public RectangleF Hit; }

        List<Cell> cells = new List<Cell>();
        const int Pad = 16, HeadH = 42, Cols = 4, CellH = 112, FootH = 34, Ring = 58;
        // Pixel units: the window and the preview both draw in 96-dpi logical units under a scale transform.
        Font fHead = new Font("Segoe UI Semibold", 14.67f, GraphicsUnit.Pixel), fPct = new Font("Segoe UI Semibold", 14.67f, GraphicsUnit.Pixel), fName = new Font("Segoe UI", 11f, GraphicsUnit.Pixel), fFoot = new Font("Segoe UI", 11.33f, GraphicsUnit.Pixel), fLink = new Font("Segoe UI Semibold", 11.33f, GraphicsUnit.Pixel);
        static readonly Color Bg = Color.FromArgb(28, 28, 30), Track = Color.FromArgb(58, 58, 60), Inner = Color.FromArgb(44, 44, 46);
        int hover = -1;
        public DateTime UpdatedAt;
        float S = 1f; int LW, LH;           // monitor scale and logical (96-dpi) size
        public DateTime HiddenAt;           // a click on the tray icon / badge that closed the window must not reopen it
        public string UpdateLabel;          // footer link ("Güncelle 1.1.0") when an update is available
        RectangleF updHit;
        public event Action UpdateClicked;

        public Popup()
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
            BackColor = Bg; DoubleBuffered = true; KeyPreview = true;
            LW = 2 * Pad + Cols * 86; LH = HeadH + CellH + FootH; ApplySize();
            Deactivate += (s, e) => { Hide(); HiddenAt = DateTime.Now; };
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Hide(); };
            MouseMove += (s, e) =>
            {
                var p = new PointF(e.X / S, e.Y / S);
                int h = cells.FindIndex(c => c.Hit.Contains(p));
                if (h != hover) { hover = h; Invalidate(); }
                Cursor = UpdateLabel != null && updHit.Contains(p) ? Cursors.Hand : Cursors.Default;
            };
            MouseClick += (s, e) =>
            {
                if (UpdateLabel != null && updHit.Contains(new PointF(e.X / S, e.Y / S))) { Hide(); var u = UpdateClicked; if (u != null) u(); }
            };
            MouseLeave += (s, e) => { if (hover != -1) { hover = -1; Invalidate(); } };
        }

        static string Short(string n)
        {
            n = n.Replace("Logitech ", "").Replace(" LIGHTSPEED", "").Replace("Arctis Nova 7 Gen 2", "Arctis Nova 7").Replace("Attack Shark ", "").Replace("ttec ", "");
            return n;
        }

        static string StatusText(DeviceStatus d)
        {
            string t;
            if (!d.Connected) t = d.Detail.Length > 0 ? d.Detail : "bağlı değil";
            else if (d.Charging) t = "şarj oluyor";
            else if (d.Full) t = "şarj tamamlandı, kabloda";
            else if (!d.Rechargeable) t = "değiştirilebilir pil (AA)";
            else t = d.ChargeKnown ? "pille çalışıyor" : "";
            if (d.Connected && d.Detail.Length > 0) t = t.Length > 0 ? t + " · " + d.Detail : d.Detail;
            return d.Name + (t.Length > 0 ? " — " + t : "");
        }

        public void SetItems(List<DeviceStatus> l)
        {
            var list = new List<Cell>();
            foreach (var d in l)
            {
                if (d.Parts.Count >= 3 && d.Connected)
                {
                    // AirPods: kulaklıklar (en düşük) + kutu ayrı halka
                    var L = d.Parts[0]; var R = d.Parts[1]; var C = d.Parts[2];
                    string pods = "Sol " + (L.Percent >= 0 ? L.Percent + "%" + (L.Charging ? " (şarjda)" : "") : "—") + ", Sağ " + (R.Percent >= 0 ? R.Percent + "%" + (R.Charging ? " (şarjda)" : "") : "—");
                    list.Add(new Cell { Name = d.Name, Kind = "earbuds", Icon = d.Icon, Pct = d.Percent, Charging = d.Charging, Status = d.Name + " — " + pods + (d.Detail.Length > 0 ? " · " + d.Detail : "") });
                    if (C.Percent >= 0)
                        list.Add(new Cell { Name = "Kutu", Kind = "case", Icon = d.Icon.Length > 0 ? d.Icon + "-case" : "", Pct = C.Percent, Charging = C.Charging, Status = "AirPods kutusu — " + (C.Charging ? "şarj oluyor" : "pille çalışıyor") });
                    continue;
                }
                list.Add(new Cell { Name = Short(d.Name), Kind = d.Kind, Icon = d.Icon, Pct = d.Percent, Charging = d.Charging && d.Connected, Full = d.Full && d.Connected, Dim = !d.Connected, Status = StatusText(d) });
            }
            cells = list;
            int rows = Math.Max(1, (cells.Count + Cols - 1) / Cols);
            LH = HeadH + rows * CellH + FootH;
            ApplySize();
            if (hover >= cells.Count) hover = -1; // live updates must not drop the hovered cell's details
            Invalidate();
        }

        public void ShowNear(Point cursor)
        {
            // The process is per-monitor DPI aware: size the window for the monitor it opens on.
            S = Dpi.ForPoint(cursor);
            int w = (int)Math.Ceiling(LW * S), h = (int)Math.Ceiling(LH * S), m = (int)(8 * S);
            var wa = Screen.FromPoint(cursor).WorkingArea;
            int x = Math.Min(Math.Max(cursor.X - w / 2, wa.Left + m), wa.Right - w - m);
            int y = wa.Bottom - h - m;
            if (cursor.Y < wa.Top + 50) y = wa.Top + m;
            SetBounds(x, y, w, h);
            Show(); Activate();
        }

        void ApplySize() { Size = new Size((int)Math.Ceiling(LW * S), (int)Math.Ceiling(LH * S)); }

        protected override void OnPaint(PaintEventArgs e) { e.Graphics.ScaleTransform(S, S); PaintTo(e.Graphics); }

        // Logical size for the --preview renderer.
        public Size LogicalSize { get { return new Size(LW, LH); } }

        public void PaintTo(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (var pen = new Pen(Color.FromArgb(62, 62, 64))) g.DrawRectangle(pen, 0, 0, LW - 1, LH - 1);
            using (var b = new SolidBrush(Color.White)) g.DrawString("Piller", fHead, b, Pad - 2, 12);
            var gray = Color.FromArgb(152, 152, 157);
            if (cells.Count == 0)
                using (var b = new SolidBrush(gray)) g.DrawString("Cihaz bulunamadı / taranıyor…", fFoot, b, Pad, HeadH + 40);

            float cw = (LW - 2f * Pad) / Cols;
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                float cx = Pad + (i % Cols) * cw + cw / 2, top = HeadH + (i / Cols) * CellH;
                var ring = new RectangleF(cx - Ring / 2f, top + 4, Ring, Ring);
                c.Hit = new RectangleF(cx - cw / 2, top, cw, CellH);
                if (i == hover) using (var b = new SolidBrush(Color.FromArgb(38, 38, 40))) g.FillRectangle(b, c.Hit.X + 2, c.Hit.Y, c.Hit.Width - 4, c.Hit.Height - 6);

                Color col = c.Dim ? Color.FromArgb(90, 90, 92) : c.Charging || c.Full ? Gfx.Green : Gfx.PctColor(c.Pct);
                using (var b = new SolidBrush(Inner)) g.FillEllipse(b, ring);
                float sw = 5f; var rr = RectangleF.Inflate(ring, -sw / 2, -sw / 2);
                using (var pen = new Pen(Track, sw)) g.DrawEllipse(pen, rr);
                if (c.Pct > 0)
                    using (var pen = new Pen(col, sw) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawArc(pen, rr, -90, 360f * Math.Min(c.Pct, 100) / 100f);

                var gr = RectangleF.Inflate(ring, -Ring * 0.24f, -Ring * 0.24f);
                Glyphs.Draw(g, c.Icon, c.Kind, gr, c.Dim ? Color.FromArgb(110, 110, 112) : Color.White, Inner);

                // şarj rozeti: halkanın tepesinde şimşek / doluysa fiş
                if (c.Charging || c.Full)
                {
                    var badge = new RectangleF(cx - 9, ring.Y - 7, 18, 18);
                    using (var b = new SolidBrush(Bg)) g.FillEllipse(b, badge);
                    if (c.Charging) Gfx.BoltShape(g, RectangleF.Inflate(badge, -4.5f, -2.5f), Gfx.Bolt, Bg);
                    else Gfx.Plug(g, RectangleF.Inflate(badge, -4f, -4f), Gfx.Green, Bg);
                }

                string pct = c.Pct >= 0 ? c.Pct + "%" : "—";
                var fmt = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
                using (var b = new SolidBrush(c.Dim ? gray : Color.White)) g.DrawString(pct, fPct, b, new RectangleF(cx - cw / 2, ring.Bottom + 4, cw, 20), fmt);
                using (var b = new SolidBrush(gray)) g.DrawString(c.Name, fName, b, new RectangleF(cx - cw / 2 + 2, ring.Bottom + 24, cw - 4, 16), fmt);
            }

            // alt satır: üzerine gelinen cihazın durumu, yoksa güncelleme saati
            using (var pen = new Pen(Color.FromArgb(48, 48, 50))) g.DrawLine(pen, Pad, LH - FootH, LW - Pad, LH - FootH);
            float footW = LW - 2 * Pad + 4;
            if (UpdateLabel != null)
            {
                // Update link at the right end of the footer.
                var lf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
                float lw = g.MeasureString(UpdateLabel, fLink).Width + 4;
                updHit = new RectangleF(LW - Pad - lw, LH - FootH, lw + 2, FootH);
                using (var b = new SolidBrush(Gfx.Blue)) g.DrawString(UpdateLabel, fLink, b, new RectangleF(updHit.X, updHit.Y, lw, FootH), lf);
                footW -= lw + 8;
            }
            string foot = hover >= 0 && hover < cells.Count ? cells[hover].Status
                        : (UpdatedAt == DateTime.MinValue ? "taranıyor…" : "güncellendi " + UpdatedAt.ToString("HH:mm") + " · ayrıntı için simgenin üzerine gel");
            var ff = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
            using (var b = new SolidBrush(gray)) g.DrawString(foot, fFoot, b, new RectangleF(Pad - 2, LH - FootH, footW, FootH), ff);
        }
    }

    // ------------------------------------------------------------------ anlık güncelleme: olaylar
    // Optional event log for checking how fast changes show up: PilMonitor.exe --trace <file>
    public static class TraceLog
    {
        public static string File;
        public static void Write(string s)
        {
            if (File == null) return;
            try { lock (typeof(TraceLog)) System.IO.File.AppendAllText(File, DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n"); } catch { }
        }
    }

    // Windows tells us when any device interface appears or disappears (USB cable in/out, Bluetooth device
    // connects, dongle plugged). A message-only window: no polling, no CPU while idle.
    public class DeviceEvents : NativeWindow
    {
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr RegisterDeviceNotification(IntPtr h, IntPtr filter, int flags);
        [StructLayout(LayoutKind.Sequential)]
        struct DEV_BROADCAST_DEVICEINTERFACE { public int dbcc_size, dbcc_devicetype, dbcc_reserved; public Guid dbcc_classguid; public short dbcc_name; }
        const int WM_DEVICECHANGE = 0x0219, DBT_DEVICEARRIVAL = 0x8000, DBT_DEVICEREMOVECOMPLETE = 0x8004, DBT_DEVTYP_DEVICEINTERFACE = 5;
        const int DEVICE_NOTIFY_WINDOW_HANDLE = 0, DEVICE_NOTIFY_ALL_INTERFACE_CLASSES = 4;

        /// <summary>Raised on the UI thread with the interface path and true for arrival.</summary>
        public event Action<string, bool> Changed;

        public DeviceEvents()
        {
            CreateHandle(new CreateParams { Parent = new IntPtr(-3) }); // HWND_MESSAGE
            var f = new DEV_BROADCAST_DEVICEINTERFACE(); f.dbcc_size = Marshal.SizeOf(f); f.dbcc_devicetype = DBT_DEVTYP_DEVICEINTERFACE;
            IntPtr p = Marshal.AllocHGlobal(f.dbcc_size);
            try
            {
                Marshal.StructureToPtr(f, p, false);
                var r = RegisterDeviceNotification(Handle, p, DEVICE_NOTIFY_WINDOW_HANDLE | DEVICE_NOTIFY_ALL_INTERFACE_CLASSES);
                TraceLog.Write(r != IntPtr.Zero ? "cihaz olayları dinleniyor" : "cihaz olayları kaydı başarısız: " + Marshal.GetLastWin32Error());
            }
            finally { Marshal.FreeHGlobal(p); }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_DEVICECHANGE)
            {
                int ev = m.WParam.ToInt32();
                if ((ev == DBT_DEVICEARRIVAL || ev == DBT_DEVICEREMOVECOMPLETE) && m.LParam != IntPtr.Zero && Marshal.ReadInt32(m.LParam, 4) == DBT_DEVTYP_DEVICEINTERFACE)
                {
                    string name = "";
                    try { name = Marshal.PtrToStringUni(IntPtr.Add(m.LParam, 28)) ?? ""; } catch { }
                    var h = Changed; if (h != null) try { h(name, ev == DBT_DEVICEARRIVAL); } catch { }
                }
            }
            base.WndProc(ref m);
        }
    }

    // Keeps a read-only handle on the few vendor interfaces that announce changes by themselves
    // (Logitech receiver: device connected / HID++ notifications such as battery or charging changes;
    // Arctis dongle: status reports). Reads use overlapped I/O, so no thread waits while nothing happens.
    // Answers to queries (ours or the vendor app's) are filtered out; an interface that keeps talking
    // anyway is muted for 30 minutes, so it can never turn into constant polling.
    public class HidListeners
    {
        class L { public string Path, Source; public FileStream Fs; public byte[] Buf; public Func<byte[], bool> IsEvent; public volatile bool Dead; public int Hits; public DateTime Window; }
        readonly Dictionary<string, L> open = new Dictionary<string, L>();
        readonly Dictionary<string, DateTime> mutedUntil = new Dictionary<string, DateTime>();
        readonly Action<string, byte[]> onEvent;
        const int MaxHits = 40; // per 5 minutes per interface

        public HidListeners(Action<string, byte[]> onEvent) { this.onEvent = onEvent; }

        public void Sync(List<HidInfo> hids)
        {
            var want = new Dictionary<string, L>();
            foreach (var hi in hids)
            {
                string path = hi.Path;
                // Only battery / wake notifications count (DPI or profile notifications are ignored), see Logitech.IsBatteryEvent.
                if (hi.Vid == 0x046D && hi.UsagePage == 0xFF00 && hi.Usage == 0x02 && hi.InLen >= 7)
                    want[hi.Path] = new L { Path = hi.Path, Source = "logi", Buf = new byte[hi.InLen], IsEvent = b => Logitech.IsBatteryEvent(path, b) };
                else if (hi.Vid == 0x1038 && hi.Pid == 0x227E && hi.UsagePage == 0xFFC0 && hi.InLen >= 2)
                    want[hi.Path] = new L { Path = hi.Path, Source = "ss", Buf = new byte[hi.InLen], IsEvent = b => b.Length > 1 && b[1] != 0xB0 };
            }
            lock (open)
            {
                foreach (var k in open.Keys.ToList())
                    if (!want.ContainsKey(k) || open[k].Dead) { Close(open[k]); open.Remove(k); }
                foreach (var kv in want)
                {
                    DateTime mu;
                    if (open.ContainsKey(kv.Key) || (mutedUntil.TryGetValue(kv.Key, out mu) && mu > DateTime.UtcNow)) continue;
                    if (Open(kv.Value)) open[kv.Key] = kv.Value;
                }
            }
        }

        public int Count { get { lock (open) return open.Values.Count(l => !l.Dead); } }

        bool Open(L l)
        {
            try
            {
                var h = Hid.CreateFile(l.Path, 0x80000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero); // GENERIC_READ, overlapped
                if (h.IsInvalid) { h.Dispose(); return false; }
                l.Fs = new FileStream(h, FileAccess.Read, 1, true);
                l.Window = DateTime.UtcNow;
                TraceLog.Write("dinleniyor: " + l.Source);
                Next(l);
                return !l.Dead;
            }
            catch { return false; }
        }

        void Next(L l)
        {
            while (!l.Dead)
            {
                IAsyncResult ar;
                try { ar = l.Fs.BeginRead(l.Buf, 0, l.Buf.Length, a => { if (!a.CompletedSynchronously && Done(l, a)) Next(l); }, null); }
                catch { l.Dead = true; return; }
                if (!ar.CompletedSynchronously || !Done(l, ar)) return;
            }
        }

        bool Done(L l, IAsyncResult a)
        {
            int n;
            try { n = l.Fs.EndRead(a); } catch { l.Dead = true; return false; }
            if (n <= 0) { l.Dead = true; return false; }
            var b = new byte[n]; Array.Copy(l.Buf, b, n);
            if (!l.IsEvent(b)) return true;
            if ((DateTime.UtcNow - l.Window).TotalMinutes > 5) { l.Window = DateTime.UtcNow; l.Hits = 0; }
            if (++l.Hits > MaxHits)
            {
                TraceLog.Write("çok konuşuyor, 30 dk susturuldu: " + l.Source);
                lock (open) mutedUntil[l.Path] = DateTime.UtcNow.AddMinutes(30);
                Close(l); return false;
            }
            try { onEvent(l.Source, b); } catch { }
            return true;
        }

        static void Close(L l)
        {
            l.Dead = true;
            try { if (l.Fs != null) l.Fs.Dispose(); } catch { }
        }

        public void CloseAll() { lock (open) { foreach (var l in open.Values) Close(l); open.Clear(); } }
    }

    // ------------------------------------------------------------------ tepsi
    public class TrayApp : ApplicationContext
    {
        const int LowThreshold = 20;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "PilMonitor";
        NotifyIcon tray; Popup popup; Monitor mon = new Monitor();
        System.Threading.Timer poll; Control ui;
        HashSet<string> warned = new HashSet<string>();
        Dictionary<string, bool> wasCharging = new Dictionary<string, bool>();
        IntPtr lastIcon = IntPtr.Zero;
        ToolStripMenuItem autoItem;

        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public TrayApp()
        {
            ui = new Control(); ui.CreateControl();
            popup = new Popup();
            var menu = new ContextMenuStrip();
            menu.Items.Add("Göster", null, (s, e) => ShowPopup(Cursor.Position));
            menu.Items.Add("Şimdi yenile", null, (s, e) => { mon.AirPods.Burst(20000); mon.InvalidateHid(); Logitech.ForceScan(); Kick(); });
            autoItem = new ToolStripMenuItem("Windows ile başlat", null, (s, e) => ToggleAutostart());
            autoItem.Checked = IsAutostart();
            menu.Items.Add(autoItem);
            // Taskbar badge per screen (Windows shows tray icons only on the primary screen's taskbar).
            var screensItem = new ToolStripMenuItem("Görev çubuğunda simge");
            screensItem.DropDownItems.Add("(ekranlar)");
            screensItem.DropDownOpening += (s, e) => FillScreens(screensItem);
            menu.Items.Add(screensItem);
            menu.Items.Add(new ToolStripSeparator());
            updItem = new ToolStripMenuItem("Güncellemeleri denetle", null, (s, e) => OnUpdateItem());
            menu.Items.Add(updItem);
            var verItem = new ToolStripMenuItem("Sürüm " + Updater.Current) { Enabled = false };
            menu.Items.Add(verItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Çıkış", null, (s, e) => Quit());
            this.menu = menu;
            tray = new NotifyIcon();
            tray.ContextMenuStrip = menu; tray.Text = "Pil durumu — taranıyor…";
            SetIcon(-1, false);
            tray.Visible = true;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) ShowPopup(Cursor.Position); };
            tray.BalloonTipClicked += (s, e) => { if (balloonIsUpdate) OnUpdateItem(); };
            popup.UpdateClicked += OnUpdateItem;

            badges = new Badges();
            badges.LeftClick += p => ShowPopup(p);
            badges.RightClick += p => { menu.Show(p); };

            // Update check: shortly after start, then every 6 hours.
            updTimer = new System.Threading.Timer(_ => CheckUpdate(false), null, 30000, 6 * 3600 * 1000);

            // Every refresh, whatever asked for it, ends here.
            mon.Changed += () =>
            {
                var list = mon.Current;
                TraceLog.Write("yenilendi " + mon.LastMs + " ms: " + string.Join(", ", list.Where(d => d.Connected).Select(d => Short(d.Name) + " " + d.Percent + (d.Charging ? "⚡" : d.Full ? "🔌" : ""))));
                try { ui.BeginInvoke(new Action(() => Apply(list))); } catch { }
            };
            // AirPods: the list is redrawn as soon as a broadcast carries a different value.
            mon.AirPods.Changed += () => { TraceLog.Write("airpods yayını değişti"); mon.Request(Monitor.Compose); };
            try { mon.AirPods.Start(); } catch { }

            // Plug/unplug and Bluetooth connect: refresh right away (and once more when the device has settled).
            listeners = new HidListeners(OnListenerEvent);
            mon.HidEnumerated += h => listeners.Sync(h);
            settle1 = new System.Threading.Timer(_ => mon.Request(), null, Timeout.Infinite, Timeout.Infinite);
            settle2 = new System.Threading.Timer(_ => mon.Request(), null, Timeout.Infinite, Timeout.Infinite);
            try { devices = new DeviceEvents(); devices.Changed += OnDeviceChange; } catch { }

            // Background check. Charging/connection changes arrive through the events above, so this only
            // has to follow slow percentage changes.
            poll = new System.Threading.Timer(_ => mon.Request(), null, 1000, 60000);
            // While the window is open, keep it live.
            live = new System.Windows.Forms.Timer { Interval = 4000 };
            live.Tick += (s, e) => mon.Request();
            popup.VisibleChanged += (s, e) => { if (popup.Visible) live.Start(); else live.Stop(); };
        }

        DeviceEvents devices; HidListeners listeners;
        System.Threading.Timer settle1, settle2; System.Windows.Forms.Timer live;
        readonly Dictionary<string, System.Threading.Timer> sourceTimers = new Dictionary<string, System.Threading.Timer>();

        void OnDeviceChange(string path, bool arrived)
        {
            TraceLog.Write((arrived ? "takıldı: " : "çıkarıldı: ") + path);
            mon.InvalidateHid();
            settle1.Change(700, Timeout.Infinite);   // many interface events come in a row: one refresh after they stop
            settle2.Change(5000, Timeout.Infinite);  // e.g. a Bluetooth pad sends its first full report a few seconds later
            // A Bluetooth device connected (AirPods to this PC, for example): a short BLE look, at most once a minute.
            if (arrived && path.IndexOf("BTH", StringComparison.OrdinalIgnoreCase) >= 0 && (DateTime.UtcNow - mon.AirPods.LastBurst).TotalSeconds > 60)
                mon.AirPods.Burst(15000);
        }

        void OnListenerEvent(string source, byte[] report)
        {
            TraceLog.Write("olay " + source + ": " + BitConverter.ToString(report, 0, Math.Min(report.Length, 8)));
            if (source == "logi" && report[0] == 0x10 && report[2] == 0x41) Logitech.ForceScan();
            // Events often come in small bursts: one refresh of that source shortly after the last one.
            System.Threading.Timer t;
            lock (sourceTimers)
            {
                if (!sourceTimers.TryGetValue(source, out t))
                {
                    string src = source;
                    t = new System.Threading.Timer(_ => mon.Request(src), null, Timeout.Infinite, Timeout.Infinite);
                    sourceTimers[source] = t;
                }
            }
            t.Change(300, Timeout.Infinite);
        }

        void Kick() { mon.Request(); }

        void ShowPopup(Point at)
        {
            // The click that closed the window (focus left it for the tray / badge) must not open it again.
            if (!popup.Visible && (DateTime.Now - popup.HiddenAt).TotalMilliseconds < 300) return;
            popup.SetItems(mon.Current);
            popup.ShowNear(at);
            mon.AirPods.Burst(20000);
            Kick();
        }

        // ---- görev çubuğu simgesi (ekran seçimi)
        ContextMenuStrip menu; Badges badges;

        void FillScreens(ToolStripMenuItem parent)
        {
            parent.DropDownItems.Clear();
            int n = 0;
            foreach (var sc in Screen.AllScreens.OrderBy(x => x.Bounds.X))
            {
                n++;
                string dev = sc.DeviceName;
                bool hasBar = TaskbarBadge.FindBar(dev) != IntPtr.Zero;
                string label = "Ekran " + n + (sc.Primary ? " (ana)" : "") + (hasBar ? "" : " — görev çubuğu yok");
                var it = new ToolStripMenuItem(label, null, (s, e) => badges.Toggle(dev)) { Checked = badges.IsOn(dev), Enabled = hasBar || badges.IsOn(dev) };
                parent.DropDownItems.Add(it);
            }
            parent.DropDownItems.Add(new ToolStripSeparator());
            parent.DropDownItems.Add(new ToolStripMenuItem("Simgeyi görev çubuğunda sürükleyerek yerini değiştirebilirsiniz") { Enabled = false });
        }

        // ---- güncelleme
        ToolStripMenuItem updItem; System.Threading.Timer updTimer; bool balloonIsUpdate, updating, updNotified;

        void ShowBalloon(string title, string text, ToolTipIcon icon, bool isUpdate)
        {
            balloonIsUpdate = isUpdate;
            tray.ShowBalloonTip(isUpdate ? 10000 : 8000, title, text, icon);
        }

        void CheckUpdate(bool manual)
        {
            string err = null;
            try { Updater.Check(); } catch (Exception e) { err = e.Message; }
            try { ui.BeginInvoke(new Action(() => OnChecked(manual, err))); } catch { }
        }

        void OnChecked(bool manual, string err)
        {
            if (Updater.Available)
            {
                updItem.Text = "Güncelle → sürüm " + Updater.Latest;
                updItem.Font = new Font(updItem.Font, FontStyle.Bold);
                popup.UpdateLabel = "Güncelle ↑";
                popup.Invalidate();
                if (!updNotified || manual)
                {
                    updNotified = true;
                    ShowBalloon("Güncelleme var", "PilMonitor " + Updater.Latest + " hazır. Kurmak için buraya ya da menüdeki Güncelle'ye tıklayın.", ToolTipIcon.Info, true);
                }
            }
            else if (manual)
            {
                if (err != null) ShowBalloon("Güncelleme denetlenemedi", "İnternet bağlantısını kontrol edin. (" + err + ")", ToolTipIcon.Warning, false);
                else ShowBalloon("Güncel", "En son sürümü kullanıyorsunuz (" + Updater.Current + ").", ToolTipIcon.Info, false);
            }
        }

        void OnUpdateItem()
        {
            if (updating) return;
            if (!Updater.Available)
            {
                updItem.Text = "Denetleniyor…";
                ThreadPool.QueueUserWorkItem(_ => { CheckUpdate(true); try { ui.BeginInvoke(new Action(() => { if (!Updater.Available) updItem.Text = "Güncellemeleri denetle"; })); } catch { } });
                return;
            }
            updating = true;
            updItem.Enabled = false;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Updater.Install(msg => { try { ui.BeginInvoke(new Action(() => { updItem.Text = msg; tray.Text = "PilMonitor — " + msg; })); } catch { } });
                    ui.BeginInvoke(new Action(Quit));   // the new exe waits for this one to exit, then takes its place
                }
                catch (Exception e)
                {
                    string m = e.Message;
                    try
                    {
                        ui.BeginInvoke(new Action(() =>
                        {
                            updating = false; updItem.Enabled = true; updItem.Text = "Güncelle → sürüm " + Updater.Latest;
                            ShowBalloon("Güncelleme başarısız", (m.Length > 200 ? m.Substring(0, 200) : m) + "\nEski sürüm çalışmaya devam ediyor.", ToolTipIcon.Error, false);
                        }));
                    }
                    catch { }
                }
            });
        }

        void Apply(List<DeviceStatus> list)
        {
            popup.UpdatedAt = DateTime.Now;
            popup.SetItems(list);
            var live = list.Where(d => d.Connected && d.Percent >= 0).ToList();
            int min = live.Count > 0 ? live.Min(d => d.Percent) : -1;
            bool minCharging = live.Count > 0 && live.Where(d => d.Percent == min).All(d => d.Charging);
            SetIcon(min, minCharging);
            var tip = string.Join("\n", live.Select(d => Short(d.Name) + " " + d.Percent + "%" + (d.Charging ? " ⚡" : d.Full ? " 🔌" : "")));

            // Şarj tamamlandı bildirimi (şarj oluyor → dolu geçişinde bir kez)
            foreach (var d in list)
            {
                bool was;
                if (!d.Connected) continue; // remembered values must not trigger notifications
                if (d.Full && wasCharging.TryGetValue(d.Key, out was) && was)
                    ShowBalloon("Şarj tamamlandı", d.Name + " doldu, kabloyu çıkarabilirsin.", ToolTipIcon.Info, false);
                wasCharging[d.Key] = d.Charging;
            }
            if (tip.Length == 0) tip = "Pil durumu: bağlı cihaz yok";
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;

            foreach (var d in live)
            {
                if (d.Percent <= LowThreshold && !d.Charging)
                {
                    if (warned.Add(d.Key))
                        ShowBalloon("Pil azaldı: " + d.Name, d.Name + " %" + d.Percent + " — şarja takmayı unutma.", ToolTipIcon.Warning, false);
                }
                else if (d.Percent > LowThreshold + 5 || d.Charging) warned.Remove(d.Key);
            }
        }

        static string Short(string n)
        {
            n = n.Replace("Logitech ", "").Replace(" LIGHTSPEED", "").Replace("Arctis Nova 7 Gen 2", "Arctis").Replace("ttec ", "");
            return n.Length > 12 ? n.Substring(0, 12) : n;
        }

        int iconPct = -2; bool iconCharging;
        void SetIcon(int pct, bool charging)
        {
            if (pct == iconPct && charging == iconCharging) return; // refreshes are frequent; redraw only on change
            iconPct = pct; iconCharging = charging;
            if (badges != null) badges.SetState(pct, charging);
            int sz = Math.Max(16, SystemInformation.SmallIconSize.Width);
            using (var bmp = DrawIcon(sz, pct, charging))
            {
                IntPtr h = bmp.GetHicon();
                tray.Icon = Icon.FromHandle(h);
                if (lastIcon != IntPtr.Zero) DestroyIcon(lastIcon);
                lastIcon = h;
            }
        }

        // Tray icon and taskbar badge: ring of the lowest battery, its number (or a bolt while charging) inside.
        public static Bitmap DrawIcon(int sz, int pct, bool charging)
        {
            var bmp = new Bitmap(sz, sz, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);
                Color c = pct < 0 ? Color.FromArgb(150, 150, 150) : pct <= 20 ? Color.FromArgb(232, 72, 85) : pct <= 40 ? Color.FromArgb(240, 170, 50) : Color.FromArgb(80, 200, 120);
                using (var b = new SolidBrush(Color.FromArgb(230, 25, 25, 25))) g.FillEllipse(b, 0, 0, sz - 1, sz - 1);
                using (var p = new Pen(c, Math.Max(2f, sz / 9f)))
                {
                    float inset = p.Width / 2 + 0.5f;
                    var rect = new RectangleF(inset, inset, sz - 1 - 2 * inset, sz - 1 - 2 * inset);
                    if (pct >= 0) g.DrawArc(p, rect, -90, 360f * Math.Max(pct, 3) / 100f);
                    else g.DrawEllipse(p, rect);
                }
                if (charging)
                {
                    // Şarjda: rakam yerine büyük şimşek
                    Gfx.BoltShape(g, new RectangleF(sz * 0.26f, sz * 0.16f, sz * 0.48f, sz * 0.68f), Gfx.Bolt, Color.FromArgb(25, 25, 25));
                }
                else
                {
                    string t = pct < 0 ? "?" : pct >= 100 ? "F" : pct.ToString();
                    using (var f = new Font("Segoe UI", sz * (t.Length > 1 ? 0.40f : 0.50f), FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var b = new SolidBrush(Color.White))
                    {
                        var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                        g.DrawString(t, f, b, new RectangleF(0, 0.5f, sz, sz), fmt);
                    }
                }
            }
            return bmp;
        }

        static bool IsAutostart()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null;
        }

        void ToggleAutostart()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (IsAutostart()) k.DeleteValue(RunName, false);
                else k.SetValue(RunName, "\"" + Application.ExecutablePath + "\"");
            }
            autoItem.Checked = IsAutostart();
        }

        void Quit()
        {
            try { listeners.CloseAll(); } catch { }
            try { if (devices != null) devices.DestroyHandle(); } catch { }
            try { if (badges != null) badges.Dispose(); } catch { }
            tray.Visible = false; tray.Dispose();
            ExitThread();
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length > 1 && args[0] == "--preview")
            {
                // Önizleme: örnek verilerle açılır pencereyi PNG'ye çiz (2x ölçek).
                Func<string, string, int, bool, bool, DeviceStatus> mk = (n, k, p, ch, full) =>
                {
                    var d = new DeviceStatus(); d.Name = n; d.Kind = k; d.Percent = p; d.Charging = ch; d.Full = full; d.Connected = true; d.Key = n; return d;
                };
                var l = new List<DeviceStatus>();
                var m = mk("Logitech G309 LIGHTSPEED", "mouse", 80, false, false); m.Rechargeable = false; m.Icon = "g309"; l.Add(m);
                var kb = mk("Attack Shark X82 Pro HE", "keyboard", 73, false, false); kb.Icon = "x82-pro-he"; l.Add(kb);
                var hs = mk("Arctis Nova 7 Gen 2", "headset", 57, true, false); hs.Icon = "arctis-nova7"; l.Add(hs);
                var ds = mk("DualSense", "pad", 5, true, false); ds.Icon = "dualsense"; ds.Connected = false; ds.Remembered = true; ds.Detail = "kapalı · son okuma 22:55, şarjdaydı"; l.Add(ds);
                var ap = mk("AirPods Pro 2", "earbuds", 90, false, false); ap.Icon = "airpods-pro2";
                ap.Parts.Add(new SubBattery("Sol", 90, false)); ap.Parts.Add(new SubBattery("Sağ", 100, false)); ap.Parts.Add(new SubBattery("Kutu", 60, true));
                l.Add(ap);
                var gd = mk("Game Deck", "deck", 55, false, false); gd.Icon = "gamedeck"; gd.ChargeKnown = false; l.Add(gd);
                var sp = mk("ttec Dynamite Quattro", "speaker", 80, false, false); sp.ChargeKnown = false; l.Add(sp);
                var pop = new Popup(); pop.UpdatedAt = DateTime.Now; pop.SetItems(l);
                using (var bmp = new Bitmap(pop.LogicalSize.Width * 2, pop.LogicalSize.Height * 2))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.ScaleTransform(2, 2);
                    g.Clear(Color.FromArgb(28, 28, 30));
                    pop.PaintTo(g);
                    bmp.Save(args[1], System.Drawing.Imaging.ImageFormat.Png);
                }
                return;
            }
            if (args.Length > 0 && args[0] == "--dump")
            {
                // Test: 35 sn AirPods dinle, tüm cihazları oku, dosyaya yaz.
                var mon = new Monitor();
                try { mon.AirPods.Start(); } catch (Exception ex) { File.AppendAllText(args[1], "BLE: " + ex.Message + "\r\n"); }
                Thread.Sleep(35000);
                var t0 = DateTime.Now; mon.Refresh(); var dur = DateTime.Now - t0;
                string first; lock (mon.Timings) first = string.Join(" ", mon.Timings.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).Select(kv => kv.Key + "=" + kv.Value));
                File.AppendAllText(args[1], "ilk tur kaynaklar (ms): " + first + "\r\n");
                var t1 = DateTime.Now; mon.Refresh(); var dur2 = DateTime.Now - t1; // second pass: what a routine refresh costs
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("sure: " + (int)dur.TotalMilliseconds + " ms (ikinci: " + (int)dur2.TotalMilliseconds + " ms), apple ads: " + mon.AirPods.AppleAds + ", ble: " + (mon.AirPods.LastError ?? "ok"));
                lock (mon.Timings) sb.AppendLine("kaynaklar (ms): " + string.Join(" ", mon.Timings.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).Select(kv => kv.Key + "=" + kv.Value)));
                foreach (var d in mon.Current)
                    sb.AppendLine(string.Format("{0,-28} %{1,-4} sarj={2} bagli={3} {4}", d.Name, d.Percent, d.Charging, d.Connected, d.Detail));
                File.AppendAllText(args[1], sb.ToString(), System.Text.Encoding.UTF8);
                return;
            }
            if (args.Length > 3 && args[0] == "--apply-update")
            {
                // Started by the old version after it built this one: replace it, then start the installed copy.
                int pid; int.TryParse(args[3], out pid);
                Updater.Apply(args[1], args[2], pid);
                return;
            }
            if (args.Length > 0 && args[0] == "--update")
            {
                // Command-line update (for scripts / agents): --update [force]. The result goes to guncelleme\son-guncelleme.txt.
                Updater.RunFromCommandLine(args.Length > 1 && args[1] == "force");
                return;
            }
            if (args.Length > 1 && args[0] == "--trace") TraceLog.File = args[1];
            bool created;
            using (var m = new Mutex(true, "PilMonitor_tek_kopya", out created))
            {
                if (!created) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp());
            }
        }
    }
}