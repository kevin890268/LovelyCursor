// The bear walks on two legs and runs after the pointer. Input handling is shared with the rabbit.
using System;

namespace BunnyCursor
{
    /// The child in the puppy suit walks like the bear, but eats a biscuit with both hands and hides under the hood.
    public class Kid : Bear { public Kid() { kid = true; } }

    public class Bear : Rabbit
    {
        protected bool kid;
        double pulse, wave, earA, earV;
        public Bear() { Chase = true; }
        /// For the loading picture: pulls the honey pot up to the chest, takes a scoop, lets it sink again.
        
        /// Starts where the loading picture stopped: sitting with the pot, then jumping up.
        public override void Greet() { theta = Math.PI - 1.08; sit = 1; w[2] = 1; Start(Act.Binky); }

        protected override Pose Build(double dt, Input n)
        {
            double rub = w[1], honey = w[2], lookout = w[3], sleep = w[4], jumpW = w[5], flop = w[6];
            double jt = Cl(actT / 0.66, 0, 1), jump = jumpW * Math.Sin(Math.PI * jt);
            double run = Cl((speed - 5) / 7, 0, 1), peek = type;
            double sitting = Cl(Math.Max(Math.Max(honey, sleep), Math.Max(rub, Math.Max(flop, sit * Cl((idle - 2.2) * 1.5, 0, 1) * (1 - lookout)))), 0, 1) * (1 - move) * (1 - drag);
            double tau = 2 * Math.PI, step = Math.Sin(tau * phase), lift = Math.Cos(tau * phase);
            double bob = Math.Abs(step) * hopAmp * Mix(0.05, 0.13, run);
            double breathe = Math.Sin(time * Mix(3.0, 1.6, sleep));
            pulse = Ease(pulse, act == Act.Binky ? 1 : 0, 9, dt);
            wave = Ease(wave, tapR > 0.12 || lookout > 0.5 ? 1 : 0, 10, dt);

            // ears hang on a springy joint and wobble after every start, stop and landing
            earV += (-earA * 190 - earV * 9 + lagX * 260 * -face + lagVY * 6) * dt; earA = Cl(earA + earV * dt, -0.9, 0.9);

            Pose p = new Pose(); p.kind = kid ? 3 : 1;
            p.C = new V3(0, 0.90, 0);
            M3 cam = M3.X(0.22) * M3.Y(-theta);
            double sway = step * hopAmp * Mix(0.10, 0.06, run);
            double lean = -(run * 0.20 + 0.05) * move + drag * 0.30 - tap * 0.10 + tilt * 0.55;
            p.M = cam * M3.X(sway + jump * 0.10) * M3.Z(lean - spin);

            V3 lag = cam.TMul(new V3(lagX, lagY, 0)); lag.y = lagY;
            double air = bob + jump * 0.62;
            V3 off = new V3(lag.x * 0.5, air + lag.y * 0.4, lag.z * 0.5);
            double squash = tap * 0.05 + (jumpW > 0.05 && jt >= 1 ? 0.04 : 0);

            p.B = new V3(0, 0.60 - sitting * 0.150 - squash * 0.5 + breathe * 0.004, 0) + off;
            p.bp = sitting * 0.10 - peek * 0.06 - honey * 0.08;
            p.H = new V3(0.03 + peek * 0.03 + honey * 0.02 + sleep * 0.05, 1.485 - sitting * 0.150 - squash - peek * 0.03 - sleep * 0.05 + breathe * 0.007, 0) + off + new V3(-lag.x * 0.18, -Math.Abs(lagY) * 0.1, -lag.z * 0.18);

            double munch = 0.5 + 0.5 * Math.Sin(time * 11), dip = 0.5 - 0.5 * Math.Cos(actT * 2.9), lick = honey * dip;
            double nod = -0.03 - tap * 0.12 - drag * 0.14 + run * move * 0.12 - sleep * 0.30 - peek * 0.10 - honey * 0.10 - rub * 0.08 + jump * 0.14 - lean * 0.5;
            double look = lookout * Math.Sin(actT * 2.3) * 0.55 + sitting * (1 - honey) * (1 - sleep) * 0.20 * Math.Sin(time * 0.8);
            double tiltHead = tapR * 0.22 * twitchSide + wave * 0.10 + link * 0.12 + sleep * 0.16 + flop * 0.16 * Math.Sin(time * 5) + rub * 0.10 * Math.Sin(time * 4) - sway * 0.6 + Math.Sin(time * 1.1) * 0.03;
            p.HM = M3.Y(look) * M3.Z(nod) * M3.X(tiltHead);
            p.foldA = (twitchSide > 0 ? earTw * Math.Sin(earTw * 14) : 0) - ears * 0.4 + earA + link * 0.4 + step * hopAmp * 0.25;
            p.foldB = (twitchSide < 0 ? earTw * Math.Sin(earTw * 14) : 0) - ears * 0.4 + earA + link * 0.4 - step * hopAmp * 0.25;

            double lt = actT % Loop, up = Loading ? Cl(lt / 0.35, 0, 1) * Cl((Loop - lt) / 0.35, 0, 1) : 0; up = up * up * (3 - 2 * up);

            // "k" chooses the hand that is nearer to the pointer for the way the bear is facing.
            double k = Cl(0.5 + Math.Cos(theta) * 1.4, 0, 1); k = k * k * (3 - 2 * k);
            V3 reach = V3.Lerp(new V3(0.66, 0.36, 0.17), new V3(0.66, 0.36, -0.17), k);
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1, lead = i == 0 ? 1 - k : k, sg = s * step * hopAmp;
                p.sh[i] = p.B + new V3(0.0, 0.385, 0.205 * s).RotZ(p.bp);
                p.hip[i] = p.B + new V3(0.03, -0.27, 0.200 * s);

                // arms
                V3 h = p.B + new V3(0.11 + 0.03 * Math.Sin(time * 1.6 + i), 0.050, 0.475 * s);
                h = h + new V3(-sg * Mix(0.24, 0.34, run), Math.Abs(sg) * Mix(0.05, 0.20, run), -0.02 * s * run);
                h = V3.Lerp(h, reach, Math.Max(tap * lead, drag));
                h = V3.Lerp(h, p.H + new V3(0.08, 0.10 + 0.05 * Math.Sin(time * 14), 0.64 * s), wave * (1 - lead) * (1 - drag) * (1 - honey) * (1 - sleep));
                h = V3.Lerp(h, p.H + new V3(0.06, 0.20, 0.62 * s), jump);
                h = V3.Lerp(h, p.H + new V3(0.460, 0.065, 0.175 * s), peek);                    // no peeking while you type
                h = V3.Lerp(h, p.H + new V3(0.455, 0.050 + 0.04 * Math.Sin(time * 9 + i), (0.195 + 0.02 * Math.Sin(time * 9)) * s), rub);
                V3 hug = p.B + new V3(0.56, -0.02 + up * 0.27, 0.235 * s), jar = p.B + new V3(0.60, 0.15 + up * 0.27, 0.05 * s), mouth = p.H + new V3(0.590, -0.290, 0.05 * s);
                h = V3.Lerp(h, lead > 0.5 ? V3.Lerp(jar, mouth, dip) : hug, honey);
                if (kid)
                {
                    h = V3.Lerp(h, p.H + new V3(0.30, 0.12, 0.40 * s), peek);                                   // pulls the hood over the eyes
                    h = V3.Lerp(h, p.B + V3.Lerp(new V3(0.50, 0.08, 0), new V3(0.54, 0.46, 0), dip) + new V3(-0.03, -0.03, 0.15 * s), honey);
                }
                h = V3.Lerp(h, hug + new V3(0.02, 0.05, 0), sleep);
                h = V3.Lerp(h, p.B + new V3(0.02 + 0.03 * Math.Sin(time * 6), 0.06, 0.52 * s), flop);
                h = V3.Lerp(h, p.C + new V3(0.36, -0.22, 0.22 * s), ball);
                p.fp[i] = h;

                // feet
                double fl = Math.Max(0, i == 0 ? lift : -lift) * hopAmp;
                V3 f = new V3(0.02 + sg * Mix(0.17, 0.32, run), 0.112 + fl * Mix(0.08, 0.17, run) + jump * 0.60, 0.185 * s) + new V3(off.x, 0, off.z);
                f = V3.Lerp(f, new V3(0.50, 0.125, 0.285 * s) + new V3(off.x, 0, off.z), sitting);
                f = V3.Lerp(f, new V3(0.30 - 0.05 * Math.Sin(time * 18 + i * 3), 0.112, 0.20 * s), drag);
                f = V3.Lerp(f, p.C + new V3(0.22, -0.52, 0.20 * s), ball);
                p.bpw[i] = f;
            }
            if (ball > 0.001) { p.B = V3.Lerp(p.B, p.C + new V3(-0.06, -0.16, 0), ball); p.H = V3.Lerp(p.H, p.C + new V3(0.14, 0.24, 0), ball); for (int i = 0; i < 2; i++) { p.sh[i] = p.B + new V3(0.02, 0.385, i == 0 ? 0.205 : -0.205); p.hip[i] = p.B + new V3(0.02, -0.27, i == 0 ? 0.200 : -0.200); } }

