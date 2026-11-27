using System.Collections.Generic;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class CampfireEffect
    {
        private struct Particle
        {
            internal double Born, X, Y, Vx, Vy, Life, Size, Phase;
        }

        private struct TipParticle
        {
            internal Particle Body;
            internal int Tongue;
            internal double SmokeLife;
        }

        private struct Pop
        {
            internal double Born, X, Y;
            internal (double Vx, double Vy, double Life)[] Sparks;
        }

        private Particle[] plume, woodPuffs, embers;
        private TipParticle[] shedPuffs, licks;
        private Pop[] pops;
        private List<(double X, double Y, double Life, double Size, double Phase)> visiblePuffs;

        private void InitParticles()
        {
            plume = new Particle[48];
            for (int i = 0; i < plume.Length; i++)
            {
                var r = new PixelFxRandom(seed + 300, i);
                plume[i] = new Particle
                {
                    Born = r.Range(0, Duration), X = r.Range(-5, 5), Y = -FlameHeight * 0.8 - r.Range(0, 8),
                    Vx = r.Range(-2, 2), Vy = -r.Range(10, 17), Life = r.Range(2, 2.9), Size = r.Range(2.4, 3.8),
                };
            }

            shedPuffs = new TipParticle[tongues.Length * 24];
            visiblePuffs = new List<(double, double, double, double, double)>(shedPuffs.Length);
            for (int i = 0; i < shedPuffs.Length; i++)
            {
                var r = new PixelFxRandom(seed + 200, i);
                double born = r.Range(0, Duration), life = r.Range(0.14, 0.3);
                bool smokes = r.Range(0, 1) < 0.45;
                double smokeLife = r.Range(0.8, 1.4);
                int index = i % tongues.Length;
                shedPuffs[i] = new TipParticle
                {
                    Tongue = index, SmokeLife = smokes ? smokeLife : 0,
                    Body = new Particle
                    {
                        Born = born, Life = life, X = r.Range(-1, 1), Y = r.Range(0, 4),
                        Vx = r.Range(-4, 4), Vy = -r.Range(15, 30),
                        Size = r.Range(0.8, 1.6) * (0.8 + 0.6 * TongueDesign[index].Height), Phase = r.Range(0, 1),
                    },
                };
            }

            woodPuffs = new Particle[90];
            for (int i = 0; i < woodPuffs.Length; i++)
            {
                var r = new PixelFxRandom(seed + 210, i);
                woodPuffs[i] = new Particle
                {
                    Born = r.Range(0, Duration), X = r.Range(-10, 10), Y = -r.Range(3, 8),
                    Vx = r.Range(-5, 5), Vy = -r.Range(20, 40), Life = r.Range(0.16, 0.3),
                    Size = r.Range(1, 1.8), Phase = r.Range(0, 1),
                };
            }

            licks = new TipParticle[tongues.Length * 12];
            for (int i = 0; i < licks.Length; i++)
            {
                var r = new PixelFxRandom(seed + 220, i);
                int index = i % tongues.Length;
                licks[i] = new TipParticle
                {
                    Tongue = index,
                    Body = new Particle
                    {
                        Born = r.Range(0, Duration), Vx = r.Range(-3, 3), Vy = -r.Range(12, 22),
                        Size = r.Range(0.9, 1.6) * (0.8 + 0.5 * TongueDesign[index].Height), Life = 0.26,
                    },
                };
            }

            pops = new Pop[4];
            for (int i = 0; i < pops.Length; i++)
            {
                var r = new PixelFxRandom(seed + 400, i);
                double born = r.Range(0, Duration), x = r.Range(-9, 9), y = -r.Range(4, 9);
                var sparks = new (double Vx, double Vy, double Life)[(int)r.Range(3, 6)];
                var spread = new PixelFxRandom((int)r.Range(0, 1000001));
                for (int j = 0; j < sparks.Length; j++)
                {
                    double a = -PI / 2 + spread.Range(-0.8, 0.8), speed = spread.Range(110, 220);
                    sparks[j] = (Cos(a) * speed, Sin(a) * speed, spread.Range(0.25, 0.6));
                }
                pops[i] = new Pop { Born = born, X = x, Y = y, Sparks = sparks };
            }

            embers = new Particle[36];
            for (int i = 0; i < embers.Length; i++)
            {
                var r = new PixelFxRandom(seed + 500, i);
                embers[i] = new Particle
                {
                    Born = r.Range(0, Duration), X = r.Range(-7, 7), Y = -r.Range(8, 18),
                    Vx = r.Range(-15, 15), Vy = -r.Range(25, 60), Life = r.Range(1.1, 2.5),
                    Size = r.Range(0, 1) < 0.15 ? 2 : r.Range(1, 1.6),
                };
                // Store the ember's independent horizontal and vertical phases.
                emberPhases[i] = (r.Range(0, 6.3), r.Range(0, 6.3));
            }
        }

        private readonly (double X, double Y)[] emberPhases = new (double, double)[36];

        private void DrawPlume(double time)
        {
            foreach (var q in plume)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, _) = Drift(q.X, q.Vx, 4, 1.6, age);
                var (y, _) = Drift(q.Y, q.Vy, -20, 1, age);
                SmokePuff(painter, x + NoiseAt(time - age, 0.8, seed + 60) * (2 + 3 * age), y,
                    1 - age / q.Life, q.Size, smokeInk, false, 1);
            }
        }

        private void GatherTipPuffs(double time)
        {
            visiblePuffs.Clear();
            foreach (var particle in shedPuffs)
            {
                var q = particle.Body;
                double age = Wrap(time - q.Born), smokeAge = age - q.Life;
                if (smokeAge >= 0 && (particle.SmokeLife == 0 || smokeAge > particle.SmokeLife)) continue;
                var tip = Tip(particle.Tongue, time - age);
                var (x, vx) = Drift(tip.X + q.X, q.Vx, 0, 5, Min(age, q.Life));
                var (y, vy) = Drift(tip.Y + q.Y, q.Vy, -95, 3.2, Min(age, q.Life));
                if (age < q.Life)
                {
                    visiblePuffs.Add((x, y, 1 - age / q.Life, q.Size, q.Phase));
                    continue;
                }
                var (sx, _) = Drift(x, vx * 0.6, 2, 1.6, smokeAge);
                var (sy, _) = Drift(y, vy * 0.6 - 6, -16, 1.2, smokeAge);
                SmokePuff(painter, sx, sy, 1 - smokeAge / particle.SmokeLife, q.Size * 0.7, 0, false, 1);
            }
        }

        private void DrawWoodPuffs(double time)
        {
            foreach (var q in woodPuffs)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, _) = Drift(q.X, q.Vx, 0, 5, age);
                var (y, _) = Drift(q.Y, q.Vy, -95, 3.2, age);
                Puff(painter, x, y, 1 - age / q.Life, q.Size, q.Phase, heat);
            }
        }

        private void DrawTipFlames(double time)
        {
            foreach (var particle in licks)
            {
                var q = particle.Body;
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var tip = Tip(particle.Tongue, time - age);
                double x = tip.X + q.Vx * age, y = tip.Y - 2 + q.Vy * age, k = 1 - age / q.Life;
                double r = q.Size * (0.4 + 0.6 * k);
                painter.Circle(x, y, r + 0.6, heat[k > 0.5 ? 5 : 6]);
                if (k > 0.35) painter.Circle(x, y - 0.3, r * 0.6, heat[k > 0.7 ? 2 : 4]);
            }
            foreach (var q in visiblePuffs) Puff(painter, q.X, q.Y, q.Life, q.Size, q.Phase, heat);
        }

        private void DrawPops(double time)
        {
            foreach (var p in pops)
            {
                double age = Wrap(time - p.Born);
                if (age >= 0.7) continue;
                if (age < 0.08)
                {
                    painter.Dot(p.X, p.Y, White);
                    painter.Glow(p.X, p.Y, 12, heat[1], 0.7 * (1 - age / 0.08));
                }
                foreach (var s in p.Sparks)
                {
                    if (age >= s.Life) continue;
                    var q = Bounce(p.X, p.Y, s.Vx, s.Vy, age);
                    Spark(painter, q.X, q.Y, q.Vx, q.Vy, 1 - age / s.Life, heat);
                }
            }
        }

        private static (double X, double Y, double Vx, double Vy) Bounce(double x, double y, double vx, double vy, double age)
        {
            for (int bounce = 0; bounce < 3; bounce++)
            {
                var endY = Drift(y, vy, 427, 2.2, age);
                if (endY.Position < 0 || y >= 0)
                {
                    var endX = Drift(x, vx, 0, 2.2, age);
                    return (endX.Position, endY.Position, endX.Velocity, endY.Velocity);
                }
                double lo = 0, hi = age;
                for (int i = 0; i < 16; i++)
                {
                    double mid = (lo + hi) / 2;
                    if (Drift(y, vy, 427, 2.2, mid).Position < 0) lo = mid;
                    else hi = mid;
                }
                var hitX = Drift(x, vx, 0, 2.2, hi);
                vy = -Abs(Drift(y, vy, 427, 2.2, hi).Velocity) * 0.45;
                x = hitX.Position;
                vx = hitX.Velocity * 0.7;
                y = -0.25;
                age -= hi;
            }
            var lastX = Drift(x, vx, 0, 2.2, age);
            var lastY = Drift(y, vy, 427, 2.2, age);
            return lastY.Position < 0 ? (lastX.Position, lastY.Position, lastX.Velocity, lastY.Velocity)
                : (lastX.Position, -0.25, lastX.Velocity, 0);
        }

        private void DrawEmbers(double time)
        {
            for (int i = 0; i < embers.Length; i++)
            {
                var q = embers[i];
                double age = Wrap(time - q.Born), k = 1 - age / q.Life;
                if (age >= q.Life) continue;
                var phase = emberPhases[i];
                if (k < 0.25 && Sin(age * 40 + phase.X) < 0) continue;
                var (x, _) = Drift(q.X, q.Vx, 0, 1.6, age);
                var (y, _) = Drift(q.Y, q.Vy, -30, 1.6, age);
                x += 7 * (Sin(age * 2.3 + phase.X) - Sin(phase.X));
                y += 2 * (Sin(age * 3 + phase.Y) - Sin(phase.Y));
                uint ink = heat[k > 0.6 ? 1 : k > 0.3 ? 2 : 4];
                if (q.Size >= 2)
                {
                    uint rim = heat[k > 0.45 ? 4 : 6];
                    painter.Dot(x - 1, y, rim);
                    painter.Dot(x + 1, y, rim);
                    painter.Dot(x, y - 1, rim);
                    painter.Dot(x, y + 1, rim);
                    painter.Dot(x, y, ink);
                    painter.Glow(x, y, 8, ink, 0.4 * k);
                    continue;
                }
                painter.Dot(x, y, ink);
                if (q.Size > 1.4) painter.Dot(x, y + 1, heat[6]);
                painter.Glow(x, y, 3 + q.Size, ink, 0.35 * k);
            }
        }
    }
}
