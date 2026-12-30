// Windows side: overlay window, hiding/restoring the arrow, tray menu, settings.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

#if DOG
[assembly: System.Reflection.AssemblyTitle("Dog Cursor")]
#elif BUNNY
[assembly: System.Reflection.AssemblyTitle("Bunny Cursor")]
#elif SHARK
[assembly: System.Reflection.AssemblyTitle("Shark Cursor")]
#elif KID
[assembly: System.Reflection.AssemblyTitle("Kid Cursor")]
#else
[assembly: System.Reflection.AssemblyTitle("Bear Cursor")]
#endif
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace BunnyCursor
{
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)] public struct PT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SZ { public int w, h; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte op, flags, alpha, fmt; }
        [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int size, flags; public IntPtr cur; public PT pt; }
        [StructLayout(LayoutKind.Sequential)] public struct LII { public int size; public uint time; }
        [StructLayout(LayoutKind.Sequential)] public struct RID { public ushort page, usage; public uint flags; public IntPtr hwnd; }

        [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT sp, int key, ref BLEND b, int flags);
        [DllImport("user32")] public static extern bool GetCursorInfo(ref CURSORINFO c);
        [DllImport("user32")] public static extern bool GetCursorPos(out PT p);
        [DllImport("user32")] public static extern short GetAsyncKeyState(int k);
        [DllImport("user32")] public static extern int GetSystemMetrics(int i);
        [DllImport("user32")] public static extern bool GetLastInputInfo(ref LII i);
        [DllImport("user32")] public static extern bool RegisterRawInputDevices(RID[] d, int n, int size);
        [DllImport("user32")] public static extern int GetRawInputData(IntPtr h, uint cmd, byte[] data, ref int size, int head);
        [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
        [DllImport("user32")] public static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32")] public static extern IntPtr LoadCursor(IntPtr inst, IntPtr id);
        [DllImport("user32")] public static extern bool SetSystemCursor(IntPtr c, uint id);
        [DllImport("user32")] public static extern IntPtr CreateCursor(IntPtr inst, int hx, int hy, int w, int h, byte[] and, byte[] xor);
        [DllImport("user32")] public static extern bool SystemParametersInfo(uint a, uint b, IntPtr c, uint d);
        [DllImport("user32")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32")] public static extern IntPtr MonitorFromPoint(PT p, uint f);
        [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);
        [DllImport("dwmapi")] public static extern int DwmFlush();
        [DllImport("user32")] public static extern bool DestroyIcon(IntPtr h);

        // Arrow, hand, busy, busy-arrow. The text I-beam and resize arrows stay, since they carry information.
        static readonly uint[] Hidden = { 32512, 32649, 32514, 32650 };
        public static void HideArrow(bool dot)
        {
            if (dot) { Dot.Apply(); return; }
            byte[] and = new byte[128], xor = new byte[128];
            for (int i = 0; i < 128; i++) and[i] = 255;
            foreach (uint id in Hidden) SetSystemCursor(CreateCursor(IntPtr.Zero, 0, 0, 32, 32, and, xor), id);
        }
        public static void RestoreArrow() { SystemParametersInfo(0x57, 0, IntPtr.Zero, 0); } // reloads the user's own cursor scheme
    }

    class Settings
    {
        public int Size = 1, Eye = 0, Pet = Default; public bool Hide = true, Dot = false;   // Dot: the bear's honey dot instead of the normal arrow
#if DOG
        public const int Default = 2; const string FileName = "dog.txt";
#elif BUNNY
        public const int Default = 5; const string FileName = "bunny.txt";
#elif SHARK
        public const int Default = 4; const string FileName = "shark.txt";
#elif KID
        public const int Default = 3; const string FileName = "kid.txt";
#else
        public const int Default = 1; const string FileName = "settings.txt";
#endif
        static string PathName { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BunnyCursor", FileName); } }
        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string[] a = File.ReadAllText(PathName).Split(',');
                s.Size = Math.Max(0, Math.Min(3, int.Parse(a[0]))); s.Eye = Math.Max(0, Math.Min(2, int.Parse(a[1]))); s.Hide = a[2] == "1"; if (a.Length > 3) s.Pet = Math.Max(0, Math.Min(5, int.Parse(a[3]))); if (a.Length > 4) s.Dot = a[4] == "1";
            }
            catch { }
            return s;
        }
        public void Save()
        {
            try { Directory.CreateDirectory(Path.GetDirectoryName(PathName)); File.WriteAllText(PathName, Size + "," + Eye + "," + (Hide ? "1" : "0") + "," + Pet + "," + (Dot ? "1" : "0")); } catch { }
        }
    }

    class Overlay : Form
    {
        public int Wheel; public int LastMouse; public bool Shown2; public Action Toggle, CursorsChanged;
        public Overlay() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Bunny Cursor"; }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80000 | 0x20 | 0x8 | 0x80 | 0x8000000; return c; } // layered, click-through, topmost, tool, no-activate
        }
        public void Listen()
        {
            Native.RID[] r = { new Native.RID { page = 1, usage = 2, flags = 0x100, hwnd = Handle } }; // mouse only
            Native.RegisterRawInputDevices(r, 1, Marshal.SizeOf(typeof(Native.RID)));
        }
        readonly byte[] raw = new byte[64];
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xFF)
            {
                LastMouse = Environment.TickCount; int n = raw.Length, head = 8 + 2 * IntPtr.Size;
                if (Native.GetRawInputData(m.LParam, 0x10000003, raw, ref n, head) > 0 && (BitConverter.ToUInt16(raw, head + 4) & 0x400) != 0)
                    Wheel += BitConverter.ToInt16(raw, head + 6);
            }
            else if (m.Msg == 0x312 && Toggle != null) Toggle();
            else if ((m.Msg == 0x7E || m.Msg == 0x1A) && CursorsChanged != null) CursorsChanged();
            base.WndProc(ref m);
        }
    }

    static class Program
    {
        static readonly Color[] Eyes = { Color.FromArgb(150, 88, 62), Color.FromArgb(96, 158, 228), Color.FromArgb(226, 74, 96) };
        static readonly double[] Heights = { 48, 64, 84, 112 }; // rabbit height in logical pixels
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        [STAThread]
        static int Main(string[] a)
        {
            try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
            if (a.Length > 0 && a[0] == "--restore") { Native.RestoreArrow(); return 0; }
            if (a.Length > 1 && a[0] == "--guard")
            {   // Waits for the main program to end for any reason, then gives the arrow back.
                try { Process.GetProcessById(int.Parse(a[1])).WaitForExit(); } catch { }
                // Tries again later, because Windows ignores the call while a permission prompt covers the screen.
                foreach (int ms in new int[] { 0, 1500, 6000, 20000 })
                {
                    Thread.Sleep(ms); Mutex other;
                    if (Mutex.TryOpenExisting("BunnyCursor.Single", out other)) { other.Dispose(); break; }   // a new one is running
                    Native.RestoreArrow();
                }
                return 0;
            }
            if (a.Length > 1 && a[0] == "--sheet") { Sheet.Make(a[1], a.Length > 2 ? double.Parse(a[2]) : 58, a.Length > 3 ? Array.IndexOf(Rabbit.Files, a[3]) : 0); return 0; }
            if (a.Length > 1 && a[0] == "--time") { using (Renderer q = new Renderer()) { Stopwatch s = Stopwatch.StartNew(); Pose z = Rabbit.New(Settings.Default).Step(0.016, new Input(), 48); q.Draw(z, new List<Particle>(), 48); long first = s.ElapsedMilliseconds; for (int i = 0; i < 200; i++) q.Draw(z, new List<Particle>(), 48); File.WriteAllText(a[1], "compile " + q.CompileMs + " ms, first frame " + first + " ms, then " + ((s.ElapsedMilliseconds - first) / 200.0).ToString("0.00") + " ms per frame"); } return 0; }
            if (a.Length > 0 && a[0] == "--loading") { Splash.Make("src", Settings.Default); return 0; }
            if (a.Length > 1 && a[0] == "--film") { Sheet.Film(a[1], Settings.Default); return 0; }
            double limit = a.Length > 1 && a[0] == "--seconds" ? double.Parse(a[1]) : 0;

            bool mine; using (Mutex mx = new Mutex(true, "BunnyCursor.Single", out mine))
            {
                if (!mine) { MessageBox.Show("已經打開了，請看右下角的小圖示。", Rabbit.Names[Settings.Default]); return 1; }
                try { Run(limit); return 0; }
                catch (Exception e) { Native.RestoreArrow(); MessageBox.Show("打不開：\n" + e.Message, Rabbit.Names[Settings.Default]); return 2; }
            }
        }

        static ToolStripMenuItem Group(string title, string[] names, int current, Action<int> pick)
        {
            ToolStripMenuItem g = new ToolStripMenuItem(title);
            for (int i = 0; i < names.Length; i++)
            {
                int k = i; ToolStripMenuItem it = new ToolStripMenuItem(names[i]); it.Checked = i == current;
                it.Click += delegate { foreach (ToolStripMenuItem o in g.DropDownItems) o.Checked = o == it; pick(k); };
                g.DropDownItems.Add(it);
            }
            return g;
        }

        static void Run(double limit)
        {
            Application.EnableVisualStyles();
            Settings set = Settings.Load(); bool quit = false, on = true, hidden = false; int frames = 0; double cost = 0;
            using (Splash heart = new Splash(Heights[set.Size], set.Pet, set.Dot ? 0.30 : 0.52)) using (Renderer ren = new Renderer()) using (Overlay win = new Overlay()) using (NotifyIcon tray = new NotifyIcon())
            {
                ren.Eye = Eyes[set.Eye];
                Rabbit bun = Rabbit.New(set.Pet);
                using (Process g = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false })) { }

                Action apply = delegate
                {
                    bool want = on && (bun.Chase ? set.Dot : set.Hide); bun.Gap = set.Dot ? 0.30 : 0.52;   // leaves room for the arrow
                    if (want) Native.HideArrow(bun.Chase); else if (hidden) Native.RestoreArrow();
                    hidden = want;
                };
                ToolStripMenuItem show = new ToolStripMenuItem("顯示"); show.Checked = true; show.ShortcutKeyDisplayString = "Ctrl+Alt+Shift+B";
                Action toggle = delegate { on = !on; show.Checked = on; Native.ShowWindow(win.Handle, on ? 4 : 0); apply(); };
                show.Click += delegate { toggle(); };
                ToolStripMenuItem arrow = new ToolStripMenuItem();
                Action label = delegate { arrow.Text = bun.Chase ? "用蜂蜜小點代替箭頭" : "隱藏原本的箭頭"; arrow.Checked = bun.Chase ? set.Dot : set.Hide; }; label();
                arrow.Click += delegate { if (bun.Chase) set.Dot = !set.Dot; else set.Hide = !set.Hide; label(); set.Save(); apply(); };
                ToolStripMenuItem boot = new ToolStripMenuItem("開機時自動啟動");
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) boot.Checked = k != null && k.GetValue("BunnyCursor") != null;
                boot.Click += delegate
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                        if (boot.Checked) k.DeleteValue("BunnyCursor", false); else k.SetValue("BunnyCursor", "\"" + Application.ExecutablePath + "\"");
                    boot.Checked = !boot.Checked;
                };
                ToolStripMenuItem exit = new ToolStripMenuItem("結束"); exit.Click += delegate { quit = true; };
                ContextMenuStrip menu = new ContextMenuStrip();
                menu.Items.AddRange(new ToolStripItem[] { show, arrow, new ToolStripSeparator(),
                    Group("角色", Rabbit.Names, set.Pet, delegate(int i) { set.Pet = i; set.Save(); bun = Rabbit.New(i); tray.Text = Rabbit.Names[i]; label(); apply(); tray.Icon = Sheet.HeadIcon(ren, 64, i); }),
                    Group("大小", new string[] { "小", "中", "大", "特大" }, set.Size, delegate(int i) { set.Size = i; set.Save(); }),
                    Group("眼睛顏色", new string[] { "深棕", "藍色", "紅寶石" }, set.Eye, delegate(int i) { set.Eye = i; ren.Eye = Eyes[i]; set.Save(); }),
                    boot, new ToolStripSeparator(), exit });
                tray.ContextMenuStrip = menu; tray.Text = Rabbit.Names[set.Pet]; tray.Icon = Sheet.HeadIcon(ren, 64, set.Pet); tray.Visible = true;
                tray.DoubleClick += delegate { toggle(); };

                win.Toggle = toggle; win.CursorsChanged = delegate { if (hidden) Native.HideArrow(bun.Chase); };
                bun.Greet();
                win.Listen(); Native.RegisterHotKey(win.Handle, 1, 0x4007, 0x42);
                Native.ShowWindow(win.Handle, 4);
                apply();

                IntPtr hand = Native.LoadCursor(IntPtr.Zero, new IntPtr(32649)), wait = Native.LoadCursor(IntPtr.Zero, new IntPtr(32514)), app = Native.LoadCursor(IntPtr.Zero, new IntPtr(32650));
                Stopwatch sw = Stopwatch.StartNew(); double last = 0, top = 0, typeUntil = 0; uint lastInput = 0, pending = 0; Native.PT prev = new Native.PT(); bool vis = true, wasBtn = false;
                try
                {
                    while (!quit && (limit <= 0 || sw.Elapsed.TotalSeconds < limit))
                    {
                        Application.DoEvents();
                        if (!on) { Thread.Sleep(60); last = sw.Elapsed.TotalSeconds; continue; }
                        if (Native.DwmFlush() != 0) Thread.Sleep(15);
                        double now = sw.Elapsed.TotalSeconds;

                        Native.CURSORINFO ci = new Native.CURSORINFO(); ci.size = Marshal.SizeOf(typeof(Native.CURSORINFO));
                        bool got = Native.GetCursorInfo(ref ci), show2 = got && (ci.flags & 1) != 0;   // games and videos hide the pointer; so do we
                        if (show2 != vis) { vis = show2; Native.ShowWindow(win.Handle, vis ? 4 : 0); }
                        if (!vis) { Thread.Sleep(30); last = now; continue; }

                        // Typing is inferred from "something was pressed and it wasn't the mouse". Keys are never read.
                        Native.LII li = new Native.LII(); li.size = 8; Native.GetLastInputInfo(ref li);
                        if (li.time != lastInput) { if (lastInput != 0 && pending == 0) pending = li.time; lastInput = li.time; }
                        // Decided a moment later, once the matching mouse message has had time to arrive.
                        if (pending != 0 && unchecked(Environment.TickCount - (int)pending) > 45) { if (unchecked((int)pending - win.LastMouse) > 60) typeUntil = now + 0.9; pending = 0; }

                        bool swap = Native.GetSystemMetrics(23) != 0;
                        bool l = Native.GetAsyncKeyState(swap ? 2 : 1) < 0, r = Native.GetAsyncKeyState(swap ? 1 : 2) < 0;
                        bool moved = ci.pt.x != prev.x || ci.pt.y != prev.y, active = moved || l || r || wasBtn || win.Wheel != 0 || bun.Lively || now < typeUntil;
                        double minStep = active ? 0 : bun.Asleep ? 0.075 : 0.030;
                        if (now - last < minStep) continue;
                        if (moved) typeUntil = 0;
                        prev = ci.pt; wasBtn = l || r;

                        uint dx = 96, dy; Native.GetDpiForMonitor(Native.MonitorFromPoint(ci.pt, 2), 0, out dx, out dy);
                        double pxu = Heights[set.Size] * dx / 96.0 / 2.0;
                        int notch = win.Wheel / 60; win.Wheel -= notch * 60;
                        Input n = new Input { x = ci.pt.x, y = ci.pt.y, left = l, right = r, wheel = notch, typing = now < typeUntil, link = ci.cur == hand, busy = ci.cur == wait || ci.cur == app };
                        if (frames == 0 && heart.Placed) bun.Place(heart.X, heart.Y);
                        Pose p = bun.Step(now - last, n, pxu); last = now;
                        PointF hot = ren.Draw(p, bun.Parts, pxu);

                        Native.PT at; if (!Native.GetCursorPos(out at)) at = ci.pt; // freshest position, for the least lag
                        if (bun.Chase) { at.x = (int)Math.Round(bun.AX); at.y = (int)Math.Round(bun.AY); }
                        at.x -= (int)Math.Round(hot.X); at.y -= (int)Math.Round(hot.Y);
                        Native.SZ sz = new Native.SZ { w = ren.Size, h = ren.Size }; Native.PT zero = new Native.PT();
                        Native.BLEND bl = new Native.BLEND { alpha = 255, fmt = 1 };
                        Native.UpdateLayeredWindow(win.Handle, IntPtr.Zero, ref at, ref sz, ren.MemDC, ref zero, 0, ref bl, 2);
                        if (now - top > (l ? 0.05 : 1)) { top = now; Native.SetWindowPos(win.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
                        if (frames == 0) heart.Dispose();
                        frames++; cost += sw.Elapsed.TotalSeconds - now;
                    }
                }
                finally { Native.RestoreArrow(); Native.UnregisterHotKey(win.Handle, 1); tray.Visible = false; }
                if (limit > 0) File.WriteAllText(Path.Combine(Path.GetTempPath(), "bunny-stats.txt"), string.Format("gpu={0} frames={1} avgMs={2:0.00} cpuSec={3:0.00}", ren.Gpu, frames, cost / Math.Max(1, frames) * 1000, Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds));
            }
        }
    }

    /// The real pointer for chasing pets: a honey-coloured dot. Windows draws it, so it never lags and clicks land in its middle.
    static class Dot
    {
        [StructLayout(LayoutKind.Sequential)] struct ICONINFO { public bool icon; public int hx, hy; public IntPtr mask, color; }
        [DllImport("user32")] static extern bool GetIconInfo(IntPtr h, out ICONINFO i);
        [DllImport("user32")] static extern IntPtr CreateIconIndirect(ref ICONINFO i);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);

        static IntPtr Make(bool ring)
        {
            int s = Math.Max(32, Native.GetSystemMetrics(13)); float r = s * 0.135f, m = s / 2f;
            using (Bitmap b = new Bitmap(s, s)) using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                Action<Color, float> disc = delegate(Color c, float q) { using (SolidBrush f = new SolidBrush(c)) g.FillEllipse(f, m - q, m - q, q * 2, q * 2); };
                if (ring) { using (Pen w = new Pen(Color.White, s * 0.13f)) g.DrawEllipse(w, m - r * 2.2f, m - r * 2.2f, r * 4.4f, r * 4.4f); using (Pen k = new Pen(Color.FromArgb(226, 55, 63), s * 0.07f)) g.DrawEllipse(k, m - r * 2.2f, m - r * 2.2f, r * 4.4f, r * 4.4f); }
                disc(Color.White, r * 1.55f); disc(Color.FromArgb(74, 42, 34), r * 1.25f); disc(Color.FromArgb(255, 190, 50), r * 0.85f);
                IntPtr h = b.GetHicon(); ICONINFO i; GetIconInfo(h, out i); i.icon = false; i.hx = i.hy = s / 2;
                IntPtr cur = CreateIconIndirect(ref i); DeleteObject(i.mask); DeleteObject(i.color); Native.DestroyIcon(h); return cur;
            }
        }
        public static void Apply()
        {
            Native.SetSystemCursor(Make(false), 32512); Native.SetSystemCursor(Make(true), 32649);
            Native.SetSystemCursor(Make(false), 32514); Native.SetSystemCursor(Make(false), 32650);
        }
    }

    /// Renders poses to a PNG so they can be checked without touching the real pointer.
    static class Sheet
    {
        delegate Input Script(double t);
        static Bitmap Shot(Renderer ren, double pxu, double until, Act act, Script f, int kind)
        {
            Rabbit r = Rabbit.New(kind); Pose p = null; bool started = false; double dt = 1 / 60.0;
            for (double t = 0; t < until; t += dt)
            {
                if (act != Act.None && !started && t > 1) { r.Start(act); started = true; }
                p = r.Step(dt, f(t), pxu);
            }
            ren.Draw(p, r.Parts, pxu); return ren.Snapshot();
        }
        /// One row per action, 40 frames each at 20 fps, for the preview page.
        public static void Film(string file, int kind)
        {
            using (Renderer ren = new Renderer())
            {
                const int N = 40; const double P = 50; int c = (int)Math.Round(P * Renderer.View);
                Act[] acts = { Act.None, Act.None, Act.None, Act.Binky, Act.None, Act.None, Act.Eat, Act.Sleep, Act.Flop, Act.None };
                double[] from = { 1.0, 1.0, 0.9, 0.95, 1.0, 0.9, 1.6, 4.0, 1.1, 1.2 };
                Script[] s = {
                    delegate(double t) { return new Input { x = -t * 170 }; },
                    delegate(double t) { return new Input { x = t * 900 }; },
                    delegate(double t) { return new Input { left = t % 1.0 < 0.18 && t > 0.95 }; },
                    Still,
                    delegate(double t) { return new Input { left = t > 0.5, x = t > 0.5 ? -(t - 0.5) * 220 : 0 }; },
                    delegate(double t) { return new Input { wheel = t > 1 && t < 1.8 && (int)(t * 60) % 6 == 0 ? -1 : 0 }; },
                    Still, Still, Still,
                    delegate(double t) { return new Input { typing = t > 0.6 }; } };
                using (Bitmap o = new Bitmap(N * c, s.Length * c, PixelFormat.Format32bppPArgb)) using (Graphics g = Graphics.FromImage(o))
                {
                    for (int row = 0; row < s.Length; row++)
                    {
                        Rabbit b = Rabbit.New(kind); bool started = false; int k = 0;
                        for (int i = 0; k < N; i++)
                        {
                            double t = i / 60.0; if (acts[row] != Act.None && !started && t > 1) { b.Start(acts[row]); started = true; }
                            Pose p = b.Step(1 / 60.0, s[row](t), P);
                            if (t >= from[row] && i % 3 == 0) { ren.Draw(p, b.Parts, P); using (Bitmap m = ren.Snapshot()) g.DrawImage(m, k * c, row * c, c, c); k++; }
                        }
                    }
                    o.Save(file, ImageFormat.Png);
                }
            }
        }
        static Input Still(double t) { return new Input(); }

        public static Icon HeadIcon(Renderer ren, int size, int kind)
        {
            using (Bitmap b = Shot(ren, 40, 1.2, Act.None, Still, kind)) using (Bitmap o = new Bitmap(size, size))
            {
                using (Graphics g = Graphics.FromImage(o)) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(b, new Rectangle(0, 0, size, size), kind == 4 ? new Rectangle(54, 58, 72, 72) : kind == 2 ? new Rectangle(52, 52, 64, 64) : kind != 0 ? new Rectangle(66, 38, 60, 60) : new Rectangle(46, 32, 96, 96), GraphicsUnit.Pixel); }
                IntPtr h = o.GetHicon(); try { using (Icon i = Icon.FromHandle(h)) return (Icon)i.Clone(); } finally { }
            }
        }

        public static void Make(string file, double P, int kind)
        {
            using (Renderer ren = new Renderer())
            {
                List<KeyValuePair<string, Bitmap>> s = new List<KeyValuePair<string, Bitmap>>();
                Action<string, double, Act, Script> add = delegate(string n, double t, Act a, Script f) { s.Add(new KeyValuePair<string, Bitmap>(n, Shot(ren, P, t, a, f, kind))); };
                add("idle", 2.0, Act.None, Still);
                add("run L a", 1.02, Act.None, delegate(double t) { return new Input { x = -t * 700 }; });
                add("run L b", 1.10, Act.None, delegate(double t) { return new Input { x = -t * 700 }; });
                add("run L c", 1.18, Act.None, delegate(double t) { return new Input { x = -t * 700 }; });
                add("run R", 1.10, Act.None, delegate(double t) { return new Input { x = t * 900 }; });
                add("run up", 1.10, Act.None, delegate(double t) { return new Input { x = t * 300, y = -t * 600 }; });
                add("run down", 1.10, Act.None, delegate(double t) { return new Input { x = -t * 300, y = t * 600 }; });
                add("click", 1.08, Act.None, delegate(double t) { return new Input { left = t > 1 }; });
                add("right", 1.10, Act.None, delegate(double t) { return new Input { right = t > 1 }; });
                add("drag", 1.9, Act.None, delegate(double t) { return new Input { left = t > 1, x = t > 1 ? -(t - 1) * 300 : 0 }; });
                add("scroll", 1.25, Act.None, delegate(double t) { return new Input { wheel = t > 1 && t < 1.1 ? 1 : 0 }; });
                add("binky", 1.30, Act.Binky, Still);
                add("wash", 2.3, Act.Wash, Still);
                add("eat", 2.5, Act.Eat, Still);
                add("periscope", 2.2, Act.Peri, Still);
                add("sleep", 6.0, Act.Sleep, Still);
                add("flop", 2.4, Act.Flop, Still);
                add("shake", 1.2, Act.None, delegate(double t) { return new Input { x = 90 * Math.Sin(t * 16) }; });
                add("typing", 1.7, Act.None, delegate(double t) { return new Input { typing = t > 1 }; });
                add("link", 1.6, Act.None, delegate(double t) { return new Input { link = true }; });
                int c = 5, w = s[0].Value.Width, rows = (s.Count + c - 1) / c;
                using (Bitmap o = new Bitmap(c * w, rows * w + 170)) using (Graphics g = Graphics.FromImage(o)) using (Font f = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
                {
                    g.Clear(Color.FromArgb(214, 226, 240));
                    for (int i = 0; i < s.Count; i++) { g.DrawImage(s[i].Value, i % c * w, i / c * w, w, w); g.DrawString(s[i].Key, f, Brushes.Black, i % c * w + 6, i / c * w + 4); g.DrawRectangle(Pens.LightSteelBlue, i % c * w, i / c * w, w, w); }
                    Color[] bg = { Color.White, Color.FromArgb(30, 30, 34), Color.FromArgb(0, 103, 192), Color.FromArgb(243, 243, 243) };
                    for (int i = 0; i < 4; i++) { using (Brush b = new SolidBrush(bg[i])) g.FillRectangle(b, i * 340, rows * w, 340, 170); using (Bitmap m = Shot(ren, 48, 1.2, Act.None, Still, kind)) g.DrawImage(m, i * 340 - 25, rows * w - 28, m.Width, m.Height); using (Bitmap m = Shot(ren, 32, 1.2, Act.None, Still, kind)) g.DrawImage(m, i * 340 + 180, rows * w + 10, m.Width, m.Height); }
                    o.Save(file, ImageFormat.Png);
                }
            }
        }
    }
}
