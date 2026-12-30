// Shown beside the pointer while the graphics card prepares the pet: the bear with its honey pot (a picture strip
// made with "BearCursor.exe --loading"), or a beating heart for the rabbit.
// It has its own thread, because the main one is busy during that time.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace BunnyCursor
{
    class Splash : IDisposable
    {
        [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);

        volatile bool ready;
        readonly double height, gap; readonly int kind;
        public volatile bool Placed; public double X, Y;

        public Splash(double height, int kind, double gap)
        {
            this.height = height; this.kind = kind; this.gap = gap;
            Thread t = new Thread(delegate() { try { if (kind > 0) RunStrip(); else Run(); } catch { } });     // only decoration: never stops the pet
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }
        /// The pet is on screen: the loading picture goes away.
        public void Dispose() { ready = true; }

        static double Bump(double t, double from, double len) { return t < from || t > from + len ? 0 : Math.Sin((t - from) / len * Math.PI); }

        void Run()
        {
            using (Overlay win = new Overlay())
            {
                Stopwatch sw = Stopwatch.StartNew(); double gone = -1; IntPtr h = win.Handle; bool shown = false;
                while (true)
                {
                    double t = sw.Elapsed.TotalSeconds; if (ready && gone < 0) gone = t;
                    double leave = gone < 0 ? 0 : (t - gone) / 0.32; if (leave >= 1) break;
                    double beat = t % 1.1, scale = (1 + 0.16 * Bump(beat, 0, 0.33) + 0.09 * Bump(beat, 0.33, 0.30)) * Math.Min(1, 0.5 + t * 4) + leave * 0.7;

                    Native.PT p; Native.GetCursorPos(out p);
                    uint dx = 96, dy; Native.GetDpiForMonitor(Native.MonitorFromPoint(p, 2), 0, out dx, out dy);
                    double u = height * dx / 96.0 / 2.0; int size = (int)(u * 2.6);
                    using (Bitmap b = new Bitmap(size, size, PixelFormat.Format32bppPArgb))
                    {
                        using (Graphics g = Graphics.FromImage(b)) Heart(g, size / 2f, (float)(u / 25 * scale));
                        IntPtr dc = CreateCompatibleDC(IntPtr.Zero), bmp = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(dc, bmp);
                        Native.PT at = new Native.PT { x = p.x + (int)(u * 1.05) - size / 2, y = p.y - (int)(u * 0.65) - size / 2 }, zero = new Native.PT();
                        Native.SZ sz = new Native.SZ { w = size, h = size };
                        Native.BLEND bl = new Native.BLEND { alpha = (byte)(255 * (1 - leave)), fmt = 1 };
                        Native.UpdateLayeredWindow(h, IntPtr.Zero, ref at, ref sz, dc, ref zero, 0, ref bl, 2);
                        SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc);
                    }
                    if (!shown) { shown = true; Native.ShowWindow(h, 4); }
                    Application.DoEvents(); Thread.Sleep(12);
                }
            }
        }

        static Stream Res(string n) { return typeof(Splash).Assembly.GetManifestResourceStream(n); }

        void RunStrip()
        {
            string[] v; using (StreamReader r = new StreamReader(Res("loading-" + Rabbit.Files[kind] + ".txt"))) v = r.ReadToEnd().Trim().Split(' ');
            int count = int.Parse(v[0]), cw = int.Parse(v[1]), ch = int.Parse(v[2]);
            double hx = Num(v[3]), hy = Num(v[4]), unit = Num(v[5]), loop = Num(v[6]);
            using (Bitmap strip = new Bitmap(Res("loading-" + Rabbit.Files[kind] + ".png"))) using (Overlay win = new Overlay())
            {
                Stopwatch sw = Stopwatch.StartNew(); IntPtr h = win.Handle; double last = 0, gone = -1;
                while (true)
                {
                    double t = sw.Elapsed.TotalSeconds; if (ready && gone < 0) gone = t;
                    double leave = gone < 0 ? 0 : (t - gone) / 0.10; if (leave >= 1) break;
                    Native.PT p; Native.GetCursorPos(out p);
                    uint dx = 96, dy; Native.GetDpiForMonitor(Native.MonitorFromPoint(p, 2), 0, out dx, out dy);
                    double u = height * dx / 96.0 / 2.0, k = u / unit, gx = p.x + gap * u, gy = p.y + 0.10 * u;
                    if (gone < 0)
                    {
                        double f = Placed ? 1 - Math.Exp(-7.5 * (t - last)) : 1; X += (gx - X) * f; Y += (gy - Y) * f; Placed = true;
                    }
                    last = t;
                    int w = (int)Math.Ceiling(cw * k), hh = (int)Math.Ceiling(ch * k), i = (int)(t / loop * count) % count;
                    using (Bitmap b = new Bitmap(w, hh, PixelFormat.Format32bppPArgb))
                    {
                        using (Graphics g = Graphics.FromImage(b))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(strip, new Rectangle(0, 0, w, hh), i * cw, 0, cw, ch, GraphicsUnit.Pixel);
                        }
                        Show(h, b, (int)Math.Round(X - hx * k), (int)Math.Round(Y - hy * k), Math.Min(1, t / 0.12) * (1 - leave));
                    }
                    if (!win.Shown2) { win.Shown2 = true; Native.ShowWindow(h, 4); }
                    Application.DoEvents(); Thread.Sleep(12);
                }
            }
        }
        static double Num(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }

        static void Show(IntPtr h, Bitmap b, int x, int y, double alpha)
        {
            IntPtr dc = CreateCompatibleDC(IntPtr.Zero), bmp = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(dc, bmp);
            Native.PT at = new Native.PT { x = x, y = y }, zero = new Native.PT(); Native.SZ sz = new Native.SZ { w = b.Width, h = b.Height };
            Native.BLEND bl = new Native.BLEND { alpha = (byte)(255 * alpha), fmt = 1 };
            Native.UpdateLayeredWindow(h, IntPtr.Zero, ref at, ref sz, dc, ref zero, 0, ref bl, 2);
            SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc);
        }

        /// Draws the strip: one row of frames, cropped to what the bear covers.
        public static void Make(string dir, int kind)
        {
            const int Count = 32; const double Unit = 64;
            using (Renderer ren = new Renderer())
            {
                Rabbit b = Rabbit.New(kind); b.Loading = true; Input n = new Input { x = 500, y = 500, busy = true };
                double dt = Rabbit.Loop / Count / 4; Pose p = null; List<Bitmap> all = new List<Bitmap>(); PointF hot = new PointF();
                while (b.act != Act.Eat) b.Step(dt, n, Unit);
                for (int i = 0; i < Count * 4 * 2; i++) p = b.Step(dt, n, Unit);
                int l = 9999, r = 0, top = 9999, bot = 0;
                for (int i = 0; i < Count; i++)
                {
                    hot = ren.Draw(p, new List<Particle>(), Unit); Bitmap s = ren.Snapshot(); all.Add(s);
                    for (int y = 0; y < s.Height; y++) for (int x = 0; x < s.Width; x++) if (s.GetPixel(x, y).A > 2) { l = Math.Min(l, x); r = Math.Max(r, x); top = Math.Min(top, y); bot = Math.Max(bot, y); }
                    for (int j = 0; j < 4; j++) p = b.Step(dt, n, Unit);
                }
                int w = r - l + 3, h = bot - top + 3;
                using (Bitmap o = new Bitmap(w * Count, h, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(o)) for (int i = 0; i < Count; i++) g.DrawImage(all[i], new Rectangle(i * w, 0, w, h), l - 1, top - 1, w, h, GraphicsUnit.Pixel);
                    o.Save(Path.Combine(dir, "loading-" + Rabbit.Files[kind] + ".png"), ImageFormat.Png);
                }
                File.WriteAllText(Path.Combine(dir, "loading-" + Rabbit.Files[kind] + ".txt"), string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3:0.00} {4:0.00} {5} {6:0.0000}", Count, w, h, hot.X - l + 1, hot.Y - top + 1, Unit, Rabbit.Loop));
            }
        }

        static void Heart(Graphics g, float mid, float k)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TranslateTransform(mid, mid); g.ScaleTransform(k, k); g.TranslateTransform(-15, -15.5f);
            using (GraphicsPath o = new GraphicsPath()) using (GraphicsPath i = new GraphicsPath())
            {
                o.AddBeziers(new PointF[] { P(15, 26), P(2, 17), P(3, 5), P(10, 5), P(13, 5), P(15, 8), P(15, 9.5f), P(15, 8), P(17, 5), P(20, 5), P(27, 5), P(28, 17), P(15, 26) }); o.CloseFigure();
                i.AddBeziers(new PointF[] { P(15, 22.4f), P(5.6f, 15.6f), P(6.4f, 8), P(10.4f, 8), P(13, 8), P(14.4f, 10.4f), P(15, 12.6f), P(15.6f, 10.4f), P(17, 8), P(19.6f, 8), P(23.6f, 8), P(24.4f, 15.6f), P(15, 22.4f) }); i.CloseFigure();
                using (Pen rim = new Pen(Color.FromArgb(70, 76, 51, 61), 5.4f)) { rim.LineJoin = LineJoin.Round; g.DrawPath(rim, o); }   // also reads on white pages
                using (Pen white = new Pen(Color.White, 3.8f)) { white.LineJoin = LineJoin.Round; g.DrawPath(white, o); }
                using (SolidBrush red = new SolidBrush(Color.FromArgb(209, 46, 51))) g.FillPath(red, o);
                using (Pen thread = new Pen(Color.FromArgb(255, 230, 204), 1.2f)) { thread.DashPattern = new float[] { 2f, 1.5f }; g.DrawPath(thread, i); }
            }
        }
        static PointF P(float x, float y) { return new PointF(x, y); }
    }
}
