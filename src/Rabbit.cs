// Behaviour and rig: turns mouse input into a rabbit pose. No Windows calls in here.
using System;
using System.Collections.Generic;

namespace BunnyCursor
{
    public struct V3
    {
        public double x, y, z;
        public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static V3 operator *(V3 a, double k) { return new V3(a.x * k, a.y * k, a.z * k); }
        public static V3 Lerp(V3 a, V3 b, double k) { return a + (b - a) * k; }
        public V3 RotZ(double a) { double c = Math.Cos(a), s = Math.Sin(a); return new V3(c * x - s * y, s * x + c * y, z); }
    }

    public class M3
    {
        public double[] m = new double[9]; // row-major
        public static M3 Of(params double[] v) { M3 r = new M3(); r.m = v; return r; }
        public static M3 X(double a) { double c = Math.Cos(a), s = Math.Sin(a); return Of(1, 0, 0, 0, c, -s, 0, s, c); }
        public static M3 Y(double a) { double c = Math.Cos(a), s = Math.Sin(a); return Of(c, 0, s, 0, 1, 0, -s, 0, c); }
        public static M3 Z(double a) { double c = Math.Cos(a), s = Math.Sin(a); return Of(c, -s, 0, s, c, 0, 0, 0, 1); }
        public static M3 operator *(M3 a, M3 b)
        {
            M3 r = new M3();
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                    for (int k = 0; k < 3; k++) r.m[i * 3 + j] += a.m[i * 3 + k] * b.m[k * 3 + j];
            return r;
        }
        public static V3 operator *(M3 a, V3 v)
        {
            return new V3(a.m[0] * v.x + a.m[1] * v.y + a.m[2] * v.z, a.m[3] * v.x + a.m[4] * v.y + a.m[5] * v.z, a.m[6] * v.x + a.m[7] * v.y + a.m[8] * v.z);
        }
        public V3 TMul(V3 v)
        {
            return new V3(m[0] * v.x + m[3] * v.y + m[6] * v.z, m[1] * v.x + m[4] * v.y + m[7] * v.z, m[2] * v.x + m[5] * v.y + m[8] * v.z);
        }
    }

    public class Input
    {
        public double x, y;          // pointer, physical pixels
        public bool left, right;
        public int wheel;            // notches since last frame
        public bool typing, link, busy;
    }

    public class Pose
    {
        public M3 M, HM;
        public V3 C, B, BR, H, carrot;
        public int kind; public double pulse;               // kind: 0 rabbit, 1 bear, 2 dog, 3 child, 4 shark, 5 dwarf rabbit
        public double bp, open = 1, happy, chew, carrotW, alpha = 1;
        public double foldA, foldB, splayA, splayB;
        public V3[] sh = new V3[2], fp = new V3[2], hip = new V3[2], bpw = new V3[2];
        public V3 anchor, shadow;    // view space
        public double shadowW, shadowA, pawFree;
    }

    public enum Act { None, Wash, Eat, Peri, Sleep, Binky, Flop }

    public class Particle
    {
        public char kind;            // h heart, s star, z sleep, o ring, d dust
        public double x, y, vx, vy, age, life, size, rot;
    }

    public class Rabbit
    {
        public readonly List<Particle> Parts = new List<Particle>();   // view units, relative to the hotspot
        public Act act = Act.None;
        public double idle;
        /// Chasing pets have their own place on screen and run to the pointer; the others are pinned to it.
        public bool Chase; public double AX, AY, Gap = 0.30;      // Gap: how far beside the pointer it waits
        protected double air, sw, hopAmp, hop, hz, u;
        protected readonly Random rnd = new Random();
        protected readonly double[] w = new double[7];
        protected double time, actT, lastX, lastY, vx, vy, speed, theta = 2.2, tilt, phase, move, sit, drag, type, link, tap, tapR, spin, spinV, ball;
        protected double lagX, lagY, lagVX, lagVY, ears, blinkT = 2, blink, nextAct = 5, earTw, earTwT = 3, dragT, clickAge = 9, twitchSide = 1, alpha = 1, zT, starT;
        protected int face = -1; bool pl, pr, first = true, placed;
        readonly List<double> turns = new List<double>(); double turnDir, turnDist;

