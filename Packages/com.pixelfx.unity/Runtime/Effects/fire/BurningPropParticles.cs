using System.Collections.Generic;
using static System.Math;
using static PixelFx.FireDrawing;

namespace PixelFx
{
    internal abstract partial class BurningProp
    {
        protected struct Particle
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

        private Particle[] plume, licks;
        private TipParticle[] puffs;
        private EmberParticle[] embers;
        private List<(double X, double Y, double Life, double Size, double Phase)> visiblePuffs;

        private void InitParticles((double X, double Y, double Height, double Width, bool Back)[] design,
            double spread, (int Puffs, int Licks, int Smoke, int Embers) rates,
            (double Size, double MinLife, double MaxLife) smoke)
        {
            plume = new Particle[rates.Smoke * duration];
            for (int i = 0; i < plume.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 300), i);
                plume[i] = new Particle
                {
                    Born = r.Range(0, duration), X = r.Range(-spread, spread) * 0.7, Y = -flameHeight * 0.8 - r.Range(0, 6),
                    Vx = r.Range(-2, 2), Vy = -r.Range(10, 17), Life = r.Range(smoke.MinLife, smoke.MaxLife),
                    Size = r.Range(0.7, 1.1) * smoke.Size,
                };
            }

            puffs = new TipParticle[tongues.Length * rates.Puffs * duration];
            visiblePuffs = new List<(double, double, double, double, double)>(puffs.Length);
            for (int i = 0; i < puffs.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 200), i);
                double born = r.Range(0, duration), life = r.Range(0.14, 0.3);
                bool smokes = r.Range(0, 1) < 0.45;
                double smokeLife = r.Range(0.8, 1.4);
                puffs[i] = new TipParticle
                {
                    SmokeLife = smokes ? smokeLife : 0,
                    Body = new Particle
                    {
                        Born = born, Life = life, X = r.Range(-1, 1), Y = r.Range(0, 4),
                        Vx = r.Range(-4, 4), Vy = -r.Range(15, 30),
                        Size = r.Range(0.8, 1.6) * (0.8 + 0.6 * design[i % tongues.Length].Height),
                        Phase = r.Range(0, 1),
                    },
                };
            }

            licks = new Particle[tongues.Length * rates.Licks * duration];
            for (int i = 0; i < licks.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 220), i);
                licks[i] = new Particle
                {
                    Born = r.Range(0, duration), Vx = r.Range(-3, 3), Vy = -r.Range(12, 22),
                    Size = r.Range(0.9, 1.6) * (0.8 + 0.5 * design[i % tongues.Length].Height), Life = 0.26,
                };
            }

            embers = new EmberParticle[rates.Embers * duration];
            for (int i = 0; i < embers.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 500), i);
                embers[i] = new EmberParticle
                {
                    Body = new Particle
                    {
                        Born = r.Range(0, duration), X = r.Range(-spread, spread), Y = -r.Range(flameHeight * 0.3, flameHeight * 0.8),
                        Vx = r.Range(-15, 15), Vy = -r.Range(25, 60), Life = r.Range(1.1, 2.4),
                        Size = r.Range(0, 1) < 0.15 ? 2 : r.Range(1, 1.6), Phase = r.Range(0, 6.3),
                    },
                    PhaseY = r.Range(0, 6.3),
                };
            }
        }

        private void DrawPlume(double time)
        {
            foreach (var q in plume)
            {
                // A short loop can still have live particles from the previous cycle.
                for (double age = Wrap(time - q.Born); age < q.Life; age += duration)
                {
                    var (x, _) = Drift(q.X, q.Vx, wind, 1.6, age);
                    var (y, _) = Drift(q.Y, q.Vy, -20, 1, age);
                    SmokePuff(painter, x + NoiseAt(time - age, 0.8, seed + 60) * (1.5 + 2.5 * age), baseY + y,
                        1 - age / q.Life, q.Size, smokeInk, false, 1);
                }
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
                var (sx, _) = Drift(x, vx * 0.6, wind, 1.6, smokeAge);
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
                for (double age = Wrap(time - q.Born); age < q.Life; age += duration)
                {
                    var (x, _) = Drift(q.X, q.Vx, 0, 1.6, age);
                    var (y, _) = Drift(q.Y, q.Vy, -30, 1.6, age);
                    x += 7 * (Sin(age * 2.3 + q.Phase) - Sin(q.Phase));
                    y += 2 * (Sin(age * 3 + particle.PhaseY) - Sin(particle.PhaseY));
                    DrawEmber(x, baseY + y, 1 - age / q.Life, q.Size, age * 40 + q.Phase);
                }
            }
        }

        protected void DrawEmber(double x, double y, double k, double size, double phase)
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
