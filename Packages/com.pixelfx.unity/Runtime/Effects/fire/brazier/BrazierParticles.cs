using System.Collections.Generic;
using static System.Math;
using static PixelFx.FireDrawing;

namespace PixelFx
{
    internal sealed partial class BrazierEffect
    {
        private struct Particle
        {
            internal double Born, X, Y, Vx, Vy, Life, Size, Phase;
        }

        private struct TipParticle
        {
            internal Particle Body;
            internal double SmokeLife;
        }

        private struct EmberParticle
        {
            internal Particle Body;
            internal double PhaseY;
        }

        private struct SparkParticle
        {
            internal Particle Body;
            internal double Frequency, Wobble;
        }

        private Particle[] plume, licks;
        private TipParticle[] puffs;
        private EmberParticle[] embers;
        private SparkParticle[] sparks;
        private List<(double X, double Y, double Life, double Size, double Phase)> visiblePuffs;

        private void InitParticles()
        {
            plume = new Particle[42];
            for (int i = 0; i < plume.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 300), i);
                plume[i] = new Particle
                {
                    Born = r.Range(0, Duration), X = r.Range(-Spread, Spread) * 0.7, Y = -FlameHeight * 0.8 - r.Range(0, 6),
                    Vx = r.Range(-2, 2), Vy = -r.Range(10, 17), Life = r.Range(1.6, 2.4), Size = r.Range(0.7, 1.1) * 3,
                };
            }

