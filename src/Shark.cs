// Bobo, a round baby whale shark that swims through the air. Input handling is shared with the rabbit.
using System;

namespace BunnyCursor
{
    public class Shark : Rabbit
    {
        double pulse, wave, swim, beat = 0.3, seat; int snack; static readonly Random dice = new Random();
        public Shark() { Chase = true; }
        public override void Greet() { theta = Math.PI - 1.08; w[2] = 1; Start(Act.Binky); }

        protected override Pose Build(double dt, Input n)
        {
            double rub = w[1], eat = w[2], lookout = w[3], sleep = w[4], jumpW = w[5], flop = w[6];
            double jt = Cl(actT / 0.66, 0, 1), jump = jumpW * Math.Sin(Math.PI * jt), run = Cl((speed - 5) / 7, 0, 1), peek = type;
            pulse = Ease(pulse, act == Act.Binky ? 1 : 0, 9, dt);
            wave = Ease(wave, tapR > 0.12 || lookout > 0.5 ? 1 : 0, 10, dt);
            // resting, it sits down on its round bottom; moving, it floats up and swims
            seat = Loading ? 1 : Ease(seat, move < 0.3 && drag < 0.3 && ball < 0.3 && act != Act.Binky ? 1 : 0, 7, dt);
            if (act == Act.Eat && actT < dt * 1.5 && !Loading) snack = (snack + 1 + dice.Next(3)) % 4;   // never the same one twice in a row
            double calm = (1 - move) * (1 - drag), slow = Loading ? actT * 2.9 : time * Mix(2.0, 1.2, sleep);

            // the tail beats faster the faster it swims
            beat = Ease(beat, Cl(0.35 + move * 0.45 + run * 0.35 + drag * 0.5 + jump * 0.5 - sleep * 0.28, 0.05, 1.1), 7, dt);
            swim += dt * Mix(Mix(3.0, 1.2, sleep), 17, Cl(move * 0.6 + run * 0.4 + drag * 0.9 + jump, 0, 1));
            double tail = Math.Sin(swim) * beat, sway = Math.Sin(swim - 1.2) * beat;

            Pose p = new Pose(); p.kind = 4; p.C = new V3(0, 0.80, 0);
            M3 cam = M3.X(0.22) * M3.Y(-theta - sway * 0.10 * move);
            double lean = tilt * 0.80 - run * move * 0.06 + drag * 0.22 + Math.Cos(Math.PI * jt) * jumpW * 0.45 * (jt < 1 ? 1 : 0);
            p.M = cam * M3.X(sway * 0.10 * move + flop * 0.35 * Math.Sin(time * 5)) * M3.Z(lean - spin);
            V3 lag = cam.TMul(new V3(lagX, lagY, 0)); lag.y = lagY;
            double air = jump * 0.60;
            double height = 0.80 + Math.Sin(slow) * 0.035 * (1 - move) * (1 - seat * 0.8) - Math.Max(sleep * 0.255, seat * 0.215) + air;
            V3 at = new V3(tap * 0.13 + lag.x * 0.5, height + lag.y * 0.4, lag.z * 0.5);
            p.B = at;
            p.bp = 0.13 * calm + seat * (1 - sleep) * 0.20 + eat * 0.03 - peek * 0.05 - sleep * 0.10 - tap * 0.08 + Math.Sin(slow - 0.8) * 0.02;
            p.H = at;                                                                           // the head is the body
            double look = lookout * Math.Sin(actT * 2.3) * 0.35, roll = tapR * 0.20 * twitchSide + wave * 0.10 + link * 0.14 + sleep * 0.08 + Math.Sin(time * 1.1) * 0.02 * (Loading ? 0 : 1);
            p.HM = M3.Y(look) * M3.X(roll);
            p.splayA = tail * (1 - ball * 0.8); p.splayB = Cl(ball, 0, 1);

            double dip = 0.5 - 0.5 * Math.Cos(actT * 2.9), bite = eat * Cl(dip * 1.8 - 0.5, 0, 1), chewing = Math.Sin(time * 12);
            double k = Cl(0.5 + Math.Cos(theta) * 1.4, 0, 1); k = k * k * (3 - 2 * k);
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1, near = i == 0 ? k : 1 - k, flap = Math.Sin(swim * 0.5 + i * 0.4) * (0.05 + 0.07 * move);
                p.sh[i] = p.B + new V3(0.12, -0.17, 0.400 * s).RotZ(p.bp);
                V3 f = p.B + new V3(-0.04 - run * move * 0.16, -0.27 + flap, (0.655 - run * move * 0.04) * s);
                f = V3.Lerp(f, p.B + new V3(0.36, -0.24 + 0.012 * Math.Sin(slow), 0.530 * s), seat);              // resting on the tummy
                f = V3.Lerp(f, p.B + new V3(0.06, 0.30 + 0.09 * Math.Sin(time * 13), 0.700 * s), wave * near * (1 - eat) * (1 - sleep));
                f = V3.Lerp(f, p.B + new V3(0.10, 0.18, 0.740 * s), jump);
                f = V3.Lerp(f, p.B + new V3(0.62, -0.08 + 0.05 * Math.Sin(time * 18 + i * 3), 0.200 * s), drag);
                f = V3.Lerp(f, p.B + new V3(0.520, 0.085, 0.275 * s), peek);                      // no peeking while you type
                f = V3.Lerp(f, p.B + new V3(0.525, 0.020 + 0.05 * Math.Sin(time * 9 + i), 0.310 * s), rub);
                f = V3.Lerp(f, p.B + V3.Lerp(new V3(0.590, -0.180, 0.200 * s), new V3(0.630, 0.010, 0.200 * s), dip), eat);
                f = V3.Lerp(f, p.B + new V3(0.16, -0.40, 0.540 * s), sleep);
                f = V3.Lerp(f, p.B + new V3(0.20, -0.36, 0.40 * s), ball);
                p.fp[i] = f; p.hip[i] = p.B; p.bpw[i] = p.B;
            }
            p.carrotW = Cl((eat - 0.30) * 1.7, 0, 1) * 1.22;
            p.carrot = p.B + V3.Lerp(new V3(0.690, -0.160, 0), new V3(0.735, 0.035, 0), dip);
            p.BR = new V3(snack, eat * (0.65 + 0.35 * chewing * bite), 0);
            p.chew = Math.Max(Math.Max(jump, run * move), Math.Max(tapR * 0.9, bite * (0.5 + 0.5 * chewing)));
            p.pulse = pulse * (0.5 + 0.5 * Math.Sin(time * 16));
            double shut = blink > 0 && !Loading ? Math.Sin(blink * Math.PI) : 0;
            p.open = Cl(1 - shut - sleep * 1.2 - rub - flop * 1.1 - jump * 1.2 - peek - ball - bite * 1.1, 0, 1);
            p.happy = sleep > 0.4 ? 0 : 1; p.alpha = alpha;

