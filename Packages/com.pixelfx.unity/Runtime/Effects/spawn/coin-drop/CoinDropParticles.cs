using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/coin-drop.js and core/sim.js. See NOTICE.txt.
    internal sealed partial class CoinDropEffect
    {
        private struct Puff
        {
            internal double X, Y, Vx, Vy, Life, MaxLife, Size;
        }

        private struct Particle
        {
            internal double X, Y, Vx, Vy, Life, MaxLife, Size, Phase;
            internal uint Color;
            internal bool Dust;
        }

        private struct Light
        {
            internal double X, Y, Radius, Strength, Life, MaxLife;
            internal uint Color;
        }

        private readonly Puff[] puffs;
        private readonly Particle[] particles;
        private readonly Light[] lights = new Light[2 + MaxCount * 3];
        private int particleCount, lightCount;

        // Smoke, particles and bounce spin share one random sequence upstream.
        // Simplified consumes the same samples without storing or stepping decorations.
        private void StartSmoke()
        {
            for (int i = 0; i < 10; i++)
            {
                double angle = i / 10.0 * Tau + random.Range(-0.25, 0.25), speed = random.Range(60, 100);
                double life = random.Range(0.55, 0.85), size = random.Range(4, 6);
                if (puffs == null) continue;
                puffs[i] = new Puff
                {
                    X = Cos(angle) * 2, Y = CenterY + Sin(angle) * 2,
                    Vx = Cos(angle) * speed, Vy = Sin(angle) * speed * 0.7 - 10,
                    Size = size, Life = life, MaxLife = life
                };
            }
        }

        private void Spawn(double x, double y, double vx, double vy, double life, uint ink, double size, bool dust = false)
        {
            double phase = random.Range(0, 100);
            if (particles == null) return;
            particles[particleCount++] = new Particle
            {
                X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life,
                Phase = phase, Size = size, Color = dust ? smoke[1] : ink, Dust = dust
            };
        }

        private void Burst(double x, bool initial)
        {
            int count = initial ? 8 : 5;
            for (int i = 0; i < count; i++)
            {
                double angle = initial ? random.Range(0, Tau) : random.Range(-PI, 0);
                double speed = initial ? random.Range(50, 120) : random.Range(25, 60);
                double life = random.Range(0.3, initial ? 0.6 : 0.55);
                int pick = (int)random.Range(0, 3);
                double size = initial ? random.Range(0.8, 1.8) : random.Range(0.7, 1.4);
                Spawn(x, initial ? CenterY : -3, Cos(angle) * speed, Sin(angle) * speed - (initial ? 20 : 0),
                    life, pick == 0 ? White : gold[7 - pick], size);
            }
        }

        private void Landing(double x, bool first)
        {
            Spawn(x, -3, 0, -8, 0.25, White, first ? 2.2 : 1.4);
            for (int j = 0; j < 2; j++)
                Spawn(x + random.Range(-1, 1), -0.5, Sign() * random.Range(8, 24), -random.Range(2, 8),
                    random.Range(0.25, 0.45), 0, random.Range(1, 1.8), true);
            Flash(x, -3, 12, gold[5], 0.5, 0.15);
        }

        private void Flash(double x, double y, double radius, uint ink, double strength, double life)
        {
            lights[lightCount++] = new Light
            {
                X = x, Y = y, Radius = radius, Color = ink, Strength = strength, Life = life, MaxLife = life
            };
        }

        private void UpdateParticles()
        {
            int alive = 0;
            for (int i = 0; i < lightCount; i++)
            {
                var l = lights[i];
                if ((l.Life -= Step) > 0) lights[alive++] = l;
            }
            lightCount = alive;
            if (particles == null) return;
            for (int i = 0; i < puffs.Length; i++)
            {
                ref var p = ref puffs[i];
                if ((p.Life -= Step) <= 0) continue;
                p.Vx -= p.Vx * 7 * Step;
                p.Vy -= p.Vy * 7 * Step + 26 * Step;
                p.X += p.Vx * Step;
                p.Y += p.Vy * Step;
            }
            alive = 0;
            for (int i = 0; i < particleCount; i++)
            {
                var p = particles[i];
                if ((p.Life -= Step) <= 0) continue;
                double drag = p.Dust ? 4 : 1.6;
                p.Vx -= p.Vx * drag * Step;
                p.Vy -= p.Vy * drag * Step + 5 * Step;
                p.X += p.Vx * Step;
                p.Y += p.Vy * Step;
                particles[alive++] = p;
            }
            particleCount = alive;
        }

        private void DrawParticles(bool back)
        {
            for (int i = 0; i < particleCount; i++)
            {
                ref var p = ref particles[i];
                if (p.Dust != back) continue;
                double k = p.Life / p.MaxLife;
                if (p.Dust)
                {
                    painter.SoftDisc(p.X, p.Y, p.Size * (0.6 + (1 - k) * 0.9), p.Color, Pow(k, 1.3) * 0.7, 0);
                    continue;
                }
                double tw = 0.6 + 0.4 * Sin(time * (8 + p.Phase % 5) + p.Phase);
                if (p.Size < 1)
                {
                    if (tw * k > 0.25) painter.Dot(p.X, p.Y, tw > 0.8 ? White : p.Color);
                    painter.Glow(p.X, p.Y, 3, p.Color, 0.4 * k * tw);
                }
                else ExplosionDrawing.Sparkle(painter, p.X, p.Y, p.Size * tw * Min(1, k * 3),
                    p.Color, Scale(p.Color, 0.75), 0.5 * k * tw);
            }
        }

        private void DrawLights()
        {
            for (int i = 0; i < lightCount; i++)
            {
                ref var l = ref lights[i];
                double k = l.Life / l.MaxLife;
                painter.Glow(l.X, l.Y, l.Radius * (0.55 + 0.45 * k), l.Color, l.Strength * k * k);
            }
        }
    }
}
