using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/healing-bloom.js. See NOTICE.txt.
    internal sealed partial class HealingBloomEffect
    {
        private struct Glyph
        {
            internal double X, Y, Start, Life, Phase;
            internal int Radius;
        }

        private struct Petal
        {
            internal double X, Y, Vx, Vy, Angle, Spin, Flip, Roll, Life;
        }

        private readonly Petal[] flying = new Petal[PetalCount];
        private int flyingCount;
        private readonly Glyph[] glyphs = new Glyph[163]; // At most one per 120 Hz step during the 1.35 s bloom.
        private int glyphCount;
        private bool sprouted, popped;

        protected override void ResetEmission()
        {
            lights.Reset();
            sprouted = popped = false;
            flyingCount = glyphCount = 0;
            Array.Clear(detached, 0, detached.Length);
        }

        protected override void Emit()
        {
            var top = StemPoint(12);
            if (!sprouted)
            {
                sprouted = true;
                if (full)
                {
                    for (int i = 0; i < 8; i++)
                        Spawn(Kind.Grit, Range(-3, 3), -1, Range(-40, 40), -Range(40, 100),
                            Range(0.5, 0.8), colors[Chance(0.5) ? 2 : 3]);
                    for (int i = 0; i < 3; i++)
                        Spawn(Kind.Dust, Range(-3, 3), -1, Side() * Range(10, 30), -Range(4, 10),
                            Range(0.4, 0.6), colors[3], Range(1.5, 2.5));
                }
            }
            if (full && time > Stem && time < Bud && Chance(0.3))
            {
                double angle = Range(0, Tau), d = Range(14, 26);
                double x = top.x + Cos(angle) * d, y = top.y - 3 + Sin(angle) * d * 0.8;
                Spawn(Kind.Streak, x, y, (top.x - x) * 3.4, (top.y - 3 - y) * 3.4,
                    Range(0.18, 0.26), colors[Chance(0.5) ? 14 : 6]);
            }
            if (!popped && time >= Open - 0.12)
            {
                popped = true;
                lights.Add(top.x, top.y - 3, 22, White, 0.45, 0.08);
                lights.Add(top.x, top.y - 3, 70, colors[14], 0.5, 0.8);
                if (full)
                {
                    for (int i = 0; i < 16; i++)
                    {
                        double a = Range(0, Tau), speed = Range(40, 120);
                        Spawn(Kind.Mote, top.x, top.y - 3, Cos(a) * speed, Sin(a) * speed - 20,
                            Range(0.4, 0.8), colors[Chance(0.5) ? 15 : 7], 0.7);
                    }
                    for (int i = 0; i < 5; i++)
                        Spawn(Kind.Star, top.x + Range(-10, 10), top.y - Range(0, 14), 0, -6,
                            Range(0.3, 0.6), colors[15], Range(1, 2.4), Range(0, 0.3));
                }
            }
            if (time > Open && time < Wilt && Chance(0.13))
                glyphs[glyphCount++] = new Glyph { X = Range(-22, 22), Y = -Range(2, 36), Start = time,
                    Life = Min(Range(0.7, 1.1), Period - 0.05 - time), Radius = Chance(0.35) ? 3 : 2, Phase = Range(0, 9) };
            if (full && time > Open - 0.1 && time < Wilt && Chance(0.35))
                Spawn(Kind.Ember, Range(-20, 20), -Range(0, 8), Range(-6, 6), -Range(25, 55),
                    Min(Range(0.6, 1.1), Period - 0.05 - time), colors[Chance(0.6) ? 6 : 14], Chance(0.3) ? 2 : 1);
            Shed(top);
        }

        private void Shed((double x, double y) top)
        {
            for (int i = 0; i < PetalCount; i++)
            {
                if (detached[i] || time < Lift + i * 0.37 % 1 * 0.55) continue;
                detached[i] = true;
                double elevation = PI / 2 - 0.15, dx = Sin(elevation) * Cos(Azimuth(i));
                flying[flyingCount++] = new Petal {
                    X = top.x + dx * 10 * 0.6, Y = top.y - 3 - Cos(elevation) * 10 * 0.6,
                    Vx = dx * 30 + Range(-10, 10), Vy = -Range(25, 45), Angle = Atan2(-Cos(elevation), dx),
                    Spin = Range(-5, 5), Roll = Range(5, 9), Life = Min(Range(0.75, 1), Period - 0.45 - time)
                };
            }
            for (int i = flyingCount - 1; i >= 0; i--)
            {
                ref var p = ref flying[i];
                if (p.Life <= 0) continue;
                p.Life -= Step;
                if (p.Life <= 0)
                {
                    if (full) Spawn(Kind.Star, p.X, p.Y, 0, -8, Min(0.35, Period - 0.05 - time), colors[11], 1.8);
                    continue;
                }
                p.Vx -= p.Vx * 1.5 * Step;
                p.Vy -= p.Vy * 0.8 * Step + 10 * Step;
                p.X += p.Vx * Step + Sin(p.Flip) * 12 * Step;
                p.Y += p.Vy * Step;
                p.Angle += p.Spin * Step;
                p.Flip += p.Roll * Step;
            }
        }
    }
}
