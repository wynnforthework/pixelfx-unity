using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/_lib.js. All emission and landing callbacks share the particle RNG.
    internal abstract partial class WaterEffect
    {
        // The JS reference uses fdlibm for Math.pow. A one-bit difference in the mist's
        // falloff can cross two successive integer blend boundaries. This reduced form
        // handles the normal, positive unit interval and the water mist exponents 1.4 through 3.
        //
        // Derived from fdlibm e_pow.c. Rounding follows Node.js 22.22.0, V8 base/ieee754.cc.
        // Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
        // Developed at SunSoft, a Sun Microsystems, Inc. business.
        // Permission to use, copy, modify, and distribute this software is freely
        // granted, provided that this notice is preserved.
        // The original source code covered by the above license has been modified
        // significantly by Google Inc. Copyright 2016 the V8 project authors. All rights reserved.
        protected static double MistPower(double x, double y)
        {
            if (x <= 1e-12 || x >= 1) return Pow(x, y);
            long bits = System.BitConverter.DoubleToInt64Bits(x);
            int high = (int)(bits >> 32), n = (high >> 20) - 1023, mantissa = high & 0xfffff;
            int k = 0;
            high = mantissa | 0x3ff00000;
            if (mantissa >= 0xbb67a)
            {
                n++;
                high -= 0x100000;
            }
            else if (mantissa > 0x3988e) k = 1;

            // Reduce log2(x) around 1 or 1.5 and keep its high and low pieces separate.
            double a = System.BitConverter.Int64BitsToDouble(((long)high << 32) | (bits & 0xffffffffL));
            double b = k == 1 ? 1.5 : 1, dh = k * 0.584962487220764160156, dl = k * 1.35003920212974897128e-8;
            double u = a - b, v = 1 / (a + b), s = u * v, sh = HighPart(s);
            double th = System.BitConverter.Int64BitsToDouble((long)(((high >> 1) | 0x20000000) + 0x80000 + (k << 18)) << 32);
            double tl = a - (th - b), sl = v * ((u - sh * th) - sh * tl);
            double ss = s * s;
            double r = ss * ss * (0.599999999999994648725 + ss * (0.428571428578550184252 +
                ss * (0.333333329818377432918 + ss * (0.272728123808534006489 +
                ss * (0.230660745775561754067 + ss * 0.206975017800338417784)))));
            r += sl * (sh + s);
            ss = sh * sh;
            th = HighPart(3 + ss + r);
            tl = r - ((th - 3) - ss);
            u = sh * th;
            v = sl * th + tl * s;
            double ph = HighPart(u + v), pl = v - (ph - u);
            double zh = 0.961796700954437255859 * ph;
            double zl = -7.02846165095275826516e-9 * ph + pl * 0.961796693925975554329 + dl;
            double t1 = HighPart(((zh + zl) + dh) + n), t2 = zl - (((t1 - n) - dh) - zh);
            double y1 = HighPart(y);
            pl = (y - y1) * t1 + y * t2;
            ph = y1 * t1;

            // Exponentiate the reduced fraction, then restore the integral power of two.
            double z = pl + ph;
            n = (System.BitConverter.DoubleToInt64Bits(Abs(z)) >> 32) > 0x3fe00000 ? -(int)Floor(-z + 0.5) : 0;
            ph -= n;
            double t = HighPart(pl + ph);
            u = t * 0.693147182464599609375;
            v = (pl - (t - ph)) * 0.693147180559945286227 - t * 1.90465429995776804525e-9;
            z = u + v;
            double w = v - (z - u);
            t = z * z;
            t1 = z - t * (0.166666666666666019037 + t * (-0.00277777777770155933842 +
                t * (6.61375632143793436117e-5 + t * (-1.65339022054652515390e-6 + t * 4.13813679705723846039e-8))));
            r = z * t1 / ((t1 - 2) - (w + z * w));
            return (1 - (r - z)) * System.BitConverter.Int64BitsToDouble((long)(1023 + n) << 52);
        }

        private static double HighPart(double value) =>
            System.BitConverter.Int64BitsToDouble(System.BitConverter.DoubleToInt64Bits(value) & ~0xffffffffL);

        protected abstract class WaterSimulation : ExplosionParticles
        {
            protected const double Sy = 0.22, G = 820;
            protected readonly TransitionLights lights = new TransitionLights();
            protected readonly uint[] c;
            private readonly WaterEffect effect;
            private readonly List<Drop> drops = new List<Drop>(192);
            private readonly List<Ripple> ripples = new List<Ripple>(256);
            private readonly List<Vapor> vapors = new List<Vapor>(64);
            private int sequence;

            protected struct Drop
            {
                internal double X, Z, H, Vx, Vz, Vh, Delay, Life;
                internal int Size;
            }

            private struct Ripple
            {
                internal double X, Z, Start, End, Life, Age, Strength, Gap, Hot, Glint;
                internal int Count, Pattern;
            }

            private struct Vapor
            {
                internal double X, Y, Vx, Vy, Start, End, Life, Duration, Opacity, Delay;
                internal uint Color;
            }

            protected WaterSimulation(WaterEffect effect) : base(effect.seed, default, 0, default, false)
            {
                this.effect = effect;
                c = effect.colors;
            }

            internal double Time => time;
            protected double Range(double a, double b) => random.Range(a, b);
            protected bool Rate(double rate) => Chance(Min(1, rate * Step));

            protected override void ResetEmission()
            {
                drops.Clear();
                ripples.Clear();
                vapors.Clear();
                lights.Reset();
                sequence = 0;
            }

            protected void AddDrop(double x, double z, double h, double vx, double vz, double vh,
                int size = 1, double delay = 0, double life = 4) =>
                drops.Add(new Drop { X = x, Z = z, H = h, Vx = vx, Vz = vz, Vh = vh, Size = size,
                    Delay = delay, Life = life });

            protected void AddRipple(double x, double z, double start, double end, double life,
                int count = 2, double gap = 3, double strength = 1, double hot = 0.1, double glint = 0, double delay = 0) =>
                ripples.Add(new Ripple { X = x, Z = z, Start = start, End = end, Life = life, Age = -delay,
                    Count = count, Gap = gap, Strength = strength, Hot = hot, Glint = glint, Pattern = ++sequence });

            protected void AddMist(double x, double y, double vx, double vy, double start, double end,
                double life, uint color, double alpha, double delay = 0) =>
                vapors.Add(new Vapor { X = x, Y = y, Vx = vx, Vy = vy, Start = start, End = end,
                    Life = life, Duration = life, Color = color, Opacity = alpha, Delay = delay });

            protected abstract void OnLand(Drop drop);

            protected void UpdateWater()
            {
                // Reverse traversal leaves newly created secondary drops at their initial positions for this tick.
                const double drag = 0.35 * Step;
                for (int i = drops.Count - 1; i >= 0; i--)
                {
                    var d = drops[i];
                    if (d.Delay > 0) d.Delay -= Step;
                    else if ((d.Life -= Step) <= 0)
                    {
                        drops.RemoveAt(i);
                        continue;
                    }
                    else
                    {
                        d.Vh -= G * Step;
                        d.Vx -= d.Vx * drag;
                        d.Vz -= d.Vz * drag;
                        d.Vh -= d.Vh * drag * 0.5;
                        d.X += d.Vx * Step;
                        d.Z += d.Vz * Step;
                        d.H += d.Vh * Step;
                        if (d.H <= 0 && d.Vh < 0)
                        {
                            drops.RemoveAt(i);
                            d.H = 0;
                            OnLand(d);
                            continue;
                        }
                    }
                    drops[i] = d;
                }
                for (int i = ripples.Count - 1; i >= 0; i--)
                {
                    var q = ripples[i];
                    if ((q.Age += Step) >= q.Life) ripples.RemoveAt(i);
                    else ripples[i] = q;
                }
                for (int i = vapors.Count - 1; i >= 0; i--)
                {
                    var m = vapors[i];
                    if (m.Delay > 0) m.Delay -= Step;
                    else if ((m.Life -= Step) <= 0)
                    {
                        vapors.RemoveAt(i);
                        continue;
                    }
                    else
                    {
                        m.Vx -= m.Vx * 2.4 * Step;
                        m.Vy -= m.Vy * 2.4 * Step + 7 * Step;
                        m.X += m.Vx * Step;
                        m.Y += m.Vy * Step;
                    }
                    vapors[i] = m;
                }
                lights.Update(Step);
            }

            internal void DrawDrops(bool back)
            {
                foreach (var d in drops)
                {
                    if (d.Delay > 0 || (d.Z < 0) != back) continue;
                    double y = d.Z * Sy - d.H;
                    effect.Bead(d.X, y, d.Vx, d.Vz * Sy - d.Vh, d.Size, Min(1, d.Life / 0.2));
                    effect.painter.Glow(d.X, y, 2.5 + d.Size, c[5], 0.1 + 0.05 * d.Size);
                }
            }

            internal void DrawRipples(int half)
            {
                foreach (var q in ripples)
                {
                    if (q.Age < 0) continue;
                    double u = q.Age / q.Life, radius = q.Start + (q.End - q.Start) * (1 - Pow(1 - u, 2.6));
                    double k = q.Strength * Pow(1 - u, 1.7);
                    effect.Ring(q.X, q.Z * Sy, radius, Sy, k, q.Count, q.Gap * (0.55 + 0.6 * u),
                        half, q.Age < q.Hot, q.Glint * k, q.Pattern);
                }
            }

            internal void DrawSpray(bool mistFirst = false)
            {
                var p = effect.painter;
                if (!mistFirst) DrawParticles(p);
                foreach (var m in vapors)
                {
                    if (m.Delay > 0) continue;
                    double age = 1 - m.Life / m.Duration;
                    double r = m.Start + (m.End - m.Start) * (1 - MistPower(1 - age, 2.2));
                    double a = m.Opacity * Min(1, age / 0.12) * MistPower(1 - age, 1.4);
                    if (a < 0.01) continue;
                    FogDisc(p, m.X, m.Y, r, m.Color, a, false);
                    FogDisc(p, m.X - r * 0.2, m.Y - r * 0.32, r * 0.55, White, a * 0.25, true);
                    p.Glow(m.X, m.Y, r * 1.5, c[5], 0.16 * a / m.Opacity * Min(1, m.Opacity * 3));
                }
                if (mistFirst) DrawParticles(p);
                lights.Draw(p);
            }

            private static void FogDisc(PixelPainter p, double x, double y, double r, uint ink, double a, bool cap)
            {
                int top = (int)Floor(y - r), left = (int)Floor(x - r);
                for (int row = top; row < y + r; row++)
                for (int col = left; col < x + r; col++)
                {
                    double dx = col + 0.5 - x, dy = row + 0.5 - y, d2 = dx * dx + dy * dy;
                    if (d2 > r * r) continue;
                    double d = Sqrt(d2) / r;
                    p.BlendPixel(col, row, ink, cap ? a * (1 - d) * (1 - d) : a * (1 - d * d) * (1 - d * 0.5));
                }
            }
        }
    }
}
