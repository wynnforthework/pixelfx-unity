using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/geyser.js. See NOTICE.txt.
    internal sealed partial class GeyserEffect
    {
        private sealed class Spray : WaterSimulation
        {
            private readonly GeyserEffect owner;
            private readonly List<(double X, double Y, double R, double Age)> pops =
                new List<(double, double, double, double)>(12);
            private readonly List<(double X, double Y, int Size, double Age)> hits =
                new List<(double, double, int, double)>(80);
            private int next;
            private bool erupted, collapsed;

            internal Spray(GeyserEffect owner) : base(owner) => this.owner = owner;

            protected override void ResetEmission()
            {
                base.ResetEmission();
                pops.Clear();
                hits.Clear();
                next = 0;
                erupted = collapsed = false;
            }

            protected override void OnLand(Drop d)
            {
                bool inside = Sqrt(d.X * d.X + d.Z * d.Z) < PoolRadius(time);
                AddRipple(d.X, d.Z, 0.6, (inside ? 2.5 : 1.5) + d.Size * 1.6, 0.32 + d.Size * 0.1,
                    1, strength: inside ? 0.95 : 0.7, hot: 0.05);
                hits.Add((d.X, d.Z * Sy, d.Size, 0));
                if (d.Size <= 1) return;
                for (int i = 0; i < 2; i++)
                {
                    double a = Range(0, Tau), v = Range(8, 28);
                    AddDrop(d.X, d.Z, 0.5, Cos(a) * v, Sin(a) * v, Range(45, 95), life: 1);
                }
            }

            protected override void Emit()
            {
                double h = owner.Top(time), head = Head(time), k = time / Erupt;
                if (time < Erupt && Rate(1.5 + 9 * k * k))
                {
                    double a = Range(0, Tau), r = Range(0, 7), x = Cos(a) * r, z = Sin(a) * r;
                    pops.Add((x, z * Sy - Range(1, 3), Range(1, 2), 0));
                    AddRipple(x, z, 1, Range(5, 9), 0.55, 1, strength: 0.85);
                    // The JS loop samples the upper bound again on every comparison.
                    for (int i = 0; i < (int)Range(1, 4); i++)
                        AddDrop(x, z, 2, Range(-25, 25), Range(-15, 15), Range(50, 120), life: 1);
                }
                if (time < Erupt && Rate(3 + 7 * k))
                    AddMist(Range(-8, 8), -Range(1, 5), Range(-10, 10), -Range(6, 18), 2, Range(5, 9), Range(0.9, 1.5), c[6], 0.22);
                if (next < Spurts.Length && time >= Spurts[next].Start + 0.08)
                {
                    double lift = Spurts[next++].Height;
                    for (int i = 0; i < 3 + Round(lift / 4); i++)
                    {
                        double a = Range(0, Tau), v = Range(10, 40);
                        AddDrop(0, 0, lift * 0.8, Cos(a) * v, Sin(a) * v, Range(20, 90), Chance(0.3) ? 2 : 1);
                    }
                }
                if (!erupted && time >= Erupt)
                {
                    erupted = true;
                    Burst();
                }
                if (head > 0) Sustain(h, head);
                if (!collapsed && time >= Fall + 0.12)
                {
                    collapsed = true;
                    for (int i = 0; i < 40; i++)
                    {
                        double a = Range(0, Tau), v = Range(15, 80);
                        AddDrop(Range(-6, 6), Range(-3, 3), h + Range(-8, 4), Cos(a) * v, Sin(a) * v,
                            Range(-40, 60), Chance(0.12) ? 3 : Chance(0.35) ? 2 : 1, Range(0, 0.25));
                    }
                    for (int i = 0; i < 6; i++)
                        AddMist(Range(-8, 8), -h + Range(-6, 6), Range(-34, 34), -Range(10, 26),
                            4, Range(9, 13), Range(0.8, 1.2), c[6], 0.18);
                }
                for (int i = pops.Count - 1; i >= 0; i--)
                {
                    var q = pops[i];
                    if ((q.Age += Step) > 0.12) pops.RemoveAt(i);
                    else pops[i] = q;
                }
                for (int i = hits.Count - 1; i >= 0; i--)
                {
                    var q = hits[i];
                    if ((q.Age += Step) > 0.14) hits.RemoveAt(i);
                    else hits[i] = q;
                }
                UpdateWater();
            }

            private void Burst()
            {
                lights.Add(0, -26, 64, c[5], 0.85, 0.6);
                lights.Add(0, -4, 28, White, 0.75, 0.1);
                AddRipple(0, 0, 6, 40, 1.2, strength: 1.2, hot: 0.12, glint: 1);
                for (int i = 0; i < 44; i++)
                {
                    double a = Range(0, Tau), v = Range(30, 120);
                    AddDrop(Cos(a) * 3, Sin(a) * 3, Range(2, 10), Cos(a) * v, Sin(a) * v, Range(180, 400),
                        Chance(0.15) ? 3 : Chance(0.35) ? 2 : 1, Range(0, 0.12));
                }
                for (int i = 0; i < 12; i++)
                {
                    int s = i % 2 == 1 ? 1 : -1;
                    AddMist(s * Range(3, 9), -Range(1, 6), s * Range(30, 80), -Range(4, 18), 3,
                        Range(9, 14), Range(1.2, 1.9), Chance(0.5) ? c[6] : White, 0.3, Range(0, 0.15));
                }
                for (int i = 0; i < 14; i++)
                    Spawn(Kind.Star, Range(-16, 16), -Range(8, 80), Range(-10, 10), -6, Range(0.3, 0.7),
                        Chance(0.5) ? White : c[6], Range(1, 2.6), Range(0.05, 0.5));
            }

            private void Sustain(double h, double k)
            {
                if (Rate(60 * k))
                {
                    double a = Range(0, Tau), v = Range(10, 60);
                    AddDrop(Range(-9, 9), Range(-4, 4), h + Range(-8, 3), Cos(a) * v, Sin(a) * v,
                        Range(-40, 60), Chance(0.08) ? 3 : Chance(0.3) ? 2 : 1);
                }
                if (Rate(9 * k))
                    AddMist(Range(-8, 8), -h + Range(-6, 2), Range(-34, 34), -Range(14, 34), 3,
                        Range(8, 13), Range(0.9, 1.4), Chance(0.6) ? c[6] : White, 0.2);
                if (Rate(5 * k))
                    AddMist(Side() * Range(3, 9), -Range(1, 6), Side() * Range(20, 50), -Range(2, 10), 3,
                        Range(8, 12), Range(1, 1.6), c[6], 0.22);
                if (Rate(40 * k))
                {
                    int side = Side();
                    double y = Range(8, h * 0.95);
                    Spawn(Kind.Flake, side * (3 + 6 * Pow(y / h, 1.8)), -y, side * Range(10, 45),
                        Range(-20, 10), Range(0.6, 1.2), Chance(0.5) ? White : c[6], Range(0.6, 1.3));
                }
                if (Rate(4 * k))
                    AddRipple(Range(-2, 2), Range(-2, 2), 4, PoolRadius(time) * Range(0.7, 1), 0.9, 1, strength: 0.8);
                if (Rate(7 * k))
                    Spawn(Kind.Star, Range(-14, 14), -Range(10, h + 8), Range(-6, 6), -4, Range(0.25, 0.55),
                        Chance(0.4) ? White : c[6], Range(0.8, 2.2));
            }

            internal void Contacts()
            {
                var p = owner.painter;
                foreach (var q in pops)
                {
                    double u = q.Age / 0.12, r = q.R + 3 * u;
                    p.Dot(q.X + r, q.Y, c[6], 1 - u);
                    p.Dot(q.X - r, q.Y, c[6], 1 - u);
                    p.Dot(q.X + 0.7 * r, q.Y - 0.7 * r, c[6], 1 - u);
                    p.Dot(q.X - 0.7 * r, q.Y - 0.7 * r, c[6], 1 - u);
                    p.Dot(q.X, q.Y - r, c[6], 1 - u);
                }
                foreach (var q in hits)
                {
                    double u = q.Age / 0.14;
                    if (u < 0.5) p.Dot(q.X, q.Y, White);
                    if (q.Size > 1) p.Line(q.X, q.Y - 1, q.X, q.Y - 1 - 3 * (1 - u), u < 0.4 ? White : c[6]);
                    p.Glow(q.X, q.Y, 4, c[5], 0.25 * (1 - u));
                }
            }
        }
    }
}
