using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/firework-burst.js. See NOTICE.txt.
    internal sealed partial class FireworkBurstEffect
    {
        private const int Outer = 66, Inner = 26;
        private const double TrailDuration = 0.34, ColorChange = 0.22;
        private const int Samples = (int)(TrailDuration / Step) + 1;

        private struct Star
        {
            internal double X, Y, Vx, Vy, Life, Age, Accumulator, Seed;
            internal bool Big;
            internal uint[] Ramp;
        }

        private struct Pop
        {
            internal double X, Y, Start, Life;
            internal uint Ink;
        }

        private readonly Star[] stars;
        private readonly Pop[] pops;
        // Both shells ignite together, so one circular clock serves all their position histories.
        private readonly (double X, double Y)[] trail;
        private readonly double[] sampleTimes = new double[Samples];
        private int starCount, popCount, newest, historyCount;

        private void EmitShell(int count, double speed, uint[] ramp, double minLife, double maxLife)
        {
            for (int i = 0; i < count; i++)
            {
                if (!full && i % 3 != 0)
                {
                    SkipSamples(7);
                    continue;
                }
                double z = random.Range(-1, 1), angle = random.Range(0, Tau);
                double projected = Sqrt(1 - z * z), v = speed * random.Range(0.93, 1.05);
                stars[starCount++] = new Star
                {
                    Vx = Cos(angle) * projected * v, Vy = Sin(angle) * projected * v,
                    Life = random.Range(minLife, maxLife), Ramp = ramp,
                    Big = Chance(0.2), Accumulator = random.Range(0, 1), Seed = random.Range(0, 100)
                };
            }
        }

        private void AdvanceStars()
        {
            newest = (newest + 1) % Samples;
            historyCount = Min(Samples, historyCount + 1);
            sampleTimes[newest] = time;
            // Update in reverse emission order to keep glitter and crackles on the source RNG stream.
            for (int i = starCount - 1; i >= 0; i--)
            {
                ref var s = ref stars[i];
                if (s.Age >= s.Life) continue;
                s.Age += Step;
                double k = s.Age / s.Life;
                if (k >= 1)
                {
                    if (full) EmitPops(s);
                    continue;
                }
                s.Vx -= s.Vx * 2.6 * Step;
                s.Vy -= s.Vy * 2.6 * Step - 88 * Step;
                s.X += s.Vx * Step;
                s.Y += s.Vy * Step;
                trail[i * Samples + newest] = (s.X, s.Y);
                if (!full) continue;
                for (s.Accumulator += Step * (k < 0.25 ? 4 : 11); s.Accumulator > 1; s.Accumulator--)
                    Spawn(Kind.Star, s.X, s.Y, s.Vx * 0.15 + random.Range(-6, 6), s.Vy * 0.15 + random.Range(0, 10),
                        random.Range(0.35, 0.8), Chance(0.5) ? Gold[5] : White, Chance(0.15) ? random.Range(1, 1.6) : 0.5);
            }
        }

        private void EmitPops(in Star star)
        {
            int count = star.Big ? 3 : 2;
            for (int j = 0; j < count; j++)
                pops[popCount++] = new Pop
                {
                    X = star.X + random.Range(-3, 3), Y = star.Y + random.Range(-3, 3),
                    Start = time + random.Range(0, 0.18), Life = random.Range(0.06, 0.12),
                    Ink = Chance(0.6) ? White : star.Ramp[5]
                };
        }

        private void DrawStars()
        {
            for (int i = 0; i < starCount; i++)
            {
                ref var s = ref stars[i];
                if (s.Age >= s.Life) continue;
                double k = s.Age / s.Life;
                int offset = i * Samples, current = newest;
                for (int j = 1; j < historyCount; j++)
                {
                    int previous = current == 0 ? Samples - 1 : current - 1;
                    double elapsed = time - sampleTimes[current], u = elapsed / TrailDuration;
                    // A segment keeps the color it had at emission, including the initial gold phase.
                    var trailRamp = s.Age - elapsed < ColorChange ? Gold : s.Ramp;
                    uint ink = trailRamp[u < 0.3 ? 5 : u < 0.6 ? 4 : 3];
                    var a = trail[offset + current];
                    var b = trail[offset + previous];
                    painter.Line(a.X, a.Y, b.X, b.Y, ink, Pow(1 - u, 0.8) * (1.3 - k * 0.6));
                    current = previous;
                }
                if (k > 0.72 && Sin(time * 60 + s.Seed) < -0.2) continue;
                var ramp = s.Age < ColorChange ? Gold : s.Ramp;
                uint head = s.Age < 0.04 ? White : ramp[k < 0.55 && s.Age >= ColorChange ? 6 : 5];
                painter.Dot(s.X, s.Y, head);
                if (s.Big && k < 0.6 && s.Age > 0.06)
                {
                    painter.Dot(s.X + 1, s.Y, ramp[5]);
                    painter.Dot(s.X - 1, s.Y, ramp[5]);
                    painter.Dot(s.X, s.Y + 1, ramp[5]);
                    painter.Dot(s.X, s.Y - 1, ramp[5]);
                }
                painter.Glow(s.X, s.Y, s.Big ? 7 : 5, ramp[4],
                    (s.Big ? 0.7 : 0.5) * (1 - k * 0.6) * Min(1, s.Age / 0.2));
            }
            for (int i = 0; i < popCount; i++)
            {
                var q = pops[i];
                double u = (time - q.Start) / q.Life;
                if (u < 0 || u > 1) continue;
                ExplosionDrawing.Sparkle(painter, q.X, q.Y, 2.6 * Sin(PI * u), q.Ink, Mix(q.Ink, colors[3], 0.5), 0.5);
            }
        }
    }
}
