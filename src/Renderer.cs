// Draws a Pose into a premultiplied-alpha bitmap: rabbit on the GPU (OpenGL), little effects with GDI+.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace BunnyCursor
{
    public class Renderer : IDisposable
    {
        public const double View = 4.7;                 // canvas width in model units
        static readonly PointF Mid = new PointF(0f, 0.22f); // what the canvas centre looks at (view units)

        [DllImport("gdi32")] static extern int ChoosePixelFormat(IntPtr dc, ref PFD p);
        [DllImport("gdi32")] static extern bool SetPixelFormat(IntPtr dc, int f, ref PFD p);
        [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BIH b, uint use, out IntPtr bits, IntPtr sec, uint off);
        [DllImport("user32")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("opengl32")] static extern IntPtr wglCreateContext(IntPtr dc);
        [DllImport("opengl32")] static extern bool wglMakeCurrent(IntPtr dc, IntPtr rc);
        [DllImport("opengl32")] static extern bool wglDeleteContext(IntPtr rc);
        [DllImport("opengl32", CharSet = CharSet.Ansi)] static extern IntPtr wglGetProcAddress(string n);
        [DllImport("opengl32")] static extern void glViewport(int x, int y, int w, int h);
        [DllImport("opengl32")] static extern void glDrawArrays(uint m, int f, int c);
        [DllImport("opengl32")] static extern void glReadPixels(int x, int y, int w, int h, uint f, uint t, IntPtr p);
        [DllImport("opengl32")] static extern IntPtr glGetString(uint n);

        [StructLayout(LayoutKind.Sequential)] struct PFD { public ushort size, ver; public uint flags; public byte type, color; public byte r, rs, g, gs, b, bs, a, asz, acc, ar, ag, ab, aa, depth, stencil, aux, layer, res; public uint lm, vm, dm; }
        [StructLayout(LayoutKind.Sequential)] struct BIH { public int size, w, h; public short planes, bits; public int comp, img, xp, yp, used, imp, pad; }

        delegate uint D_u_u(uint a); delegate uint D_u(); delegate void D_v_u(uint a); delegate void D_vuu(uint a, uint b);
        delegate void D_src(uint s, int n, string[] src, int[] len); delegate void D_iv(uint s, uint p, out int v);
        delegate void D_log(uint s, int max, out int len, StringBuilder sb); delegate void D_gen(int n, out uint id);
        delegate void D_rbs(uint t, uint f, int w, int h); delegate void D_fr(uint t, uint a, uint rt, uint r);
        [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)] delegate int D_loc(uint p, string n);
        delegate void D_fv(int l, int n, float[] v); delegate void D_mv(int l, int n, byte t, float[] v);

        static T Fn<T>(string n) where T : class
        {
            IntPtr p = wglGetProcAddress(n);
            if (p.ToInt64() >= -1 && p.ToInt64() <= 3) throw new Exception("顯示卡驅動缺少 OpenGL 功能：" + n);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(p, typeof(T));
        }

        readonly Control host = new Control();
        IntPtr hdc, rc; uint prog, fbo, rb; readonly uint[] progs = new uint[6]; readonly Dictionary<string, int>[] tables = { new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>(), new Dictionary<string, int>() }; int cap;
        D_v_u useProgram; D_vuu bindFb, bindRb; D_rbs rbStorage; D_loc getLoc; D_fv f1, f2, f3, f4; D_mv m3;
        Dictionary<string, int> locs;
        public IntPtr MemDC; IntPtr dib, oldBmp, bits; public int Size; Bitmap bmp; Graphics gfx;
        public Color Eye = Color.FromArgb(120, 70, 50);
        public string Gpu; public long CompileMs;

        public Renderer()
        {
            host.CreateControl(); hdc = GetDC(host.Handle);
            PFD p = new PFD(); p.size = 40; p.ver = 1; p.flags = 0x24; p.color = 32; // DRAW_TO_WINDOW | SUPPORT_OPENGL
            SetPixelFormat(hdc, ChoosePixelFormat(hdc, ref p), ref p);
            rc = wglCreateContext(hdc);
            if (rc == IntPtr.Zero || !wglMakeCurrent(hdc, rc)) throw new Exception("無法啟動 OpenGL");
            Gpu = Marshal.PtrToStringAnsi(glGetString(0x1F01));

            useProgram = Fn<D_v_u>("glUseProgram"); getLoc = Fn<D_loc>("glGetUniformLocation");
            f1 = Fn<D_fv>("glUniform1fv"); f2 = Fn<D_fv>("glUniform2fv"); f3 = Fn<D_fv>("glUniform3fv"); f4 = Fn<D_fv>("glUniform4fv"); m3 = Fn<D_mv>("glUniformMatrix3fv");
            bindFb = Fn<D_vuu>("glBindFramebuffer"); bindRb = Fn<D_vuu>("glBindRenderbuffer"); rbStorage = Fn<D_rbs>("glRenderbufferStorage");
            uint vao; Fn<D_gen>("glGenVertexArrays")(1, out vao); Fn<D_v_u>("glBindVertexArray")(vao);
            Fn<D_gen>("glGenFramebuffers")(1, out fbo); Fn<D_gen>("glGenRenderbuffers")(1, out rb);
        }

        // Each animal has its own program, built the first time it is shown.
        void Use(int kind)
        {
            if (progs[kind] == 0) { System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew(); progs[kind] = Link(Rabbit.Files[kind] + ".frag"); CompileMs = s.ElapsedMilliseconds; }
            prog = progs[kind]; locs = tables[kind]; useProgram(prog);
        }

        uint Link(string file)
        {
            string frag;
            using (StreamReader r = new StreamReader(typeof(Renderer).Assembly.GetManifestResourceStream(file))) frag = r.ReadToEnd();
            const string vert = "#version 330\nvoid main(){vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2);gl_Position=vec4(p*2.0-1.0,0.0,1.0);}";
            uint prog = Fn<D_u>("glCreateProgram")();
            D_vuu attach = Fn<D_vuu>("glAttachShader");
            attach(prog, Compile(0x8B31, vert)); attach(prog, Compile(0x8B30, frag));
            Fn<D_v_u>("glLinkProgram")(prog);
            int ok; Fn<D_iv>("glGetProgramiv")(prog, 0x8B82, out ok); if (ok == 0) throw new Exception("shader link failed");
            return prog;
        }

        uint Compile(uint type, string src)
        {
            uint s = Fn<D_u_u>("glCreateShader")(type);
            Fn<D_src>("glShaderSource")(s, 1, new string[] { src }, null); Fn<D_v_u>("glCompileShader")(s);
            int ok; Fn<D_iv>("glGetShaderiv")(s, 0x8B81, out ok);
            if (ok == 0) { StringBuilder sb = new StringBuilder(4096); int n; Fn<D_log>("glGetShaderInfoLog")(s, 4096, out n, sb); throw new Exception("shader: " + sb); }
            return s;
        }

        void Resize(int size)
        {
            if (size == Size) return;
            FreeBitmap(); Size = size;
            MemDC = CreateCompatibleDC(IntPtr.Zero);
            BIH b = new BIH(); b.size = 40; b.w = size; b.h = size; b.planes = 1; b.bits = 32; // bottom-up, same as OpenGL
            dib = CreateDIBSection(MemDC, ref b, 0, out bits, IntPtr.Zero, 0); oldBmp = SelectObject(MemDC, dib);
            bmp = new Bitmap(size, size, -size * 4, PixelFormat.Format32bppPArgb, new IntPtr(bits.ToInt64() + (long)(size - 1) * size * 4));
            gfx = Graphics.FromImage(bmp); gfx.SmoothingMode = SmoothingMode.AntiAlias;
            if (size > cap)
            {
                cap = size; bindRb(0x8D41, rb); rbStorage(0x8D41, 0x8058, cap, cap); bindFb(0x8D40, fbo);
                Fn<D_fr>("glFramebufferRenderbuffer")(0x8D40, 0x8CE0, 0x8D41, rb);
            }
        }
        void FreeBitmap()
        {
            if (MemDC == IntPtr.Zero) return;
            gfx.Dispose(); bmp.Dispose(); SelectObject(MemDC, oldBmp); DeleteObject(dib); DeleteDC(MemDC); MemDC = IntPtr.Zero;
        }

        int L(string n) { int l; if (!locs.TryGetValue(n, out l)) locs[n] = l = getLoc(prog, n); return l; }
        void U(string n, double a) { f1(L(n), 1, new float[] { (float)a }); }
        void U(string n, double a, double b) { f2(L(n), 1, new float[] { (float)a, (float)b }); }
        void U(string n, V3 v) { f3(L(n), 1, new float[] { (float)v.x, (float)v.y, (float)v.z }); }
        void U(string n, V3[] v) { f3(L(n), 2, new float[] { (float)v[0].x, (float)v[0].y, (float)v[0].z, (float)v[1].x, (float)v[1].y, (float)v[1].z }); }
        void U(string n, double a, double b, double c, double d) { f4(L(n), 1, new float[] { (float)a, (float)b, (float)c, (float)d }); }
        void U(string n, M3 m) { float[] f = new float[9]; for (int i = 0; i < 9; i++) f[i] = (float)m.m[i]; m3(L(n), 1, 1, f); }

        /// Renders and returns the hotspot position inside the canvas (pixels from top left).
        public PointF Draw(Pose p, List<Particle> parts, double pxu)
        {
            Resize((int)Math.Round(pxu * View));
            bindFb(0x8D40, fbo); glViewport(0, 0, Size, Size);
            Use(p.kind); U("uPulse", p.pulse);
            U("uRes", Size, Size); U("uPxu", pxu); U("uCenter", Mid.X, Mid.Y);
            U("uM", p.M); U("uC", p.C); U("uB", p.B); U("uBR", p.BR); U("uBP", p.bp); U("uH", p.H); U("uHM", p.HM);
            U("uEar", p.foldA, p.foldB, p.splayA, p.splayB);
            U("uSh", p.sh); U("uFp", p.fp); U("uHip", p.hip); U("uBp", p.bpw);
            U("uOpen", p.open); U("uHappy", p.happy); U("uChew", p.chew);
            U("uEye", new V3(Eye.R / 255.0, Eye.G / 255.0, Eye.B / 255.0));
            U("uCarrot", p.carrot.x, p.carrot.y, p.carrot.z, p.carrotW);
            U("uShadow", p.shadow.x, p.shadow.y, p.shadowW, p.shadowA);
            U("uOutline", Math.Max(1.1, pxu * 0.030)); U("uAlpha", p.alpha);
            glDrawArrays(4, 0, 3);
            glReadPixels(0, 0, Size, Size, 0x80E1, 0x1401, bits);

            float hx = (float)(Size / 2.0 + (p.anchor.x - Mid.X) * pxu), hy = (float)(Size / 2.0 - (p.anchor.y - Mid.Y) * pxu);
            foreach (Particle q in parts) Particle(q, hx + (float)(q.x * pxu), hy - (float)(q.y * pxu), (float)pxu, p.alpha);
            if (p.pawFree > 0.05)   // the paw is busy, so mark the exact click point
            {
                float r = (float)(pxu * 0.055); int a = (int)(230 * p.pawFree);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a, 255, 120, 145))) using (Pen w = new Pen(Color.FromArgb(a, Color.White), r * 0.7f))
                { gfx.DrawEllipse(w, hx - r, hy - r, r * 2, r * 2); gfx.FillEllipse(b, hx - r, hy - r, r * 2, r * 2); }
            }
            gfx.Flush();
            return new PointF(hx, hy);
        }

        void Particle(Particle q, float x, float y, float pxu, double alpha)
        {
            double k = q.age / q.life; float s = (float)(q.size * pxu);
            int a = (int)(255 * alpha * (k < 0.15 ? k / 0.15 : k > 0.6 ? (1 - k) / 0.4 : 1)); a = Math.Max(0, Math.Min(255, a));
            GraphicsState st = gfx.Save(); gfx.TranslateTransform(x, y);
            if (q.kind == 'o')
            {
                float r = s * (float)(0.25 + 0.6 * k);
                using (Pen p = new Pen(Color.FromArgb((int)(220 * (1 - k) * alpha), 255, 128, 152), pxu * 0.05f)) gfx.DrawEllipse(p, -r, -r, r * 2, r * 2);
            }
            else if (q.kind == 'd')
            {
                float r = s * (float)(0.6 + k);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a * 5 / 9, 190, 182, 200))) gfx.FillEllipse(b, -r, -r * 0.8f, r * 2, r * 1.6f);
            }
            else
            {
                gfx.RotateTransform((float)(q.rot * 40 + (q.kind == 's' ? k * 120 : 0)));
                using (GraphicsPath g = new GraphicsPath())
                {
                    Color c;
                    if (q.kind == 'h')
                    {
                        c = Color.FromArgb(a, 255, 122, 150);
                        g.AddBezier(0, s * 0.9f, -s * 1.5f, -s * 0.1f, -s * 0.8f, -s * 1.1f, 0, -s * 0.35f);
                        g.AddBezier(0, -s * 0.35f, s * 0.8f, -s * 1.1f, s * 1.5f, -s * 0.1f, 0, s * 0.9f);
                    }
                    else if (q.kind == 's')
                    {
                        c = Color.FromArgb(a, 255, 205, 80); PointF[] v = new PointF[10];
                        for (int i = 0; i < 10; i++) { double t = i * Math.PI / 5 - Math.PI / 2, r = i % 2 == 0 ? s : s * 0.48; v[i] = new PointF((float)(Math.Cos(t) * r), (float)(Math.Sin(t) * r)); }
                        g.AddPolygon(v);
                    }
                    else
                    {
                        c = Color.FromArgb(a, 128, 138, 205); float z = s * (float)(0.45 + 0.35 * k), t = z * 0.42f;
                        g.AddPolygon(new PointF[] { new PointF(-z, -z), new PointF(z, -z), new PointF(z, -z + t), new PointF(-z * 0.25f, z - t), new PointF(z, z - t), new PointF(z, z), new PointF(-z, z), new PointF(-z, z - t), new PointF(z * 0.25f, -z + t), new PointF(-z, -z + t) });
                    }
                    g.CloseFigure();
                    using (Pen o = new Pen(Color.FromArgb(a, Color.White), pxu * 0.07f)) { o.LineJoin = LineJoin.Round; gfx.DrawPath(o, g); }
                    using (SolidBrush b = new SolidBrush(c)) gfx.FillPath(b, g);
                }
            }
            gfx.Restore(st);
        }

        public Bitmap Snapshot() { gfx.Flush(); return new Bitmap(bmp); }

        public void Dispose()
        {
            FreeBitmap(); wglMakeCurrent(IntPtr.Zero, IntPtr.Zero); if (rc != IntPtr.Zero) wglDeleteContext(rc); rc = IntPtr.Zero; host.Dispose();
        }
    }
}
