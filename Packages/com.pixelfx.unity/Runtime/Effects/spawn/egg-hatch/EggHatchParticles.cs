using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/egg-hatch.js and core/sim.js (Bits and Lights).
    internal sealed partial class EggHatchEffect
    {
        private struct Chip
        {
            internal double X, Y, Vx, Vy, Drag, Angle, Spin, Size, Life;
            internal uint Ink;
            internal bool Rest;
        }

        private struct Flash
        {
            internal double X, Y, Radius, Power, Life, Duration;
            internal uint Ink;
        }

        private readonly Chip[] chips = new Chip[20];
        private readonly Flash[] flashes = new Flash[5];
        private int chipCount, flashCount;

        private void Light(double x, double y, double radius, uint ink, double power, double life)
        {
            flashes[flashCount++] = new Flash
            {
                X = x, Y = y, Radius = radius, Ink = ink, Power = power, Life = life, Duration = life
            };
        }

        // Consume the upstream particle seed even when Simplified skips the particle.
        // The shell's second breakup shares this random sequence.
        private void Decorate(Kind kind, double x, double y, double vx, double vy, double life, uint ink = 0, double size = 1)
        {
            if (full) Spawn(kind, x, y, vx, vy, life, ink, size);
            else random.Range(0, 1);
        }

        private void CrackFlash(int stage)
        {
            Light(stage == 1 ? -3 : 2, -14 + stage, 8 + stage * 2, glow[1], 0.25 + stage * 0.08, 0.18);
            for (int j = 0; j < 2 + stage * 2; j++)
                Decorate(Kind.Star, random.Range(-5, 5), -random.Range(8, 17), random.Range(-20, 20),
                    -random.Range(10, 30), random.Range(0.25, 0.5), Chance(0.5) ? White : glow[2], random.Range(0.6, 1.4));
            for (int j = 0; j <= stage; j++)
                AddChip(random.Range(-4, 4), -random.Range(10, 16), random.Range(-50, 50), -random.Range(40, 90), false);
            Decorate(Kind.Dust, Side() * random.Range(5, 7), -0.5, Side() * random.Range(8, 18),
                -random.Range(1, 3), random.Range(0.15, 0.25), colors[5], random.Range(0.8, 1.4));
        }

        private void AddChip(double x, double y, double vx, double vy, bool burst)
        {
            double life = burst ? random.Range(0.55, 0.85) : random.Range(0.5, 0.8);
            double angle = random.Range(0, Tau), spin = random.Range(-20, 20);
            double size = burst ? random.Range(1.2, 2.4) : random.Range(1, 1.6);
            int pick = burst ? (int)random.Range(0, 4) : 2;
            if (!full) return;
            chips[chipCount++] = new Chip
            {
                X = x, Y = y, Vx = vx, Vy = vy, Life = life, Angle = angle, Spin = spin, Size = size,
                Drag = burst ? 0.6 : 0.5, Ink = pick == 3 ? glow[2] : colors[pick == 2 ? 4 : 5]
            };
        }

        private void OpenShell()
        {
            popped = true;
            BreakUp(true);
            for (int i = 0; i < 14; i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(70, 170);
                AddChip(random.Range(-5, 5), -Split - random.Range(0, 4), Cos(a) * speed, Sin(a) * speed, true);
            }
            for (int i = 0; i < 12; i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1.1), speed = random.Range(50, 110);
                double x = random.Range(-3, 3), life = random.Range(0.4, 0.9);
                int pick = (int)random.Range(0, 3);
                Decorate(Kind.Star, x, -Split - 2, Cos(a) * speed, Sin(a) * speed, life,
                    pick == 0 ? White : glow[3 - pick], random.Range(1, 2.2));
            }
            for (int i = 0; i < 10; i++)
            {
                double a = -PI / 2 + random.Range(-1, 1), speed = random.Range(100, 200);
                Decorate(Kind.Spark, random.Range(-3, 3), -Split - 1, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.45));
            }
            for (int i = 0; i < 4; i++)
            {
                int side = Side();
                Decorate(Kind.Dust, side * random.Range(5, 8), -1, side * random.Range(25, 50),
                    -random.Range(2, 6), random.Range(0.15, 0.25), colors[5], random.Range(1, 1.8));
            }
            Light(0, -Split - 10, 40, glow[1], 0.9, 0.55);
            Light(0, -Split - 2, 18, White, 0.9, 0.12);
            cupSpeed = Side() * 3;
        }

        private void UpdateChips()
        {
            for (int i = 0; i < chipCount; i++)
            {
                ref var chip = ref chips[i];
                if ((chip.Life -= Step) <= 0 || chip.Rest) continue;
                chip.Vy += Gravity * 0.9 * Step;
                chip.Vx -= chip.Vx * chip.Drag * Step;
                chip.Vy -= chip.Vy * chip.Drag * Step;
                chip.X += chip.Vx * Step;
                chip.Y += chip.Vy * Step;
                chip.Angle += chip.Spin * Step;
                if (chip.Y < 0 || chip.Vy <= 0) continue;
                chip.Y = -0.01;
                if (chip.Vy > 70)
                {
                    chip.Vy *= -0.3;
                    chip.Vx *= 0.7;
                    chip.Spin *= 0.6;
                }
                else chip.Rest = true;
            }
        }

        private void DrawChips()
        {
            for (int i = 0; i < chipCount; i++)
            {
                ref readonly var b = ref chips[i];
                if (b.Life <= 0) continue;
                double ca = Cos(b.Angle), sa = Sin(b.Angle), fade = Min(1, b.Life / 0.4);
                for (double d = -b.Size / 2; d <= b.Size / 2; d += 0.5)
                    painter.Dot(b.X + ca * d, b.Y + sa * d, d > b.Size / 2 - 0.6 ? White : b.Ink, fade);
            }
        }

        protected override void AfterParticles()
        {
            for (int i = 0; i < flashCount; i++) flashes[i].Life -= Step;
        }

        private void DrawLights()
        {
            for (int i = 0; i < flashCount; i++)
            {
                ref readonly var f = ref flashes[i];
                if (f.Life <= 0) continue;
                double k = f.Life / f.Duration;
                painter.Glow(f.X, f.Y, f.Radius * (0.55 + 0.45 * k), f.Ink, f.Power * k * k);
            }
        }
    }
}