            puffs = new TipParticle[tongues.Length * 24];
            visiblePuffs = new List<(double, double, double, double, double)>(puffs.Length);
            for (int i = 0; i < puffs.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 200), i);
                double born = r.Range(0, Duration), life = r.Range(0.14, 0.3);
                bool smokes = r.Range(0, 1) < 0.45;
                double smokeLife = r.Range(0.8, 1.4);
                puffs[i] = new TipParticle
                {
                    SmokeLife = smokes ? smokeLife : 0,
                    Body = new Particle
                    {
                        Born = born, Life = life, X = r.Range(-1, 1), Y = r.Range(0, 4),
                        Vx = r.Range(-4, 4), Vy = -r.Range(15, 30),
                        Size = r.Range(0.8, 1.6) * (0.8 + 0.6 * Design[i % tongues.Length].Height),
                        Phase = r.Range(0, 1),
                    },
                };
            }

            licks = new Particle[tongues.Length * 12];
            for (int i = 0; i < licks.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 220), i);
                licks[i] = new Particle
                {
                    Born = r.Range(0, Duration), Vx = r.Range(-3, 3), Vy = -r.Range(12, 22),
                    Size = r.Range(0.9, 1.6) * (0.8 + 0.5 * Design[i % tongues.Length].Height), Life = 0.26,
                };
            }

            embers = new EmberParticle[30];
            for (int i = 0; i < embers.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 500), i);
                embers[i] = new EmberParticle
                {
                    Body = new Particle
                    {
                        Born = r.Range(0, Duration), X = r.Range(-Spread, Spread), Y = -r.Range(FlameHeight * 0.3, FlameHeight * 0.8),
                        Vx = r.Range(-15, 15), Vy = -r.Range(25, 60), Life = r.Range(1.1, 2.4),
                        Size = r.Range(0, 1) < 0.15 ? 2 : r.Range(1, 1.6), Phase = r.Range(0, 6.3),
                    },
                    PhaseY = r.Range(0, 6.3),
                };
            }

            sparks = new SparkParticle[60];
            for (int i = 0; i < sparks.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 600), i);
                double born = r.Range(0, Duration), side = r.Range(-1, 1);
                var body = new Particle
                {
                    Born = born, X = side * 8, Y = Rim - r.Range(4, 18), Vx = side * r.Range(10, 40),
                    Vy = -r.Range(70, 150), Life = r.Range(0.7, 1.7), Phase = r.Range(0, 6.3),
                };
                double frequency = r.Range(1.8, 3.2), wobble = r.Range(3, 8);
                body.Size = r.Range(0, 1) < 0.12 ? 2 : 1;
                sparks[i] = new SparkParticle { Body = body, Frequency = frequency, Wobble = wobble };
            }
        }

        private void DrawPlume(double time)
        {
            foreach (var q in plume)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, _) = Drift(q.X, q.Vx, 3, 1.6, age);
                var (y, _) = Drift(q.Y, q.Vy, -20, 1, age);
                SmokePuff(painter, x + NoiseAt(time - age, 0.8, seed + 60) * (1.5 + 2.5 * age), Rim + y,
                    1 - age / q.Life, q.Size, smokeInk, false, 1);
            }
        }

        private void GatherPuffs(double time)
        {
            visiblePuffs.Clear();
            for (int i = 0; i < puffs.Length; i++)
            {
                var particle = puffs[i];
                var q = particle.Body;
                double age = Wrap(time - q.Born), smokeAge = age - q.Life;
                if (smokeAge >= 0 && (particle.SmokeLife == 0 || smokeAge > particle.SmokeLife)) continue;
                var tip = Tip(i % tongues.Length, time - age);
                double travel = Min(age, q.Life);
                var (x, vx) = Drift(tip.X + q.X, q.Vx, 0, 5, travel);
                var (y, vy) = Drift(tip.Y + q.Y, q.Vy, -95, 3.2, travel);
                if (smokeAge < 0)
                {
                    visiblePuffs.Add((x, y, 1 - age / q.Life, q.Size, q.Phase));
                    continue;
                }
                var (sx, _) = Drift(x, vx * 0.6, 3, 1.6, smokeAge);
                var (sy, _) = Drift(y, vy * 0.6 - 6, -16, 1.2, smokeAge);
                SmokePuff(painter, sx, sy, 1 - smokeAge / particle.SmokeLife, q.Size * 0.7, 0, false, 1);
            }
        }

        private void DrawTipFlames(double time)
        {
            for (int i = 0; i < licks.Length; i++)
            {
                var q = licks[i];
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var tip = Tip(i % tongues.Length, time - age);
                double x = tip.X + q.Vx * age, y = tip.Y - 2 + q.Vy * age, k = 1 - age / q.Life;
                double r = q.Size * (0.4 + 0.6 * k);
                painter.Circle(x, y, r + 0.6, heat[k > 0.5 ? 5 : 6]);
                if (k > 0.35) painter.Circle(x, y - 0.3, r * 0.6, heat[k > 0.7 ? 2 : 4]);
            }

            foreach (var q in visiblePuffs) Puff(painter, q.X, q.Y, q.Life, q.Size, q.Phase, heat);
        }

        private void DrawEmbers(double time)
        {
            foreach (var particle in embers)
            {
                var q = particle.Body;
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, _) = Drift(q.X, q.Vx, 0, 1.6, age);
                var (y, _) = Drift(q.Y, q.Vy, -30, 1.6, age);
                x += 7 * (Sin(age * 2.3 + q.Phase) - Sin(q.Phase));
                y += 2 * (Sin(age * 3 + particle.PhaseY) - Sin(particle.PhaseY));
                DrawEmber(x, Rim + y, 1 - age / q.Life, q.Size, age * 40 + q.Phase);
            }
        }

        private void DrawSparks(double time)
        {
            foreach (var particle in sparks)
            {
                var q = particle.Body;
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, vx) = Drift(q.X, q.Vx, 0, 1.9, age);
                var (y, vy) = Drift(q.Y, q.Vy, -22, 1.9, age);
                double k = 1 - age / q.Life, sway = Min(1, age * 1.5);
                double angle = age * particle.Frequency + q.Phase;
                x += particle.Wobble * (Sin(angle) - Sin(q.Phase)) * sway;
                vx += particle.Wobble * particle.Frequency * Cos(angle) * sway;
                if (Sqrt(vx * vx + vy * vy) > 40) Spark(painter, x, y, vx, vy, k, heat);
                else DrawEmber(x, y, k, q.Size, age * 40 + q.Phase);
            }
        }

        private void DrawEmber(double x, double y, double k, double size, double phase)
        {
            if (k < 0.25 && Sin(phase) < 0) return;
            uint ink = heat[k > 0.6 ? 1 : k > 0.3 ? 2 : 4];
            if (size >= 2)
            {
                uint rim = heat[k > 0.45 ? 4 : 6];
                painter.Dot(x - 1, y, rim);
                painter.Dot(x + 1, y, rim);
                painter.Dot(x, y - 1, rim);
                painter.Dot(x, y + 1, rim);
                painter.Dot(x, y, ink);
                painter.Glow(x, y, 8, ink, 0.4 * k);
                return;
            }
            painter.Dot(x, y, ink);
            if (size > 1.4) painter.Dot(x, y + 1, heat[6]);
            painter.Glow(x, y, 3 + size, ink, 0.35 * k);
        }
    }
}
