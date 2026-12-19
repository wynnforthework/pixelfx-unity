using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/splash.js. See NOTICE.txt.
    internal sealed partial class SplashEffect
    {
        private sealed class Spray : WaterSimulation
        {
            private static readonly double[] AirTimes = { 0.95, 1.2, 1.5 };
            private readonly SplashEffect owner;
            private readonly List<(double X, double Y, int Size, double Age)> hits =
                new List<(double, double, int, double)>(96);
            private readonly (double X, double Z, double Start, double R, bool Popped)[] bubbles =
                new (double, double, double, double, bool)[3];
            private int phase, air;

            internal Spray(SplashEffect effect) : base(effect)
            {
                owner = effect;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                base.ResetEmission();
                hits.Clear();
                phase = air = 0;
                owner.angle = Range(0, Tau);
                for (int i = 0; i < owner.tips.Length; i++)
                    owner.tips[i] = ((i * Tau / owner.tips.Length + owner.angle) % Tau, Range(0.2, 0.36));
            }

            protected override void OnLand(Drop d)
            {
                AddRipple(d.X, d.Z, 0.6, 2 + d.Size * 1.8, 0.34 + d.Size * 0.1, 1, strength: 0.95, hot: 0.06);
                hits.Add((d.X, d.Z * Sy, d.Size, 0));
                if (d.Size <= 1) return;
                for (int i = 0; i < d.Size; i++)
                {
                    double a = Range(0, Tau), v = Range(10, 34);
                    AddDrop(d.X, d.Z, 0.5, Cos(a) * v, Sin(a) * v, Range(55, 110), life: 1);
                }
            }

            protected override void Emit()
            {
                double u = time - Hit;
                if (phase == 0 && time >= Hit)
                {
                    phase++;
                    lights.Add(0, -6, 52, c[5], 0.6, 0.45);
                    lights.Add(0, -4, 16, White, 0.5, 0.08);
                    AddRipple(0, 0, 8, 56, 2, 2, 3.4, 1.35, 0.16, 1);
                    AddRipple(0, 0, 5, 38, 1.7, 1, strength: 0.9, delay: 0.14);
                    if (owner.full) InitialSpray();
                }
                if (phase == 1 && time >= Hit + 0.04)
                {
                    phase++;
                    if (owner.full) Flakes();
                }
                if (phase == 2 && time >= Hit + Tear)
                {
                    phase++;
                    if (owner.full)
                    {
                        double h = CrownHeight(Tear), r = Lip(Tear);
                        foreach (var tip in owner.tips)
                        {
                            double a = tip.Angle + Range(-0.08, 0.08), v = Range(32, 88), length = h * tip.Length;
                            AddDrop(Cos(tip.Angle) * (r + length * 0.45), Sin(tip.Angle) * r, h + length + 1,
                                Cos(a) * v, Sin(a) * v, Range(90, 190), Chance(0.3) ? 3 : 2);
                        }
                    }
                }
                if (owner.full && u > 0.13 && u < 0.3 && Chance(0.3))
                {
                    double a = Range(0, Tau), r = Lip(u), v = Range(15, 45);
                    AddDrop(Cos(a) * r, Sin(a) * r, owner.Scallop(a, CrownHeight(u)) * Range(0.6, 1),
                        Cos(a) * v, Sin(a) * v, Range(-10, 45), Chance(0.3) ? 2 : 1);
                }
                if (phase == 3 && time >= Hit + 0.3)
                {
                    phase++;
                    if (owner.full)
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            double a = Range(0, Tau), r = Lip(0.3), v = Range(15, 40);
                            AddDrop(Cos(a) * r, Sin(a) * r, Range(3, 7), Cos(a) * v, Sin(a) * v,
                                Range(30, 80), Chance(0.4) ? 2 : 1);
                        }
                    }
                }
                if (phase == 4 && time >= Hit + JetStart + 0.12)
                {
                    phase++;
                    if (owner.full)
                    {
                        AddDrop(0, 0.2, JetHeight(0.12) + 1, Range(-6, 6), 0, 55, 3);
                        for (int i = 0; i < 3; i++)
                            AddMist(Range(-3, 3), -JetHeight(0.12) + Range(2, 8), Range(-14, 14), -Range(4, 12),
                                2, Range(4, 6), Range(0.6, 1), c[6], 0.3);
                    }
                }
                if (phase == 5 && time >= Hit + JetStart + 0.38)
                {
                    phase++;
                    AddRipple(0, 0, 3, 30, 1.5, 2, 2.6, 0.9);
                    if (owner.full)
                    {
                        for (int i = 0; i < 4; i++)
                            AddMist(Range(-6, 6), -Range(1, 4), Range(-30, 30), -Range(3, 10),
                                2.5, Range(6, 9), Range(0.8, 1.2), c[5], 0.28);
                    }
                }
                if (owner.full) Air();
                UpdateWater();
            }

            private void InitialSpray()
            {
                for (int i = 0; i < 20; i++)
                {
                    double a = Range(0, Tau), v = Range(50, 125);
                    AddDrop(Cos(a) * 3, Sin(a) * 3, Range(1, 6), Cos(a) * v, Sin(a) * v, Range(160, 270),
                        Chance(0.25) ? 2 : 1, Range(0, 0.04));
                }
                for (int i = 0; i < 9; i++)
                {
                    int s = i % 2 == 1 ? 1 : -1;
                    AddMist(s * Range(4, 12), -Range(1, 7), s * Range(25, 70), -Range(4, 16),
                        Range(2.5, 4), Range(7, 11), Range(0.9, 1.5), Chance(0.5) ? c[6] : c[5],
                        Range(0.3, 0.42), Range(0, 0.1));
                }
            }

            private void Flakes()
            {
                for (int i = 0; i < 20; i++)
                {
                    double a = Range(0, Tau);
                    Spawn(Kind.Flake, Cos(a) * 9, Sin(a) * 9 * Sy - Range(6, 15), Cos(a) * Range(25, 90),
                        -Range(30, 100), Range(0.7, 1.3), Chance(0.5) ? White : c[6], Range(0.6, 1.5));
                }
                for (int i = 0; i < 5; i++)
                    Spawn(Kind.Star, Range(-13, 13), -Range(6, 20), 0, -4, Range(0.25, 0.55), c[6],
                        Range(1, 2.4), Range(0, 0.15));
            }

            private void Air()
            {
                if (air < AirTimes.Length && time >= Hit + AirTimes[air])
                    bubbles[air++] = (Range(-5, 5), Range(-6, 6), time, Range(1.3, 2.3), false);
                for (int i = 0; i < air; i++)
                {
                    ref var b = ref bubbles[i];
                    if (b.Popped || time - b.Start <= 0.2) continue;
                    b.Popped = true;
                    AddRipple(b.X, b.Z, 1, 7, 0.6, 1, strength: 0.9);
                    hits.Add((b.X, b.Z * Sy, 1, 0));
                    for (int j = 0; j < 2; j++)
                        AddDrop(b.X, b.Z, 1, Range(-20, 20), Range(-10, 10), Range(50, 90), life: 1);
                }
                for (int i = hits.Count - 1; i >= 0; i--)
                {
                    var q = hits[i];
                    if ((q.Age += Step) > 0.14) hits.RemoveAt(i);
                    else hits[i] = q;
                }
            }

            internal void Contacts()
            {
                var p = owner.painter;
                for (int i = 0; i < air; i++)
                {
                    var b = bubbles[i];
                    double g = (time - b.Start) / 0.2;
                    if (g > 1) continue;
                    double r = b.R * (g <= 0 ? 0 : 1 + 2.70158 * Pow(g - 1, 3) + 1.70158 * Pow(g - 1, 2));
                    double y = b.Z * Sy;
                    for (double a = PI; a <= Tau + 0.01; a += 0.5 / Max(1, r))
                        p.Dot(b.X + Cos(a) * r, y + Sin(a) * r, c[6]);
                    p.Dot(b.X - r * 0.4, y - r * 0.6, White);
                    p.Glow(b.X, y - 1, 4, c[5], 0.25);
                }
                foreach (var q in hits)
                {
                    double k = q.Age / 0.14;
                    if (k < 0.5) p.Dot(q.X, q.Y, White);
                    if (q.Size > 1) p.Line(q.X, q.Y - 1, q.X, q.Y - 1 - 3 * (1 - k), k < 0.4 ? White : c[6]);
                    p.Glow(q.X, q.Y, 4, c[5], 0.3 * (1 - k));
                }
            }
        }
    }
}
