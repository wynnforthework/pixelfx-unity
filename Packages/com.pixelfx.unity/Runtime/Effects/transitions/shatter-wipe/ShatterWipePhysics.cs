using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/shatter-wipe.js and core/sim.js Bits.
    internal sealed partial class ShatterWipeEffect
    {
        private struct Fragment
        {
            internal double X, Y, Vx, Vy, Spin, AngularSpeed, Tilt, TiltSpeed, Axis, Depth, Vz, Weight;
            internal bool Released, EdgeOn, Gone;
        }

        private sealed class Glass : ExplosionParticles
        {
            private struct Chip
            {
                internal double X, Y, Vx, Vy, Angle, Spin, Size, Life;
                internal uint Color;
            }

            private readonly Pattern pattern;
            private readonly uint[] c;
            private readonly bool full;
            private readonly TransitionLights lights = new TransitionLights();
            private readonly List<Chip> chips = new List<Chip>(384);
            internal readonly Fragment[] Fragments;
            internal double Time => time;
            private int bounce;
            private bool struck, burst;

            internal Glass(int seed, Pattern pattern, uint[] colors, bool full)
                : base(seed, default, 0, (colors[7], colors[6], colors[5], colors[4]), false)
            {
                this.pattern = pattern;
                this.full = full;
                c = colors;
                Fragments = new Fragment[pattern.Cells.Count];
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                random = pattern.RandomAfterPattern;
                bounce = 0;
                struck = burst = false;
                lights.Reset();
                chips.Clear();
                System.Array.Clear(Fragments, 0, Fragments.Length);
            }

            private double R(double a, double b) => random.Range(a, b);

            private void Splinters(double x, double y, int count, double vx, double vy, double spread, double low, double high)
            {
                for (int i = 0; i < count; i++)
                {
                    double a = Atan2(vy, vx) + R(-spread, spread), speed = R(low, high);
                    double life = Min(R(0.6, 1.2), Period - 0.05 - time);
                    if (life <= 0.2) continue;
                    double angle = R(0, Tau), spin = R(-20, 20), size = R(1.5, 3.5);
                    uint color = c[7 - (int)R(0, 3)];
                    if (full) chips.Add(new Chip { X = x, Y = y, Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                        Life = life, Angle = angle, Spin = spin, Size = size, Color = color });
                }
            }

            // Consume the same emission samples in both modes so the main pieces tumble identically.
            private void Twinkle(double x, double y, double size)
            {
                double vx = R(-8, 8), vy = R(-10, 4), life = Min(R(0.3, 0.6), Period - 0.05 - time);
                uint color = Chance(0.5) ? White : c[6];
                if (full) Spawn(Kind.Star, x, y, vx, vy, life, color, size);
                else random.Range(0, 1);
            }

            private void Mist(double x, double y, double vx, double vy, double life, uint color, double size)
            {
                if (full) Spawn(Kind.Vapour, x, y, vx, vy, life, color, size);
                else random.Range(0, 1);
            }

            protected override void Emit()
            {
                double x = pattern.X, y = pattern.Y;
                while (bounce < Bounces.Length && time >= Bounces[bounce].Time)
                {
                    double k = Bounces[bounce++].Speed / Bounces[0].Speed;
                    for (int i = 0; i < 5; i++) lights.Add(Width * (i + 0.5) / 5, Height - 2, 70, c[5], 0.5 * k, 0.35);
                    for (int i = 0; i < Round(26 * k); i++)
                        Splinters(R(4, Width - 4), Height - 1, 1, R(-0.4, 0.4), -1, 0.5, 120 * k, 330 * k);
                    for (int i = 0; i < Round(9 * k); i++) Twinkle(R(8, Width - 8), Height - R(2, 10), R(1, 2.4));
                }
                if (!struck && time >= Strike)
                {
                    struck = true;
                    lights.Add(x, y, 90, c[5], 0.8, 0.35);
                    lights.Add(x, y, 34, White, 0.9, 0.1);
                    Splinters(x, y, 16, 0, -1, PI, 60, 240);
                    for (int i = 0; i < 5; i++) Mist(x, y, R(-40, 40), R(-40, 30), R(0.35, 0.6), c[6], R(2, 3.5));
                }
                if (time > Strike && time < Break && Chance(0.12))
                {
                    var crack = pattern.Cracks[(int)R(0, pattern.Cracks.Count)];
                    if (crack.Start < time) Twinkle(crack.X, crack.Y, R(0.6, 1.6));
                }
                if (!burst && time >= Break)
                {
                    burst = true;
                    lights.Add(x, y, 170, c[4], 0.55, 0.5);
                    lights.Add(x, y, 60, White, 0.8, 0.14);
                    Splinters(x, y, 46, 0, -1, PI, 90, 340);
                    for (int i = 0; i < 14; i++)
                    {
                        double a = R(0, Tau), speed = R(30, 110);
                        Mist(x + Cos(a) * 4, y + Sin(a) * 4, Cos(a) * speed, Sin(a) * speed,
                            R(0.45, 0.8), Chance(0.6) ? c[6] : c[5], R(3, 6));
                    }
                }
                if (burst) for (int i = 0; i < Fragments.Length; i++) Move(pattern.Cells[i], ref Fragments[i]);
                lights.Update(Step);
            }

            private void Move(Cell cell, ref Fragment f)
            {
                if (time < cell.Release || f.Gone) return;
                if (!f.Released)
                {
                    f.Released = true;
                    f.X = cell.X;
                    f.Y = cell.Y;
                    double d = cell.Distance == 0 ? 1 : cell.Distance;
                    double speed = R(40, 130) * (1.15 - Min(1, cell.Distance / 260));
                    f.Vx = (cell.X - pattern.X) / d * speed + R(-15, 15);
                    f.Vy = (cell.Y - pattern.Y) / d * speed * 0.6 - R(20, 90);
                    f.AngularSpeed = R(-2.5, 2.5) * (1 + 20 / (cell.Radius + 10));
                    f.TiltSpeed = Side() * R(3, 9);
                    f.Axis = R(0, Tau);
                    f.Vz = R(0.25, 0.7);
                    f.Weight = R(0.85, 1.1);
                    Splinters(f.X, f.Y, cell.Radius > 24 ? 4 : 2, f.Vx, f.Vy, 1.2, 60, 220);
                    if (Chance(0.15)) Twinkle(f.X + R(-4, 4), f.Y + R(-4, 4), R(1, 2.4));
                }
                f.Vy += Gravity * f.Weight * Step;
                f.Vx -= f.Vx * 0.3 * Step;
                f.X += f.Vx * Step;
                f.Y += f.Vy * Step;
                f.Spin += f.AngularSpeed * Step;
                f.Tilt += f.TiltSpeed * Step;
                f.Depth += f.Vz * Step;
                bool edge = Abs(Cos(f.Tilt)) < 0.2;
                if (edge && !f.EdgeOn && time < Period - 0.05 - 0.3) Twinkle(f.X, f.Y, R(1.4, 2.6));
                f.EdgeOn = edge;
                f.Gone = f.Y - cell.Radius / (1 + f.Depth) > Height + 2;
            }

            protected override void AfterParticles()
            {
                for (int i = chips.Count - 1; i >= 0; i--)
                {
                    var b = chips[i];
                    if ((b.Life -= Step) <= 0)
                    {
                        chips.RemoveAt(i);
                        continue;
                    }
                    b.Vy += Gravity * 0.8 * Step;
                    b.Vx -= b.Vx * 0.6 * Step;
                    b.Vy -= b.Vy * 0.6 * Step;
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Angle += b.Spin * Step;
                    chips[i] = b;
                }
            }

            internal void Draw(PixelPainter p)
            {
                foreach (var b in chips)
                {
                    double a = Min(1, b.Life / 0.4), x = Cos(b.Angle), y = Sin(b.Angle);
                    for (double d = -b.Size / 2; d <= b.Size / 2; d += 0.5)
                        p.Dot(b.X + x * d, b.Y + y * d, d > b.Size / 2 - 0.6 ? White : b.Color, a);
                }
                DrawParticles(p, haze: c[5]);
                lights.Draw(p);
            }
        }
    }
}