            p.anchor = cam * (new V3(0.80, 0.74, 0) - p.C);                                      // nudges the pointer with its nose
            p.shadow = cam * (new V3(-0.10, 0.0, 0) - p.C); p.shadow.x += 0.06;
            double lift = Cl(height - 0.55, 0, 1); p.shadowW = 0.70 * (1 - lift * 0.35); p.shadowA = 0.22 * (1 - lift * 0.55);

            V3 head = p.M * (p.H - p.C) - p.anchor;
            if (act == Act.Sleep && w[4] > 0.7) { zT -= dt; if (zT < 0) { zT = 1.5; Emit('z', head.x + 0.40, head.y + 0.55, 0.16, 0.34, 2.4, 0.25); } }
            if (act == Act.Flop && actT < 2.2) { starT -= dt; if (starT < 0) { starT = 0.2; double q = time * 5; Emit('s', head.x + Math.Cos(q) * 0.55, head.y + 0.70 + Math.Sin(q) * 0.12, 0, 0.10, 0.7, 0.13); } }
            if (act == Act.Binky && actT < dt * 1.5) for (int i = 0; i < 4; i++) Emit('h', head.x + (i - 1.5) * 0.52, head.y + 0.85 + (i % 2) * 0.15, (i - 1.5) * 0.35, 0.5, 1.1, 0.15);
            return p;
        }
    }
}
