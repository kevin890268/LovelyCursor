// A small cotton-fluffy white dog on four legs. Input handling is shared with the rabbit, following the pointer with the bear.
using System;

namespace BunnyCursor
{
    public class Dog : Rabbit
    {
        double pulse, wave, earA, earV, wag, wagP;
        public Dog() { Chase = true; }
        /// Starts where the loading picture stopped: sitting with the biscuit, then jumping up.
        public override void Greet() { theta = Math.PI - 1.08; sit = 1; w[2] = 1; Start(Act.Binky); }

        protected override Pose Build(double dt, Input n)
        {
            double scratch = w[1], eat = w[2], lookout = w[3], sleep = w[4], jumpW = w[5], flop = w[6];
            double jt = Cl(actT / 0.66, 0, 1), jump = jumpW * Math.Sin(Math.PI * jt), run = Cl((speed - 5) / 7, 0, 1), peek = type;
            double tau = 2 * Math.PI, still = (1 - move) * (1 - drag);
            double lie = Cl(Math.Max(Math.Max(sleep, peek), flop * 0.9), 0, 1) * still;                     // flat on the tummy
            double sitting = Cl(Math.Max(Math.Max(eat, scratch), Math.Max(lookout, sit * Cl((idle - 1.2) * 1.5, 0, 1))), 0, 1) * still * (1 - lie);
            double breathe = Math.Sin(time * Mix(3.2, 1.6, sleep));
            pulse = Ease(pulse, act == Act.Binky ? 1 : 0, 9, dt);
            wave = Ease(wave, tapR > 0.12 || lookout > 0.5 ? 1 : 0, 10, dt);

            // floppy ears swing on a spring; the tail wags faster the happier it is
            earV += (-earA * 150 - earV * 8 + Math.Abs(lagX) * 210 - lagVY * 10) * dt; earA = Cl(earA + earV * dt, -0.5, 1.5);
            double glad = Cl(Math.Max(Math.Max(tap, jump), Math.Max(wave, Math.Max(eat, link))) + 0.45 * (1 - move), 0, 1) * (1 - sleep) * (1 - peek * 0.7);
            wag = Ease(wag, 0.25 + 0.75 * glad, 6, dt); wagP += dt * Mix(7, 19, glad) * (1 - sleep);

            // gait: a trot that turns into a bounding run
            double a = tau * phase, bob = (Math.Abs(Math.Sin(a)) * 0.05 * (1 - run) + Math.Max(0, Math.Sin(a)) * 0.20 * run) * hopAmp, rock = Math.Cos(a) * 0.20 * run * hopAmp;

            Pose p = new Pose(); p.kind = 2; p.C = new V3(0, 0.75, 0);
            M3 cam = M3.X(0.22) * M3.Y(-theta);
            double lean = tilt * 0.45 + rock + jump * 0.28 - tap * 0.05;
            p.M = cam * M3.X(Math.Sin(a) * hopAmp * 0.05 * (1 - run)) * M3.Z(lean - spin);
            V3 lag = cam.TMul(new V3(lagX, lagY, 0)); lag.y = lagY;
            double air = bob + jump * 0.58; V3 off = new V3(lag.x * 0.4, air + lag.y * 0.35, lag.z * 0.4), side = new V3(off.x, 0, off.z);

            p.B = new V3(0.15 - sitting * 0.10 - drag * 0.16 + lie * 0.04, 0.545 + sitting * 0.085 - lie * 0.215 - tap * 0.05 + drag * 0.02 + breathe * 0.005, 0) + off;
            p.BR = new V3(-0.33 + sitting * 0.06 - drag * 0.06, 0.525 - sitting * 0.205 - lie * 0.215 - drag * 0.16 + breathe * 0.004, 0) + off;
            p.H = new V3(0.40 - sitting * 0.14 - drag * 0.20 + lie * 0.10 + eat * 0.03, 1.080 + sitting * 0.110 - lie * 0.480 - tap * 0.07 - sleep * 0.05 - eat * 0.03 + breathe * 0.008, 0) + off + new V3(-lag.x * 0.2, -Math.Abs(lagY) * 0.1, -lag.z * 0.2);

            double dip = 0.5 - 0.5 * Math.Cos(actT * 2.9), gnaw = eat * Cl(dip * 1.8 - 0.5, 0, 1), chewing = Math.Sin(time * 13);
            double nod = -0.02 - tap * 0.16 + drag * 0.16 - lean * 0.6 - sleep * 0.10 - peek * 0.14 - eat * 0.12 + gnaw * chewing * 0.035 + jump * 0.14 + lookout * 0.10;
            double look = lookout * Math.Sin(actT * 2.3) * 0.5 + sitting * (1 - eat) * (1 - scratch) * 0.18 * Math.Sin(time * 0.8);
            double roll = tapR * 0.24 * twitchSide + wave * 0.12 + link * 0.20 + sleep * 0.12 + flop * 0.16 * Math.Sin(time * 5) + gnaw * 0.12 + scratch * 0.22 * Math.Sign(Math.Cos(theta)) + Math.Sin(time * 1.1) * 0.03;
            p.HM = M3.Y(look) * M3.Z(nod) * M3.X(roll);
            double fly = earA + ears * 0.45 + jump * 0.9 + link * 0.15 + wave * 0.1;
            p.foldA = Cl(fly + (twitchSide > 0 ? earTw * Math.Abs(Math.Sin(earTw * 9)) * 0.5 : 0) + Math.Sin(a) * hopAmp * 0.12, -0.15, 1.7);
            p.foldB = Cl(fly + (twitchSide < 0 ? earTw * Math.Abs(Math.Sin(earTw * 9)) * 0.5 : 0) - Math.Sin(a) * hopAmp * 0.12, -0.15, 1.7);
            p.splayA = Math.Sin(wagP) * wag; p.splayB = Cl(1 - sleep * 0.9 - peek * 0.5 - ball, 0, 1);      // tail: swing, how high

            double k = Cl(0.5 + Math.Cos(theta) * 1.4, 0, 1); k = k * k * (3 - 2 * k);
            V3 reach = new V3(0.80, 0.40, Mix(0.13, -0.13, k));
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1, lead = i == 0 ? 1 - k : k, near = 1 - lead;
                p.sh[i] = p.B + new V3(0.10, -0.06, 0.155 * s); p.hip[i] = p.BR + new V3(-0.02, -0.05, 0.165 * s);
                double front = a + (i == 0 ? 0 : Math.PI) * (1 - run) + (i == 0 ? 0 : 0.5) * run, back = a + (i == 0 ? Math.PI : 0) * (1 - run) + (2.6 + (i == 0 ? 0 : 0.5)) * run;
                double stride = Mix(0.15, 0.34, run) * hopAmp, up = Mix(0.09, 0.15, run) * hopAmp;

                V3 f = new V3(0.27 + Math.Cos(front) * stride, 0.085 + Math.Max(0, Math.Sin(front)) * up + jump * 0.66, 0.165 * s) + side;
                f = V3.Lerp(f, new V3(0.25, 0.085, 0.150 * s) + side, sitting);
                f = V3.Lerp(f, new V3(0.66, 0.085, 0.190 * s) + side, lie);
                f = V3.Lerp(f, reach, tap * lead);
                f = V3.Lerp(f, new V3(0.80, 0.36, 0.12 * s), drag);
                f = V3.Lerp(f, p.H + new V3(0.10, -0.02 + 0.06 * Math.Sin(time * 13), 0.60 * s), wave * near * (1 - drag) * (1 - eat) * (1 - sleep));
                f = V3.Lerp(f, p.H + new V3(0.24, -0.30, 0.46 * s), jump);
                f = V3.Lerp(f, p.H + new V3(0.440, 0.060, 0.175 * s), peek * still);                         // no peeking while you type
                V3 hold = p.B + V3.Lerp(new V3(0.42, -0.02, 0), new V3(0.50, 0.20, 0), dip) + new V3(-0.02, -0.03, 0.150 * s);
                f = V3.Lerp(f, hold, eat);
                f = V3.Lerp(f, p.C + new V3(0.20, -0.26, 0.14 * s), ball);
                p.fp[i] = f;

                V3 g = new V3(-0.36 + Math.Cos(back) * stride, 0.085 + Math.Max(0, Math.Sin(back)) * up + jump * 0.50, 0.175 * s) + side;
                g = V3.Lerp(g, new V3(0.02, 0.085, 0.300 * s) + side, sitting);
                g = V3.Lerp(g, new V3(-0.16, 0.085, 0.300 * s) + side, lie);
                g = V3.Lerp(g, new V3(-0.02 - 0.05 * Math.Sin(time * 18 + i * 3), 0.085, 0.24 * s), drag);
                g = V3.Lerp(g, p.H + new V3(-0.06, -0.20 + 0.07 * Math.Sin(time * 26), 0.48 * s), scratch * near);   // scratches behind the ear
                g = V3.Lerp(g, p.C + new V3(0.02, -0.30, 0.16 * s), ball);
                p.bpw[i] = g;
            }
            if (ball > 0.001)
            {
                p.B = V3.Lerp(p.B, p.C + new V3(0.06, -0.04, 0), ball); p.BR = V3.Lerp(p.BR, p.C + new V3(-0.14, -0.04, 0), ball); p.H = V3.Lerp(p.H, p.C + new V3(0.15, 0.10, 0), ball);
                for (int i = 0; i < 2; i++) { double s = i == 0 ? 1 : -1; p.sh[i] = p.B + new V3(0.08, -0.06, 0.14 * s); p.hip[i] = p.BR + new V3(0, -0.06, 0.15 * s); }
            }