            double pot = Math.Max(honey, sleep);
            p.carrotW = Cl((pot - 0.30) * 1.7, 0, 1);
            p.carrot = p.B + new V3(0.62 - up * 0.02, Mix(-0.13, -0.06, sleep) + up * 0.27, 0);
            if (kid)
            {
                p.carrot = p.B + V3.Lerp(V3.Lerp(new V3(0.52, 0.11, 0), new V3(0.57, 0.50, 0), dip), new V3(0.58, 0.02, 0), sleep);
                p.BR = new V3(Cl(peek, 0, 1), 0, 0); p.splayA = Math.Sin(time * Mix(6, 15, Math.Max(jump, tap))) * (1 - sleep);
                p.foldA = Cl(p.foldA + ears * 0.8 + jump * 0.8, -0.2, 1.5); p.foldB = Cl(p.foldB + ears * 0.8 + jump * 0.8, -0.2, 1.5);
            }
            p.chew = Math.Max(honey * (0.35 + 0.65 * (dip > 0.6 ? munch : 0.2)), jump);
            p.pulse = pulse * (0.5 + 0.5 * Math.Sin(time * 16)) + tap * 0.3;

            double shut = blink > 0 ? Math.Sin(blink * Math.PI) : 0;
            p.open = Cl(1 - shut - sleep * 1.2 - rub - flop * 1.1 - jump * 1.2 - peek - ball - drag * 0.25 - (dip > 0.72 ? honey : 0), 0, 1);
            p.happy = sleep > 0.4 ? 0 : 1;
            p.alpha = alpha;

