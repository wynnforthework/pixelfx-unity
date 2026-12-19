using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/wave-crash.js. See NOTICE.txt.
    internal sealed partial class WaveCrashEffect
    {
        private sealed class Spray : WaterSimulation
        {
            private struct Puff
            {
                internal double X, Y, Vx, Vy, Start, End, Life, Duration, Delay;
            }

            private readonly WaveCrashEffect owner;
            private readonly List<Puff> foam = new List<Puff>(96);
            private readonly List<(double X, double Y, double Age)> hits = new List<(double, double, double)>(64);
            internal bool Crashed { get; private set; }

            internal Spray(WaveCrashEffect effect) : base(effect) => owner = effect;

            protected override void ResetEmission()
            {
                base.ResetEmission();
                foam.Clear();
                hits.Clear();
                Crashed = false;
            }

            private void AddPuff(double x, double y, double vx, double vy, double r0, double r1,
                double life, double delay = 0) =>
                foam.Add(new Puff { X = x, Y = y, Vx = vx, Vy = vy, Start = r0, End = r1,
                    Life = life, Duration = life, Delay = delay });

            protected override void OnLand(Drop d)
            {
                AddRipple(d.X, d.Z, 0.6, 2 + d.Size * 1.8, 0.3 + d.Size * 0.1, 1, strength: 0.9, hot: 0.05);
                hits.Add((d.X, d.Z * Sy, 0));
            }

            protected override void Emit()
            {
                if (owner.full && time < Crash && CrestHeight(time) > 14 && Chance(0.5))
                    Spawn(Kind.Flake, CrestX(time) + Range(-4, 3), -CrestHeight(time) - Range(0, 2),
                        -Range(20, 60), -Range(10, 40), Range(0.5, 0.9), Chance(0.5) ? White : c[6], Range(0.6, 1.3));
                if (owner.full && LipProgress(time) > 0.3 && time < Crash && Chance(0.35))
                {
                    var tip = Lip(1, time);
                    AddDrop(tip.X, Range(-3, 3), -tip.Y, Range(30, 90), Range(-10, 10),
                        Range(-20, 40), Chance(0.3) ? 2 : 1);
                }
                if (!Crashed && time >= Crash)
                {
                    Crashed = true;
                    lights.Add(ImpactX, -20, 56, c[5], 0.8, 0.55);
                    lights.Add(ImpactX, -4, 22, White, 0.6, 0.1);
                    if (owner.full) Burst();
                    AddRipple(ImpactX, 0, 6, 40, 1.2, strength: 1.1, hot: 0.12);
                }
                if (Crashed && owner.full)
                {
                    if (time < Crash + 1.1 && Chance(0.45 * (1 - (time - Crash) / 1.1)))
                        AddPuff(CrestX(time) + Range(-6, 14), -Range(1, 4), Range(10, 40), -Range(10, 40),
                            Range(0.9, 1.8), Range(1.8, 3.6), Range(0.4, 0.8));
                    if (time < Crash + 0.8 && Chance(0.12))
                        AddMist(CrestX(time) + Range(-8, 8), -Range(2, 6), Range(10, 40), -Range(3, 10),
                            3, Range(7, 11), Range(0.8, 1.1), c[6], 0.2);
                }
                for (int i = foam.Count - 1; i >= 0; i--)
                {
                    var p = foam[i];
                    if (p.Delay > 0) p.Delay -= Step;
                    else if ((p.Life -= Step) <= 0)
                    {
                        foam.RemoveAt(i);
                        continue;
                    }
                    else
                    {
                        p.Vx -= p.Vx * 2.5 * Step;
                        p.Vy += (160 - p.Vy * 2.5) * Step;
                        p.X += p.Vx * Step;
                        p.Y = Min(p.Y + p.Vy * Step, -1);
                    }
                    foam[i] = p;
                }
                for (int i = hits.Count - 1; i >= 0; i--)
                {
                    var q = hits[i];
                    if ((q.Age += Step) > 0.12) hits.RemoveAt(i);
                    else hits[i] = q;
                }
                UpdateWater();
            }

            private void Burst()
            {
                for (int i = 0; i < 46; i++)
                {
                    double a = Range(-0.9, 0.6) * PI, v = Range(30, 120);
                    AddDrop(ImpactX + Range(-6, 6), Range(-4, 4), Range(2, 8), Cos(a) * v * 0.85 + 18,
                        Sin(a) * v * 0.5, Range(120, 320), Chance(0.15) ? 3 : Chance(0.35) ? 2 : 1, Range(0, 0.1));
                }
                for (int i = 0; i < 14; i++)
                    AddDrop(ImpactX + Range(-3, 3), Range(-2, 2), Range(2, 6), Range(-15, 25), Range(-8, 8),
                        Range(220, 300), Chance(0.3) ? 2 : 1, Range(0.04, 0.16));
                for (int i = 0; i < 34; i++)
                    AddPuff(ImpactX + Range(-12, 10), -Range(2, 12), Range(-40, 130), -Range(30, 150),
                        Range(1, 2), Range(1.8, 4.2), Range(0.4, 0.95), Range(0, 0.14));
                for (int i = 0; i < 34; i++)
                {
                    double a = Range(-PI * 0.95, -PI * 0.05), v = Range(40, 160);
                    Spawn(Kind.Flake, ImpactX + Range(-8, 8), -Range(4, 14), Cos(a) * v + 25, Sin(a) * v,
                        Range(0.6, 1.3), Chance(0.5) ? White : c[6], Range(0.6, 1.4), Range(0, 0.1));
                }
                for (int i = 0; i < 12; i++)
                    AddMist(ImpactX + Range(-10, 14), -Range(3, 16), Range(-20, 70), -Range(6, 24), 3,
                        Range(9, 15), Range(1.1, 1.7), Chance(0.5) ? c[6] : White, 0.26, Range(0, 0.2));
                for (int i = 0; i < 10; i++)
                    Spawn(Kind.Star, ImpactX + Range(-20, 24), -Range(6, 40), 0, -5, Range(0.3, 0.6),
                        c[6], Range(1, 2.4), Range(0.05, 0.4));
            }

            internal void Whitewater()
            {
                foreach (var p in foam)
                {
                    if (p.Delay > 0) continue;
                    double k = 1 - p.Life / p.Duration;
                    double r = (p.Start + (p.End - p.Start) * Out(k)) * (1 - Smooth(0.7, 1, k));
                    if (r > 0.6) owner.Billow(p.X, p.Y, r);
                }
                foreach (var q in hits)
                {
                    if (q.Age < 0.06) owner.painter.Dot(q.X, q.Y, White);
                    owner.painter.Glow(q.X, q.Y, 4, c[5], 0.25 * (1 - q.Age / 0.12));
                }
            }
        }
    }
}