            p.carrotW = Cl((eat - 0.30) * 1.7, 0, 1);
            p.carrot = p.B + V3.Lerp(new V3(0.46, 0.05, 0), new V3(0.54, 0.27, 0), dip);
            p.chew = Math.Max(Math.Max(jump, run * move), Math.Max(tapR * 0.8, gnaw * (0.5 + 0.5 * chewing)));
            p.pulse = pulse * (0.5 + 0.5 * Math.Sin(time * 16));
            double shut = blink > 0 ? Math.Sin(blink * Math.PI) : 0;
            p.open = Cl(1 - shut - sleep * 1.2 - scratch - flop * 1.1 - jump * 1.2 - peek - ball - drag * 0.2 - gnaw * 1.1, 0, 1);
            p.happy = sleep > 0.4 ? 0 : 1; p.alpha = alpha;

            p.anchor = cam * (reach + new V3(0.12, -0.02, 0) - p.C);
            p.shadow = cam * (new V3((p.B.x + p.BR.x) * 0.5 + 0.06, 0, off.z * 0.5) - p.C); p.shadow.x += 0.08;
            p.shadowW = (0.74 + lie * 0.10) * (1 - Cl(air, 0, 1) * 0.35); p.shadowA = 0.23 * (1 - Cl(air, 0, 1) * 0.5);

            V3 head = p.M * (p.H - p.C) - p.anchor;
            if (act == Act.Sleep && w[4] > 0.7) { zT -= dt; if (zT < 0) { zT = 1.5; Emit('z', head.x + 0.45, head.y + 0.45, 0.16, 0.34, 2.4, 0.25); } }
            if (act == Act.Flop && actT < 2.2) { starT -= dt; if (starT < 0) { starT = 0.2; double q = time * 5; Emit('s', head.x + Math.Cos(q) * 0.55, head.y + 0.62 + Math.Sin(q) * 0.12, 0, 0.10, 0.7, 0.13); } }
            if (act == Act.Binky && actT < dt * 1.5) for (int i = 0; i < 4; i++) Emit('h', head.x + (i - 1.5) * 0.52, head.y + 0.72 + (i % 2) * 0.15, (i - 1.5) * 0.35, 0.5, 1.1, 0.15);
            return p;
        }
    }
}
