using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/firework-rocket.js. See NOTICE.txt.
    internal sealed partial class FireworkRocketEffect
    {
        private const int Count = 9;
        private const double TrailDuration = 1.15;
        private const int Samples = (int)(TrailDuration / Step) + 1;
        private static readonly uint Cyan = Hex(0x7cd8f0), Blue = Hex(0x36a2c8);

        private struct Frond
        {
            internal double X, Y, Vx, Vy, Age, Life, Accumulator, Seed;
        }

        private struct Pop
        {
            internal double X, Y, Start, Life;
            internal uint Ink;
        }

        private readonly Frond[] fronds = new Frond[Count];
        private readonly Pop[] pops = new Pop[4 * Count];
        // All nine fronds start on the same tick and share a circular history clock.
        private readonly double[] sampleTimes = new double[Samples];
        private readonly (double X, double Y)[] trail = new (double, double)[Count * Samples];
        private int newest, historyCount, popCount;

        private void LaunchFronds()
        {
            for (int i = 0; i < Count; i++)
            {
                double a = -PI / 2 + (i - 4) / 4.0 * 1.4 + random.Range(-0.1, 0.1);
                double speed = random.Range(180, 210) * (1 - 0.12 * Abs(i - 4) / 4);
                fronds[i] = new Frond
                {
                    X = Tip.X, Y = Tip.Y, Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                    Life = random.Range(1.8, 2.15), Accumulator = random.Range(0, 1), Seed = random.Range(0, 100)
                };
            }
        }

        private void AdvanceFronds()
        {
            newest = (newest + 1) % Samples;
            sampleTimes[newest] = time;
            historyCount = Min(Samples, historyCount + 1);
            // Reverse iteration keeps glitter and crackles in the upstream emission order.
            for (int i = Count - 1; i >= 0; i--)
            {
                ref var f = ref fronds[i];
                if (f.Age >= f.Life) continue;
                f.Age += Step;
                if (f.Age >= f.Life)
                {
                    if (full) EmitPops(f);
                    continue;
                }
                f.Vx -= f.Vx * 1.35 * Step;
                f.Vy -= f.Vy * 1.35 * Step - 105 * Step;
                f.X += f.Vx * Step;
                f.Y += f.Vy * Step;
                trail[i * Samples + newest] = (f.X, f.Y);
                if (!full) continue;
                for (f.Accumulator += Step * 34; f.Accumulator > 1; f.Accumulator--)
                    Spawn(Kind.Star, f.X + random.Range(-1, 1), f.Y + random.Range(-1, 1),
                        f.Vx * 0.1 + random.Range(-5, 5), random.Range(0, 14), random.Range(0.5, 1.1),
                        Chance(0.6) ? colors[5] : White, Chance(0.12) ? random.Range(1, 1.5) : 0.5);
            }
        }

        private void EmitPops(in Frond f)
        {
            for (int i = 0; i < 4; i++)
                pops[popCount++] = new Pop
                {
                    X = f.X + random.Range(-5, 5), Y = f.Y + random.Range(-5, 5),
                    Start = time + random.Range(0, 0.2), Life = random.Range(0.06, 0.12),
                    Ink = Chance(0.5) ? White : Cyan
                };
        }

        private void DrawFronds()
        {
            for (int i = 0; i < Count; i++)
            {
                ref var f = ref fronds[i];
                if (f.Age >= f.Life) continue;
                double k = f.Age / f.Life;
                DrawTrail(i * Samples, k);
                if (k > 0.8 && Sin(time * 55 + f.Seed) < 0) continue;
                Rect(f.X - 0.5, f.Y - 0.5, 2, 2, k < 0.5 ? White : colors[6]);
                if (k < 0.6)
                {
                    painter.Dot(f.X - 1, f.Y, colors[5]);
                    painter.Dot(f.X + 2, f.Y, colors[5]);
                    painter.Dot(f.X, f.Y - 1, colors[5]);
                    painter.Dot(f.X, f.Y + 2, colors[5]);
                }
                painter.Glow(f.X, f.Y, 10, colors[4], 0.6 * (1 - k * 0.5));
            }
            for (int i = 0; i < popCount; i++)
            {
                var q = pops[i];
                double u = (time - q.Start) / q.Life;
                if (u >= 0 && u <= 1)
                    ExplosionDrawing.Sparkle(painter, q.X, q.Y, 2.8 * Sin(PI * u), q.Ink, Blue, 0.5);
            }
        }

        private void DrawTrail(int offset, double age)
        {
            int current = newest;
            for (int j = 1; j < historyCount; j++)
            {
                int previous = current == 0 ? Samples - 1 : current - 1;
                if (time - sampleTimes[previous] > TrailDuration) break;
                double u = (time - sampleTimes[current]) / TrailDuration;
                double alpha = Pow(1 - u, 0.6) * (1.25 - age * 0.45);
                var a = trail[offset + current];
                var b = trail[offset + previous];
                uint ink = colors[u < 0.08 ? 6 : u < 0.25 ? 5 : u < 0.5 ? 4 : u < 0.75 ? 3 : 2];
                painter.Line(a.X, a.Y, b.X, b.Y, ink, alpha);
                if (full && u < 0.7)
                    painter.Line(a.X + 1, a.Y, b.X + 1, b.Y, colors[u < 0.25 ? 5 : u < 0.5 ? 3 : 2], alpha * 0.85);
                if (full && u < 0.35)
                    painter.Line(a.X, a.Y + 1, b.X, b.Y + 1, colors[3], alpha * 0.6);
                current = previous;
            }
        }
    }
}