            p.anchor = cam * (reach + new V3(0.10, -0.03, 0) - p.C);
            p.pawFree = 0;                                       // the dot is the real pointer, nothing to mark
            p.shadow = cam * (new V3(p.B.x + 0.06 * sitting, 0.0, off.z * 0.5) - p.C); p.shadow.x += 0.10;
            p.shadowW = (0.66 + sitting * 0.12) * (1 - Cl(air, 0, 1) * 0.35); p.shadowA = 0.23 * (1 - Cl(air, 0, 1) * 0.5);

            V3 head = p.M * (p.H - p.C) - p.anchor;
            if (act == Act.Sleep && w[4] > 0.7) { zT -= dt; if (zT < 0) { zT = 1.5; Emit('z', head.x + 0.45, head.y + 0.45, 0.16, 0.34, 2.4, 0.25); } }
            if (act == Act.Flop && actT < 2.2) { starT -= dt; if (starT < 0) { starT = 0.2; double a = time * 5; Emit('s', head.x + Math.Cos(a) * 0.55, head.y + 0.62 + Math.Sin(a) * 0.12, 0, 0.10, 0.7, 0.13); } }
            if (act == Act.Binky && actT < dt * 1.5) for (int i = 0; i < 4; i++) Emit('h', head.x + (i - 1.5) * 0.52, head.y + 0.82 + (i % 2) * 0.15, (i - 1.5) * 0.35, 0.5, 1.1, 0.15);
            return p;
        }
    }
}