        protected static double Cl(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
        protected static double Mix(double a, double b, double k) { return a + (b - a) * k; }
        protected static double Ease(double cur, double target, double rate, double dt) { return target + (cur - target) * Math.Exp(-rate * dt); }

        public void Place(double x, double y) { AX = x; AY = y; placed = true; }
        public static readonly string[] Names = { "白色侏儒兔", "愛心小熊", "棉花小狗", "小雲", "波波", "雪球" }, Files = { "rabbit", "bear", "dog", "kid", "shark", "bunny" };
        public static Rabbit New(int kind) { return kind == 5 ? new Bunny() : kind == 4 ? new Shark() : kind == 3 ? new Kid() : kind == 2 ? new Dog() : kind == 1 ? new Bear() : new Rabbit(); }
        /// First appearance, right after the loading picture.
        public virtual void Greet() { Start(Act.Binky); }
        public bool Loading; public const double Loop = 2 * Math.PI / 2.9;     // Loading: the eating pose used for that picture
        public void Start(Act a) { act = a; actT = 0; }
        protected void Emit(char k, double x, double y, double vx, double vy, double life, double size)
        {
            if (Parts.Count < 40) Parts.Add(new Particle { kind = k, x = x, y = y, vx = vx, vy = vy, life = life, size = size, rot = rnd.NextDouble() * 0.8 - 0.4 });
        }

        public bool Lively { get { return move > 0.03 || w[5] > 0.03 || w[6] > 0.03 || ball > 0.03 || tap > 0.03 || drag > 0.03 || type > 0.03 || Parts.Count > 0 && act != Act.Sleep || w[1] > .1 || w[2] > .1; } }
        public bool Asleep { get { return act == Act.Sleep && w[4] > 0.98; } }

        public Pose Step(double dt, Input n, double pxu)
        {
            dt = Cl(dt, 0.001, 0.05); time += dt; actT += dt; clickAge += dt;
            if (first) { lastX = n.x; lastY = n.y; if (!placed) { AX = n.x - (Chase ? face * Gap * pxu : 0); AY = n.y; } first = false; }
            double dx = (n.x - lastX) / pxu, dy = -(n.y - lastY) / pxu; lastX = n.x; lastY = n.y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            double mdx = dx, mdy = dy;                          // how far the pet itself moves this frame
            if (Chase)
            {
                double near = 1 - Math.Max(tap, n.left ? 1 : drag);     // stands a little beside the dot, steps in to touch it
                double gx = n.x - face * Gap * near * pxu, gy = n.y + 0.10 * near * pxu;
                double ex = gx - AX, ey = gy - AY, far = Math.Sqrt(ex * ex + ey * ey) / pxu;
                double f = act == Act.Flop && far < 2.5 ? 0 : 1 - Math.Exp(-(n.left ? 22 : 7.5) * dt);
                if (far * f < 0.0015) f = far < 0.02 ? 1 : f;
                AX += ex * f; AY += ey * f; mdx = ex * f / pxu; mdy = -ey * f / pxu;
                double side = (n.x - AX) / pxu; if (Math.Abs(side) > 0.8 && !n.left) face = side > 0 ? 1 : -1;
            }
            vx = Ease(vx, mdx / dt, 16, dt); vy = Ease(vy, mdy / dt, 16, dt);
            speed = Math.Sqrt(vx * vx + vy * vy);
            bool moving = speed > 0.7;
            bool woke = dist > 0.02 || n.left || n.right || n.wheel != 0;

            // ---- events -------------------------------------------------
            if (woke) { idle = 0; nextAct = 5 + rnd.NextDouble() * 3; if (act != Act.Flop && act != Act.Binky) act = Act.None; }
            else idle += dt;
            if (n.typing) { idle = 0; if (act != Act.Flop) act = Act.None; }

            if (n.left && !pl)
            {
                if (clickAge < 0.42 && act != Act.Flop) { Start(Act.Binky); clickAge = 9; }
                else clickAge = 0;
                tap = 1; dragT = 0; Emit('o', 0, 0, 0, 0, 0.38, 0.5);
            }
            if (n.right && !pr) { tapR = 1; twitchSide = -twitchSide; Emit('o', 0, 0, 0, 0, 0.38, 0.4); }
            if (n.left) dragT += dist; pl = n.left; pr = n.right;
            if (n.wheel != 0) { spinV = Cl(spinV + n.wheel * 7.0, -22, 22); if (act != Act.Flop) act = Act.None; }

            // shaking: count quick changes of direction
            if (Math.Abs(dx) > 0.015)
            {
                double s = Math.Sign(dx);
                if (s != turnDir) { if (turnDist > 0.9) turns.Add(time); turnDir = s; turnDist = 0; }
                turnDist += Math.Abs(dx);
            }
            turns.RemoveAll(delegate(double q) { return time - q > 1.1; });
            if (act != Act.Flop && !n.left)
            {
                if (turns.Count >= 8) { Start(Act.Flop); turns.Clear(); }
                else if (turns.Count == 4 && time - turns[3] < dt * 1.5)
                    for (int i = 0; i < 4; i++) Emit('h', (rnd.NextDouble() - 0.5) * 1.6 - face * 0.5, 1.5 + rnd.NextDouble() * 0.5, (rnd.NextDouble() - 0.5) * 0.5, 0.75, 1.2, 0.17);
            }
            if (act == Act.Flop && actT > 2.6) act = Act.None;
            if (act == Act.Binky && actT > 0.72) act = Act.None;
            if (act == Act.Wash && actT > 3.4 || act == Act.Eat && actT > 5.2 && !n.busy || act == Act.Peri && actT > 2.8) { act = Act.None; nextAct = idle + 3.5 + rnd.NextDouble() * 5; }
            if (n.busy && idle > 0.6 && act == Act.None) Start(Act.Eat);
            if (act == Act.None && idle > nextAct && !n.left)
            {
                if (idle > 28) Start(Act.Sleep);
                else { int r = rnd.Next(5); Start(r < 2 ? Act.Wash : r < 4 ? Act.Eat : Act.Peri); }
            }
            for (int i = 1; i < 7; i++) w[i] = Ease(w[i], (int)act == i ? 1 : 0, i == 5 ? 22 : i == 4 ? 3 : i == 6 ? 11 : 9, dt);

            // ---- smoothed drives ---------------------------------------
            bool dragging = n.left && dragT > 0.12;
            move = Ease(move, moving && !dragging ? 1 : 0, moving ? 14 : 7, dt);
            sit = Ease(sit, !moving && idle > 0.7 && act != Act.Sleep ? 1 : 0, 5, dt);
            drag = Ease(drag, dragging ? 1 : 0, 14, dt);
            type = Ease(type, n.typing ? 1 : 0, 9, dt);
            link = Ease(link, n.link ? 1 : 0, 14, dt);
            tap = Ease(tap, n.left && !dragging ? 0.75 : 0, 13, dt); tapR = Ease(tapR, 0, 5, dt);
            alpha = Ease(alpha, n.typing ? 0.45 : 1, 6, dt);
            if (Math.Abs(vx) > (dragging ? 4 : 1.3) && (!Chase || dragging)) face = vx > 0 ? 1 : -1;
            double off = moving ? 0.66 : Mix(0.80, 1.08, sit);           // radians away from pure profile
            theta = Ease(theta, face > 0 ? off : Math.PI - off, 11, dt);
            tilt = Ease(tilt, moving ? Cl(Math.Atan2(vy, Math.Abs(vx) + 2.0), -0.62, 0.62) * 0.85 : 0, 9, dt);

            hz = Cl(1.9 + speed * 0.13, 1.9, 4.4);
            if (moving && !dragging) phase += hz * dt;
            else { double f = phase - Math.Floor(phase); if (f > 0.02) phase = f > 0.97 ? Math.Floor(phase) + 1 : phase + 3.2 * dt; }
            u = phase - Math.Floor(phase); air = Math.Sin(Math.PI * u); sw = Math.Cos(Math.PI * u);
            hopAmp = Math.Max(move, u > 0.02 ? 0.35 : 0);
            hop = air * hopAmp * Cl(0.20 + speed * 0.012, 0.20, 0.34);

            spin += spinV * dt; spinV = Ease(spinV, 0, 2.6, dt);
            ball = Ease(ball, Math.Abs(spinV) > 2.2 ? 1 : 0, 14, dt);
            if (Math.Abs(spinV) <= 2.2) { double whole0 = Math.Round(spin / (2 * Math.PI)) * 2 * Math.PI; spin = Ease(spin, whole0, 9, dt); }

            // body trails the paw on a soft spring
            lagVX += (-lagX * 260 - lagVX * 22) * dt; lagVY += (-lagY * 260 - lagVY * 22) * dt;
            lagX = Cl(lagX + lagVX * dt - mdx * 0.35, -0.20, 0.20); lagY = Cl(lagY + lagVY * dt - mdy * 0.35, -0.13, 0.13);

            blinkT -= dt; if (blinkT < 0) { blinkT = 1.8 + rnd.NextDouble() * 3.5; blink = 1; }
            blink = Math.Max(0, blink - dt * 6.5);
            earTwT -= dt; if (earTwT < 0) { earTwT = 1.5 + rnd.NextDouble() * 3.5; earTw = 1; twitchSide = rnd.Next(2) * 2 - 1; }
            earTw = Math.Max(0, earTw - dt * 3);
            ears = Ease(ears, Cl(0.10 + 0.075 * speed, 0, 1.25) * Math.Max(move, drag) + drag * 0.5, 10, dt);

            Pose p = Build(dt, n);
            for (int i = Parts.Count - 1; i >= 0; i--)
            {
                Particle q = Parts[i]; q.age += dt; q.x += q.vx * dt; q.y += q.vy * dt;
                if (q.age >= q.life) Parts.RemoveAt(i);
            }
            return p;
        }

        protected virtual Pose Build(double dt, Input n)
        {
            double wash = w[1], eat = w[2], peri = w[3], sleep = w[4], bink = w[5], flop = w[6];
            double breathe = Math.Sin(time * Mix(3.4, 1.7, sleep));
            double bt = Cl(actT / 0.66, 0, 1), jump = bink * Math.Sin(Math.PI * bt);
            double up = Cl(wash * 0.75 + eat * 0.65 + peri, 0, 1);

            Pose p = new Pose();
            p.C = new V3(-0.05, 0.85, 0);
            M3 cam = M3.X(0.20) * M3.Y(-theta);
            M3 M0 = cam; double lift = hop * 0.75;
            double roll = flop * 1.75 + jump * 0.45 * Math.Sin(bt * 6.28), whole = tilt + sw * hopAmp * 0.17;
            p.M = cam * M3.Y(jump * 0.9 * Math.Sin(bt * 6.28)) * M3.X(roll) * M3.Z(whole - spin);

            V3 lag = M0.TMul(new V3(lagX, lagY, 0)); lag.y = lagY;
            double yOff = hop + jump * 0.75 - flop * 0.12;
            V3 off3 = new V3(lag.x - drag * 0.17, lag.y + yOff - tap * 0.05, lag.z);

            double squash = tap * 0.09 + (1 - air) * hopAmp * 0.05;
            p.bp = Mix(0.10, 0.42, sit) + up * 0.55 + sw * hopAmp * 0.16 - drag * 0.12 - sleep * 0.38 - tap * 0.10;
            p.B = new V3(-0.31 + up * 0.10 + sit * 0.05, 0.59 + up * 0.10 + peri * 0.10 - sleep * 0.15 - squash * 0.5, 0) + off3;
            p.BR = new V3(0.55 * (1 + 0.10 * air * hopAmp + drag * 0.10 + squash * 0.5), 0.475 * (1 + breathe * 0.012 * (1 + sleep * 2) - squash), 0.475 * (1 + squash * 0.4 + sleep * 0.08));
            p.H = new V3(0.26 - up * 0.14 - sit * 0.05 - drag * 0.02, 1.13 + sit * 0.05 + up * 0.13 + peri * 0.24 - sleep * 0.36 - drag * 0.16 - squash * 1.1 - type * 0.06 + breathe * 0.008, 0) + off3 * 0.92;
            if (ball > 0.001)
            {
                p.H = V3.Lerp(p.H, p.C + new V3(0.20, 0.16, 0), ball); p.B = V3.Lerp(p.B, p.C + new V3(-0.16, -0.06, 0), ball);
                p.BR = V3.Lerp(p.BR, new V3(0.56, 0.52, 0.52), ball);
            }

            double nod = -0.06 + sleep * -0.16 - drag * 0.10 - eat * (0.10 + 0.05 * Math.Sin(time * 13)) - wash * (0.16 + 0.10 * Math.Sin(time * 9)) + peri * 0.10 - type * 0.18 - sw * hopAmp * 0.12 - tap * 0.16 - whole * 0.35;
            double look = peri * Math.Sin(actT * 2.6) * 0.5 + (1 - peri) * sit * 0.18 * Math.Sin(time * 0.7);
            double htilt = tapR * 0.32 * twitchSide + link * 0.10 + wash * 0.14 * Math.Sin(time * 4.5) + flop * 0.2 * Math.Sin(time * 5);
            p.HM = M3.Y(look) * M3.Z(nod) * M3.X(htilt);

            double lay = ears + sleep * 1.05 + ball * 1.3 + wash * 0.35 - link * 0.12 - peri * 0.10 + jump * 0.5;
            double flap = 0.16 * sw * hopAmp;
            p.foldA = Cl(0.12 + lay + flap + (twitchSide > 0 ? earTw * 0.35 * Math.Sin(earTw * 14) : 0) + tapR * 0.5 * Math.Sin(time * 26), -0.25, 1.5);
            p.foldB = Cl(0.12 + lay + flap * 0.8 + (twitchSide < 0 ? earTw * 0.35 * Math.Sin(earTw * 14) : 0) - tapR * 0.5 * Math.Sin(time * 26), -0.25, 1.5);
            p.splayA = p.splayB = 0.17 + sleep * 0.12 - link * 0.06 + flop * 0.35;

            // feet. "k" fades which front paw is the pointing one as the rabbit turns round.
            double k = Cl(0.5 + Math.Cos(theta) * 1.4, 0, 1); k = k * k * (3 - 2 * k);
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1, lead = i == 0 ? 1 - k : k;
                p.sh[i] = p.B + new V3(0.36, -0.10, 0.20 * s).RotZ(p.bp * 0.6);
                p.hip[i] = p.B + new V3(-0.24, -0.14, 0.27 * s).RotZ(p.bp * 0.3);
                V3 point = new V3(0.52, 0.13 + lift, 0.19 * s);
                V3 rest = new V3(0.24 + 0.24 * air * hopAmp + off3.x * 0.4, 0.13 + yOff * 0.75, 0.20 * s + off3.z * 0.4);
                V3 f = V3.Lerp(rest, point, Math.Max(lead * (1 - jump), drag));
                if (type > 0.001) f.y += type * 0.17 * Math.Max(0, Math.Sin(time * 17 + (i == 0 ? 0 : Math.PI)));
                double rub = Math.Sin(time * 9 + (i == 0 ? 0 : 0.6));
                V3 face0 = p.H + new V3(0.50, -0.20 + rub * 0.13, (0.20 + 0.03 * rub) * s);
                V3 hold = p.H + new V3(0.47, -0.40, 0.11 * s);
                V3 chest = p.B + new V3(0.46, 0.12 + 0.03 * Math.Sin(time * 5), 0.17 * s);
                f = V3.Lerp(f, face0, wash); f = V3.Lerp(f, hold, eat); f = V3.Lerp(f, chest, peri);
                f = V3.Lerp(f, new V3(0.34, 0.12, 0.15 * s), sleep);
                f = V3.Lerp(f, p.B + new V3(0.50, -0.30 + 0.05 * Math.Sin(time * 7 + i), 0.27 * s), flop);
                f = V3.Lerp(f, p.C + new V3(0.34, -0.34, 0.16 * s), ball);
                p.fp[i] = f;
                V3 b = new V3(-0.40 + up * 0.10 - 0.42 * sw * hopAmp + off3.x * 0.6, 0.105 + yOff * 0.85 + Math.Max(0, sw) * hopAmp * 0.03, 0.29 * s + off3.z * 0.6);
                b = V3.Lerp(b, p.B + new V3(-0.62, -0.34, 0.30 * s), jump * 0.8);
                b = V3.Lerp(b, p.B + new V3(-0.36, -0.46 + 0.05 * Math.Sin(time * 6 + i * 2), 0.31 * s), flop);
                b = V3.Lerp(b, p.C + new V3(-0.06, -0.50, 0.20 * s), ball);
                p.bpw[i] = b;
            }
            p.carrotW = Cl((eat - 0.35) * 1.6, 0, 1);
            p.carrot = p.H + new V3(0.64 - 0.02 * Cl(actT, 0, 5), -0.31 + 0.02 * Math.Sin(time * 13), 0);
            p.chew = eat * (0.5 + 0.5 * Math.Sin(time * 13));

            double shut = blink > 0 ? Math.Sin(blink * Math.PI) : 0;
            p.open = Cl(1 - shut - sleep * 1.2 - wash * 0.95 - flop * 1.1 - jump * 1.1 - ball - drag * 0.32 - eat * 0.12, 0, 1);
            p.happy = Cl(jump * 2 + wash + flop, 0, 1);
            p.alpha = alpha;

            V3 anc = V3.Lerp(new V3(0.63, 0.09 + lift, 0.19), new V3(0.63, 0.09 + lift, -0.19), k);
            p.anchor = cam * M3.Z(whole) * (anc - p.C);   // follows the tilt, but not rolls and somersaults
            p.pawFree = Cl(Math.Max(Math.Max(ball, flop), Math.Max(wash, Math.Max(eat, Math.Max(peri, Math.Max(jump, sleep))))), 0, 1);
            p.shadow = M0 * (new V3(p.B.x * 0.8 + 0.06, 0.02, off3.z * 0.6) - p.C);
            p.shadowW = 0.80 * (1 - Cl(yOff, 0, 1) * 0.35) + flop * 0.1; p.shadowA = 0.30 * (1 - Cl(yOff, 0, 1) * 0.6);

            // ---- particles (relative to the hotspot) --------------------
            V3 head = p.M * (p.H - p.C) - p.anchor;
            if (act == Act.Sleep && w[4] > 0.7) { zT -= dt; if (zT < 0) { zT = 1.5; Emit('z', head.x + 0.35, head.y + 0.45, 0.16, 0.36, 2.4, 0.26); } }
            if (act == Act.Flop && actT < 2.2) { starT -= dt; if (starT < 0) { starT = 0.22; double a = time * 5; Emit('s', head.x + Math.Cos(a) * 0.55, head.y + 0.45 + Math.Sin(a) * 0.16, 0, 0.12, 0.7, 0.13); } }
            if (act == Act.Binky && actT < dt * 1.5) for (int i = 0; i < 3; i++) Emit('h', head.x + (i - 1) * 0.55, head.y + 1.0, (i - 1) * 0.35, 0.6, 1.0, 0.15);
            if (move > 0.6 && speed > 9 && u < hz * dt) { V3 r = p.M * (p.bpw[0] - p.C) - p.anchor; Emit('d', r.x, r.y + 0.02, -Math.Sign(vx) * 0.5, 0.22, 0.45, 0.13); }
            return p;
        }
    }
}
