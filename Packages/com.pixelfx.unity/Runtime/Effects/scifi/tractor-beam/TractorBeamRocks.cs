using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class TractorBeamEffect
    {
        private const double Pop = 0.1, Hover = 0.32, Rise = 1.4, Life = Pop + Hover + Rise;
        private readonly Rock[] rocks = new Rock[7];

        private struct Rock
        {
            internal int Id;
            internal double Born, Orbit, Phase, Direction, Size, Angle, Spin;
        }

        private static double RandomSign(ref PixelFxRandom rng) => rng.Range(0, 1) < 0.5 ? -1 : 1;

        private void BuildRocks(int seed, ref PixelFxRandom rng)
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                rocks[i] = new Rock
                {
                    Id = unchecked(i + seed * 31),
                    Born = i / (double)rocks.Length * Period + rng.Range(-0.06, 0.06),
                    Orbit = rng.Range(8, 25),
                    Phase = (i % 2 == 0 ? PI : 0) + rng.Range(-0.45, 0.45),
                    Direction = RandomSign(ref rng),
                    Size = rng.Range(2.4, 4.4),
                    Angle = rng.Range(0, Tau),
                    Spin = rng.Range(-7, 7)
                };
            }
        }

        private static (double X, double Y, double Depth) Haul(double orbit, double phase, double direction,
            double turns, double progress)
        {
            double k = Pow(Min(1, Max(0, progress)), 1.8);
            double y = -2 + (Lens + 7) * k, angle = phase + direction * Tau * turns * k;
            double radius = orbit * (HalfWidth(y) / BaseRadius) * (1 - 0.5 * k);
            return (Cos(angle) * radius, y, Sin(angle));
        }

        private void DrawRocks(double t, bool back)
        {
            foreach (var r in rocks)
            {
                double age = Since(t, r.Born);
                if (age >= Life) continue;
                double lift = Max(0, (age - Pop - Hover) / Rise);
                if (lift <= 0)
                {
                    if (back) continue;
                    double k = Max(0, (age - Pop) / Hover);
                    double y = age < Pop ? 3 - 5 * (age / Pop) : -2 - 2 * k * k * (3 - 2 * k);
                    double wobble = age > Pop ? Sin(age * 55 + r.Phase * 9) * 0.7 : 0;
                    DrawRock(r, Cos(r.Phase) * r.Orbit + wobble, y, age, 0, false);
                    continue;
                }

                var pos = Haul(r.Orbit, r.Phase, r.Direction, 1.3, lift);
                if ((pos.Depth < 0) == back) DrawRock(r, pos.X, pos.Y, age, lift, back);
                // A rock disappearing behind the beam still lights the lens in front.
                if (!back && age > Life - 0.1)
                    ExplosionDrawing.Sparkle(painter, pos.X, Lens + 3, 5, colors[6], colors[5], 0.5);
            }

            if (back) return;
            // Upstream flash() uses the absolute birth time, unlike the wrapping rock ages.
            foreach (var r in rocks)
            {
                double age = t - (r.Born + Life - 0.08);
                if (age < 0 || age >= 0.28) continue;
                double k = 1 - age / 0.28;
                painter.Glow(0, Lens + 3, 30 * (0.55 + 0.45 * k), colors[5], 0.7 * k * k);
            }
        }

        private void DrawRock(Rock rock, double x, double y, double age, double lift, bool back)
        {
            double radius = Max(0.9, rock.Size * (1 - 0.6 * Pow(lift, 2.5)));
            double angle = rock.Angle + rock.Spin * age * (0.3 + lift * 2);
            if (lift > 0.15 && !back && particles != null)
            {
                var prev = Haul(rock.Orbit, rock.Phase, rock.Direction, 1.3, lift - 0.07);
                painter.Line(prev.X, prev.Y, x, y, colors, static (u, c) => (c[u > 0.6 ? 5 : 3], 0.7 * u));
                uint trail = Mix(stone[3], colors[5], 0.4);
                for (int i = 1; i <= 3; i++)
                {
                    double k = i / 3.0;
                    painter.SoftDisc(x + (prev.X - x) * k, y + (prev.Y - y) * k + 1, radius * (0.5 + 0.25 * i),
                        trail, 0.22 * (1 - i / 4.0) * lift, 0);
                }
            }

            uint lit = Mix(stone[4], colors[6], 0.3 + 0.6 * lift);
            painter.Shade(x - radius - 2, y - radius - 2, x + radius + 2, y + radius + 2,
                (x, y, radius, lift, back, rock.Id, ca: Cos(angle), sa: Sin(angle), stone, colors, lit),
                static (col, row, s) =>
                {
                    double dx = col - s.x, dy = row - s.y;
                    double u = dx * s.ca + dy * s.sa, v = -dx * s.sa + dy * s.ca;
                    double d = Sqrt(u * u + v * v);
                    // Interpolate between six seeded radii in the stone's rotating local space.
                    double f = ((Atan2(v, u) / Tau * 6) % 6 + 6) % 6;
                    int i = (int)Floor(f);
                    double a = PixelFxRandom.At(s.Id, i), b = PixelFxRandom.At(s.Id, (i + 1) % 6);
                    double edge = s.radius * (0.75 + 0.35 * (a + (b - a) * (f - i)));
                    if (d > edge + 0.8) return default;
                    if (d > edge) return (s.stone[0], 1);
                    if (s.back) return (s.stone[dy < -0.3 * s.radius ? 3 : 1], 1);
                    if (dy < -0.45 * s.radius) return (s.lift > 0.35 && d > edge - 1 ? s.colors[6] : s.lit, 1);
                    if (dy < -0.1 * s.radius) return (s.stone[dx < 0 ? 4 : 3], 1);
                    return (s.stone[dy > 0.35 * s.radius ? 1 : 2], 1);
                });
            if (!back && lift > 0) painter.Glow(x, y - radius, 5 + radius, colors[5], 0.25 * lift);
        }
    }
}
