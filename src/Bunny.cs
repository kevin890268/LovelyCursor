// Snowball, a round white dwarf rabbit that hops beside the normal pointer.
using System;

namespace BunnyCursor
{
    public class Bunny : Rabbit
    {
        double wave, earA, earV, wag, wagP, nose;
        public Bunny() { Chase = true; }
        /// Starts where the loading picture stopped: sitting with the carrot, then jumping up.
        public override void Greet() { theta = Math.PI - 1.08; sit = 1; w[2] = 1; Start(Act.Binky); }

        protected override Pose Build(double dt, Input n)
        {
            double scratch = w[1], eat = w[2], lookout = w[3], sleep = w[4], jumpW = w[5], flop = w[6];
            double jt = Cl(actT / 0.66, 0, 1), jump = jumpW * Math.Sin(Math.PI * jt), run = Cl((speed - 5) / 7, 0, 1), peek = type;
            double tau = 2 * Math.PI, still = (1 - move) * (1 - drag);
            double lie = Cl(Math.Max(Math.Max(sleep, peek), flop * 0.9), 0, 1) * still;                     // flat on the tummy
            double sitting = Cl(Math.Max(Math.Max(eat, scratch), Math.Max(lookout, sit * Cl((idle - 1.2) * 1.5, 0, 1))), 0, 1) * still * (1 - lie);
            double breathe = Math.Sin(time * Mix(3.2, 1.6, sleep));
            wave = Ease(wave, tapR > 0.12 ? 1 : 0, 10, dt);

            // the ears swing on a spring; the tail flicks when it is happy
            earV += (-earA * 150 - earV * 8 + Math.Abs(lagX) * 210 - lagVY * 10) * dt; earA = Cl(earA + earV * dt, -0.5, 1.5);
            double glad = Cl(Math.Max(Math.Max(tap, jump), Math.Max(wave, Math.Max(eat, link))) + 0.45 * (1 - move), 0, 1) * (1 - sleep) * (1 - peek * 0.7);
            wag = Ease(wag, 0.25 + 0.75 * glad, 6, dt); wagP += dt * Mix(5, 17, glad) * (1 - sleep);
            nose += dt * Mix(15, 24, glad) * (1 - sleep * 0.8);

            // gait: always a hop, longer and higher when it hurries
            double a = tau * phase, bob = Math.Max(0, Math.Sin(a)) * Mix(0.15, 0.26, run) * hopAmp, rock = Math.Cos(a) * Mix(0.12, 0.22, run) * hopAmp;

            Pose p = new Pose(); p.kind = 5; p.C = new V3(0, 0.75, 0);
            M3 cam = M3.X(0.22) * M3.Y(-theta);
            double lean = tilt * 0.45 + rock + jump * 0.28 - tap * 0.05;
            p.M = cam * M3.Z(lean - spin);
            V3 lag = cam.TMul(new V3(lagX, lagY, 0)); lag.y = lagY;
            double air = bob + jump * 0.58; V3 off = new V3(lag.x * 0.4, air + lag.y * 0.35, lag.z * 0.4), side = new V3(off.x, 0, off.z);

            p.B = new V3(0.13 - sitting * 0.10 - lookout * 0.08 - drag * 0.16 + lie * 0.04, 0.383 + sitting * 0.042 - lie * 0.036 + lookout * 0.26 - tap * 0.05 + drag * 0.02 + breathe * 0.005, 0) + off;
            p.BR = new V3(-0.24 + sitting * 0.05 - drag * 0.06, 0.383 - sitting * 0.015 - lie * 0.025 - drag * 0.01 + breathe * 0.004, 0) + off;
            p.H = new V3(0.25 - sitting * 0.10 - lookout * 0.09 - drag * 0.16 + lie * 0.08 + eat * 0.03, 0.805 + sitting * 0.045 - lie * 0.190 + lookout * 0.29 - tap * 0.07 - sleep * 0.05 - eat * 0.03 + breathe * 0.008, 0) + off + new V3(-lag.x * 0.2, -Math.Abs(lagY) * 0.1, -lag.z * 0.2);

            double dip = 0.5 - 0.5 * Math.Cos(actT * 2.9), gnaw = eat * Cl(dip * 1.8 - 0.5, 0, 1), chewing = Math.Sin(time * 13);
            double nod = -0.02 - tap * 0.16 + drag * 0.16 - lean * 0.6 - sleep * 0.10 - peek * 0.14 - eat * 0.12 + gnaw * chewing * 0.035 + jump * 0.14 + lookout * 0.10;
            double look = lookout * Math.Sin(actT * 2.3) * 0.5 + sitting * (1 - eat) * (1 - scratch) * 0.18 * Math.Sin(time * 0.8);
            double roll = tapR * 0.24 * twitchSide + wave * 0.12 + link * 0.20 + sleep * 0.12 + flop * 0.16 * Math.Sin(time * 5) + gnaw * 0.12 + scratch * 0.10 * Math.Sin(time * 5) + Math.Sin(time * 1.1) * 0.03;
            p.HM = M3.Y(look) * M3.Z(nod) * M3.X(roll);
            double fly = earA * 0.7 + ears * 0.35 + run * move * 0.55 + jump * 0.35 + peek * 1.0 + sleep * 1.15 + drag * 0.5 + ball - lookout * 0.15;
            p.foldA = Cl(fly + (twitchSide > 0 ? earTw * Math.Abs(Math.Sin(earTw * 9)) * 0.5 : 0) + Math.Sin(a) * hopAmp * 0.12, -0.15, 1.7);
            p.foldB = Cl(fly + (twitchSide < 0 ? earTw * Math.Abs(Math.Sin(earTw * 9)) * 0.5 : 0) - Math.Sin(a) * hopAmp * 0.12, -0.15, 1.7);
            p.splayA = Math.Sin(wagP) * wag; p.splayB = Cl(1 - sleep * 0.9 - peek * 0.5 - ball, 0, 1);      // tail: swing, how high

            double k = Cl(0.5 + Math.Cos(theta) * 1.4, 0, 1); k = k * k * (3 - 2 * k);
            V3 reach = new V3(0.66, 0.30, Mix(0.13, -0.13, k));
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1, lead = i == 0 ? 1 - k : k, near = 1 - lead;
                p.sh[i] = p.B + new V3(0.10, -0.06, 0.150 * s); p.hip[i] = p.BR + new V3(0.02, -0.08, 0.165 * s);
                double front = a + (i == 0 ? 0 : 0.35), back = a + 2.6 + (i == 0 ? 0 : 0.25);
                double stride = Mix(0.12, 0.24, run) * hopAmp, up = Mix(0.09, 0.15, run) * hopAmp;

                V3 f = new V3(0.28 + Math.Cos(front) * stride, 0.075 + Math.Max(0, Math.Sin(front)) * up + jump * 0.66, 0.165 * s) + side;
                f = V3.Lerp(f, new V3(0.29, 0.075, 0.165 * s) + side, sitting);
                f = V3.Lerp(f, new V3(0.53, 0.075, 0.195 * s) + side, lie);
                f = V3.Lerp(f, reach, tap * lead);
                f = V3.Lerp(f, new V3(0.68, 0.29, 0.12 * s), drag);
                f = V3.Lerp(f, p.H + new V3(0.10, -0.02 + 0.06 * Math.Sin(time * 13), 0.60 * s), wave * near * (1 - drag) * (1 - eat) * (1 - sleep));
                f = V3.Lerp(f, p.H + new V3(0.22, -0.34, 0.42 * s), jump);
                f = V3.Lerp(f, p.H + new V3(0.440, 0.015, 0.225 * s), peek * still);                         // no peeking while you type
                f = V3.Lerp(f, p.H + new V3(0.415, -0.060 + 0.09 * Math.Sin(time * 9), 0.200 * s), scratch);   // washes its face with both paws
                f = V3.Lerp(f, p.B + new V3(0.370, -0.020, 0.110 * s), lookout);
                V3 hold = p.B + V3.Lerp(new V3(0.46, -0.07, 0), new V3(0.51, 0.035, 0), dip) + new V3(-0.02, -0.03, 0.120 * s);
                f = V3.Lerp(f, hold, eat);
                f = V3.Lerp(f, p.C + new V3(0.20, -0.26, 0.14 * s), ball);
                p.fp[i] = f;

                V3 g = new V3(-0.22 + Math.Cos(back) * stride, 0.085 + Math.Max(0, Math.Sin(back)) * up + jump * 0.50, 0.175 * s) + side;
                g = V3.Lerp(g, new V3(0.08, 0.075, 0.305 * s) + side, sitting);
                g = V3.Lerp(g, new V3(-0.08, 0.080, 0.305 * s) + side, lie);
                g = V3.Lerp(g, new V3(-0.02 - 0.05 * Math.Sin(time * 18 + i * 3), 0.085, 0.24 * s), drag);
                g = V3.Lerp(g, p.C + new V3(0.02, -0.30, 0.16 * s), ball);
                p.bpw[i] = g;
            }
            if (ball > 0.001)
            {
                p.B = V3.Lerp(p.B, p.C + new V3(0.06, -0.04, 0), ball); p.BR = V3.Lerp(p.BR, p.C + new V3(-0.14, -0.04, 0), ball); p.H = V3.Lerp(p.H, p.C + new V3(0.15, 0.10, 0), ball);
                for (int i = 0; i < 2; i++) { double s = i == 0 ? 1 : -1; p.sh[i] = p.B + new V3(0.08, -0.06, 0.14 * s); p.hip[i] = p.BR + new V3(0, -0.06, 0.15 * s); }
            }

            p.carrotW = Cl((eat - 0.30) * 1.7, 0, 1) * 1.3;
            p.carrot = p.B + V3.Lerp(new V3(0.50, -0.06, 0), new V3(0.55, 0.055, 0), dip);
            p.chew = Math.Max(Math.Max(jump, run * move), Math.Max(tapR * 0.8, gnaw * (0.5 + 0.5 * chewing)));
            p.pulse = 0.5 + 0.5 * Math.Sin(nose) * Cl(Math.Sin(nose * 0.11) * 3, 0, 1);      // the nose twitches in little bursts
            double shut = blink > 0 ? Math.Sin(blink * Math.PI) : 0;
            p.open = Cl(1 - shut - sleep * 1.2 - scratch - flop * 1.1 - jump * 1.2 - peek - ball - drag * 0.2 - gnaw * 1.1, 0, 1);
            p.happy = sleep > 0.4 ? 0 : 1; p.alpha = alpha;

            p.anchor = cam * (reach + new V3(0.13, -0.02, 0) - p.C);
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
