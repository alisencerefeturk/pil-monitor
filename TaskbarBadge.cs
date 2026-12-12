// PilMonitor — görev çubuğu simgesi (ikinci ekran) ve ekran ölçeği yardımcıları.
// Windows 11 tepsi simgelerini yalnız ana ekranın görev çubuğunda gösterir. Başka bir ekranda simge isteyen kullanıcı için
// küçük bir pencere o ekranın görev çubuğunun (Shell_SecondaryTrayWnd) içine, saatin soluna yerleştirilir.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PilMonitor
{
    // ------------------------------------------------------------------ DPI
    public static class Dpi
    {
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type, out uint dpiX, out uint dpiY);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        // Scale of the monitor under a point (1.0 = 100 %).
        public static float ForPoint(Point p)
        {
            try
            {
                var m = MonitorFromPoint(new POINT { X = p.X, Y = p.Y }, 2 /* MONITOR_DEFAULTTONEAREST */);
                uint x, y;
                if (GetDpiForMonitor(m, 0 /* MDT_EFFECTIVE_DPI */, out x, out y) == 0 && x > 0) return x / 96f;
            }
            catch { }
            return 1f;
        }

        public static float ForWindow(IntPtr h)
        {
            try { uint d = GetDpiForWindow(h); if (d > 0) return d / 96f; } catch { }
            return 1f;
        }
    }

    // ------------------------------------------------------------------ ayarlar (%APPDATA%\PilMonitor\ayarlar.txt, anahtar=değer)
    public static class Settings
    {
        static readonly string File_ = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PilMonitor", "ayarlar.txt");
        static Dictionary<string, string> map;

        static void Load()
        {
            if (map != null) return;
            map = new Dictionary<string, string>();
            try
            {
                if (File.Exists(File_))
                    foreach (var line in File.ReadAllLines(File_))
                    {
                        int i = line.IndexOf('=');
                        if (i > 0) map[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                    }
            }
            catch { }
        }

        public static string Get(string key, string def)
        {
            Load(); string v; return map.TryGetValue(key, out v) ? v : def;
        }

        public static void Set(string key, string value)
        {
            Load();
            if (value == null) map.Remove(key); else map[key] = value;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(File_));
                File.WriteAllLines(File_, map.Select(kv => kv.Key + "=" + kv.Value).ToArray(), System.Text.Encoding.UTF8);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ görev çubuğu simgesi
    // A layered child window inside another process's taskbar. Explorer destroys it when it restarts; Badges.Check()
    // recreates it. Left click opens the popup on that screen, right click the tray menu, dragging moves it along the bar.
    public class TaskbarBadge : NativeWindow
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT e);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, IntPtr pptDst, ref SIZE size, IntPtr src, ref POINT pptSrc, int key, ref BLENDFUNCTION blend, int flags);

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)] struct TRACKMOUSEEVENT { public int Size; public uint Flags; public IntPtr Hwnd; public uint Hover; }

        const int WS_CHILD = 0x40000000, WS_VISIBLE = 0x10000000, WS_CLIPSIBLINGS = 0x04000000, WS_EX_LAYERED = 0x80000, WS_EX_TOOLWINDOW = 0x80;
        const int WM_LBUTTONDOWN = 0x201, WM_LBUTTONUP = 0x202, WM_RBUTTONUP = 0x205, WM_MOUSEMOVE = 0x200, WM_MOUSELEAVE = 0x2A3, WM_NCDESTROY = 0x82;
        const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40, GW_CHILD = 5;

        public readonly string Screen;   // \\.\DISPLAY2
        public IntPtr Bar { get; private set; }
        public event Action<Point> LeftClick, RightClick;
        public event Action Moved;
        public int Offset;               // logical px between the badge's right edge and the default anchor (dragging changes it)

        int pct = -1; bool charging, hover, down, dragging; int downX, downOffset;
        RECT barRect; float scale = 1f; int w, h, x;

        public TaskbarBadge(string screen, int offset) { Screen = screen; Offset = offset; }

        // Taskbar on the given screen: the primary one is Shell_TrayWnd, the others Shell_SecondaryTrayWnd.
        public static IntPtr FindBar(string screen)
        {
            var all = new List<IntPtr>();
            var p = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (p != IntPtr.Zero) all.Add(p);
            IntPtr s = IntPtr.Zero;
            while ((s = FindWindowEx(IntPtr.Zero, s, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) all.Add(s);
            foreach (var b in all)
            {
                RECT r;
                if (!IsWindowVisible(b) || !GetWindowRect(b, out r) || r.Right - r.Left < 100) continue;
                var sc = System.Windows.Forms.Screen.FromRectangle(Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom));
                if (sc.DeviceName == screen) return b;
            }
            return IntPtr.Zero;
        }

        public bool Alive { get { return Handle != IntPtr.Zero && IsWindow(Bar); } }

        public bool Create()
        {
            Bar = FindBar(Screen);
            if (Bar == IntPtr.Zero) return false;
            var cp = new CreateParams { Caption = "PilMonitor", Parent = Bar, Style = WS_CHILD | WS_VISIBLE | WS_CLIPSIBLINGS, ExStyle = WS_EX_LAYERED | WS_EX_TOOLWINDOW, Width = 1, Height = 1 };
            try { CreateHandle(cp); } catch { return false; }
            Layout(true);
            return Handle != IntPtr.Zero;
        }

        public void Destroy() { try { if (Handle != IntPtr.Zero) DestroyHandle(); } catch { } }

        // Default anchor: left of the notification area on the primary bar; on secondary bars (clock only) a fixed gap.
        int Anchor(RECT r)
        {
            var tn = FindWindowEx(Bar, IntPtr.Zero, "TrayNotifyWnd", null);
            RECT n;
            if (tn != IntPtr.Zero && GetWindowRect(tn, out n) && n.Right - n.Left > 20 && n.Left > r.Left) return n.Left - r.Left;
            return (r.Right - r.Left) - (int)(132 * scale);
        }

        // Called on a timer too: follows resolution / scale / taskbar size changes.
        public void Layout(bool force)
        {
            if (Handle == IntPtr.Zero) return;
            RECT r;
            if (!GetWindowRect(Bar, out r)) return;
            float sc = Dpi.ForWindow(Bar);
            // Windows 11 draws the bar in a XAML child that covers all of it: stay above it.
            if (GetWindow(Bar, GW_CHILD) != Handle) SetWindowPos(Handle, IntPtr.Zero /* HWND_TOP */, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            if (!force && r.Left == barRect.Left && r.Right == barRect.Right && r.Top == barRect.Top && r.Bottom == barRect.Bottom && sc == scale) return;
            barRect = r; scale = sc;
            h = r.Bottom - r.Top; w = (int)(40 * scale);
            int max = (r.Right - r.Left) - w;
            x = Math.Max(0, Math.Min(max, Anchor(r) - w - (int)(Offset * scale)));
            SetWindowPos(Handle, IntPtr.Zero /* HWND_TOP */, x, 0, w, h, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            Render();
        }

        public void SetState(int p, bool ch)
        {
            if (p == pct && ch == charging) return;
            pct = p; charging = ch; Render();
        }

        void Render()
        {
            if (Handle == IntPtr.Zero || w <= 0 || h <= 0) return;
            using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    // Alpha 1 everywhere so the whole cell takes clicks; a soft plate while the mouse is over it (like taskbar buttons).
                    g.Clear(Color.FromArgb(1, 0, 0, 0));
                    if (hover || down)
                        using (var b = new SolidBrush(Color.FromArgb(down ? 22 : 34, 255, 255, 255)))
                        using (var path = Gfx.Rounded(new RectangleF(2 * scale, 4 * scale, w - 4 * scale, h - 8 * scale), 4 * scale))
                            g.FillPath(b, path);
                    int sz = (int)Math.Round(24 * scale);
                    using (var icon = TrayApp.DrawIcon(sz, pct, charging))
                        g.DrawImage(icon, (w - sz) / 2, (h - sz) / 2, sz, sz);
                }
                IntPtr screenDc = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screenDc), hbmp = IntPtr.Zero, old = IntPtr.Zero;
                try
                {
                    hbmp = bmp.GetHbitmap(Color.FromArgb(0));
                    old = SelectObject(mem, hbmp);
                    var size = new SIZE { W = w, H = h }; var src = new POINT();
                    var blend = new BLENDFUNCTION { Op = 0, Flags = 0, Alpha = 255, Format = 1 /* AC_SRC_ALPHA */ };
                    UpdateLayeredWindow(Handle, screenDc, IntPtr.Zero, ref size, mem, ref src, 0, ref blend, 2 /* ULW_ALPHA */);
                }
                finally
                {
                    if (old != IntPtr.Zero) SelectObject(mem, old);
                    if (hbmp != IntPtr.Zero) DeleteObject(hbmp);
                    DeleteDC(mem); ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        Point CenterTop()
        {
            RECT r; GetWindowRect(Handle, out r);
            return new Point((r.Left + r.Right) / 2, r.Top);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_MOUSEMOVE:
                    if (!hover)
                    {
                        hover = true; Render();
                        var t = new TRACKMOUSEEVENT { Size = Marshal.SizeOf(typeof(TRACKMOUSEEVENT)), Flags = 2 /* TME_LEAVE */, Hwnd = Handle };
                        TrackMouseEvent(ref t);
                    }
                    if (down)
                    {
                        int dx = Cursor.Position.X - downX;
                        if (!dragging && Math.Abs(dx) > 5 * scale) dragging = true;
                        if (dragging) { Offset = downOffset - (int)(dx / scale); Layout(true); }
                    }
                    break;
                case WM_MOUSELEAVE:
                    hover = false; Render();
                    break;
                case WM_LBUTTONDOWN:
                    down = true; dragging = false; downX = Cursor.Position.X; downOffset = Offset;
                    SetCapture(Handle); Render();
                    break;
                case WM_LBUTTONUP:
                    bool wasDrag = dragging;
                    down = false; dragging = false; ReleaseCapture(); Render();
                    if (wasDrag) { var mv = Moved; if (mv != null) mv(); }
                    else { var lc = LeftClick; if (lc != null) lc(CenterTop()); }
                    break;
                case WM_RBUTTONUP:
                    var rc = RightClick; if (rc != null) rc(Cursor.Position);
                    break;
            }
            base.WndProc(ref m);
            if (m.Msg == WM_NCDESTROY) ReleaseHandle();
        }
    }

    // ------------------------------------------------------------------ hangi ekranlarda simge var (ayar: rozet=\\.\DISPLAY2:0;\\.\DISPLAY3:12)
    public class Badges
    {
        readonly List<TaskbarBadge> list = new List<TaskbarBadge>();
        readonly Dictionary<string, int> wanted = new Dictionary<string, int>();
        readonly Timer timer = new Timer { Interval = 2000 };
        int pct = -1; bool charging;
        public event Action<Point> LeftClick, RightClick;

        public Badges()
        {
            foreach (var part in Settings.Get("rozet", "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int i = part.LastIndexOf(':'); int off;
                if (i > 0 && int.TryParse(part.Substring(i + 1), out off)) wanted[part.Substring(0, i)] = off;
            }
            timer.Tick += (s, e) => Check();
            Check();
            timer.Start();
        }

        public bool IsOn(string screen) { return wanted.ContainsKey(screen); }

        public void Toggle(string screen)
        {
            if (wanted.ContainsKey(screen))
            {
                wanted.Remove(screen);
                foreach (var b in list.Where(x => x.Screen == screen).ToList()) { b.Destroy(); list.Remove(b); }
            }
            else wanted[screen] = 0;
            Save();
            Check();
        }

        void Save()
        {
            foreach (var b in list) wanted[b.Screen] = b.Offset;
            Settings.Set("rozet", string.Join(";", wanted.Select(kv => kv.Key + ":" + kv.Value)));
        }

        public void SetState(int p, bool ch)
        {
            pct = p; charging = ch;
            foreach (var b in list) b.SetState(p, ch);
        }

        // Explorer restarts, screens come and go, taskbars resize: keep one live badge per wanted screen.
        void Check()
        {
            foreach (var b in list.Where(x => !x.Alive || x.Bar != TaskbarBadge.FindBar(x.Screen)).ToList()) { b.Destroy(); list.Remove(b); }
            foreach (var kv in wanted)
            {
                var b = list.FirstOrDefault(x => x.Screen == kv.Key);
                if (b != null) { b.Layout(false); continue; }
                b = new TaskbarBadge(kv.Key, kv.Value);
                b.LeftClick += p => { var h = LeftClick; if (h != null) h(p); };
                b.RightClick += p => { var h = RightClick; if (h != null) h(p); };
                b.Moved += Save;
                if (b.Create()) { b.SetState(pct, charging); list.Add(b); }
            }
        }

        public void Dispose()
        {
            timer.Stop();
            foreach (var b in list) b.Destroy();
            list.Clear();
        }
    }
}
