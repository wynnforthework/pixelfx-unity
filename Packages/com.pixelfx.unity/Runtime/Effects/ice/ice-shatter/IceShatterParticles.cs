using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-shatter.js and core/sim.js Bits and Lights.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceShatterEffect
    {
        private struct Fragment
        {
            internal double X, Y, Vx, Vy, GravityScale, Bounce, Life, Turn, Spin, Size;
            internal uint Ink;
            internal bool Chunk, Rest;
        }

        private struct FlashLight
        {
            internal double X, Y, Radius, Life, Duration, Power;
            internal uint Ink;
        }

        private readonly List<Fragment> fragments;
        private readonly List<FlashLight> lights = new List<FlashLight>(16);

        private void AddLight(double x, double y, double radius, uint ink, double power, double life) =>
            lights.Add(new FlashLight { X = x, Y = y, Radius = radius, Ink = ink, Power = power, Life = life, Duration = life });

        private void Impact()
        {
            for (int i = 0; i < 12; i++)
            {
                double a = PI + random.Range(-0.9, 0.9), speed = random.Range(50, 120);
                Spawn(Kind.Spark, HitX - 1, HitY, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.15, 0.4));
            }
            for (int i = 0; i < 6; i++)
            {
                double a = PI + random.Range(-1, 0.8), speed = random.Range(40, 100);
                AddFragment(HitX - 1, HitY + random.Range(-2, 2), Cos(a) * speed, Sin(a) * speed - 60,
                    0.85, 0.3, random.Range(0.5, 0.9), 20, 1.2, 2.4, 5);
            }
        }

        private void Scatter()
        {
            for (int i = 0; i < 46; i++)
            {
                double x = random.Range(-15, 19), y = -random.Range(1, 33), dx = x - HitX, dy = y - HitY;
                double distance = Sqrt(dx * dx + dy * dy), speed = random.Range(60, 200);
                if (!Inside(Outline, x, y)) continue;
                bool chunk = Chance(0.15);
                AddFragment(x, y, dx / distance * speed * 0.8 + random.Range(20, 90),
                    dy / distance * speed * 0.4 - random.Range(60, 240), 0.85, 0.32,
                    random.Range(0.8, 1.4), 22, 1.2, 3.4, 4, chunk);
            }
            for (int i = 0; i < 9; i++)
                Spawn(Kind.Vapour, random.Range(-6, 18), -random.Range(1, 6), random.Range(10, 130),
                    -random.Range(2, 12), random.Range(0.6, 1.1), colors[6], random.Range(2.2, 3.8));
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Dust, random.Range(-6, 16), -random.Range(1, 4), random.Range(30, 110),
                    -random.Range(2, 8), random.Range(0.5, 0.9), colors[5], random.Range(1.6, 2.8));
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Vapour, random.Range(-8, 18), -random.Range(8, 28), random.Range(-10, 50),
                    -random.Range(8, 24), random.Range(0.6, 1), colors[6], random.Range(2.6, 4));
            for (int i = 0; i < 16; i++)
            {
                double a = random.Range(-PI * 0.9, -0.1), speed = random.Range(40, 140);
                Spawn(Kind.Flake, random.Range(-8, 16), -random.Range(6, 28), Cos(a) * speed + 20,
                    Sin(a) * speed, random.Range(1, 1.6), Chance(0.6) ? White : colors[6], random.Range(0.5, 1.6));
            }
            for (int i = 0; i < 7; i++)
                Spawn(Kind.Star, random.Range(-14, 40), -random.Range(4, 40), random.Range(-8, 16),
                    -random.Range(4, 16), random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2.4));
        }

        private void Splinter(double x, double vx, int count)
        {
            for (int i = 0; i < count; i++)
                AddFragment(x + random.Range(-2, 2), -1, vx * 0.6 + random.Range(-35, 45), -random.Range(30, 100),
                    0.8, 0.35, random.Range(0.4, 0.8), 18, 1.2, 2.4, 4);
        }

        private void Land(double x, double vx)
        {
            Spawn(Kind.Vapour, x, -1, vx * 0.3 + random.Range(-15, 15), -random.Range(2, 10),
                random.Range(0.4, 0.7), colors[6], random.Range(1.6, 2.8));
            Splinter(x, vx, 2);
            if (Chance(0.3)) Spawn(Kind.Star, x, -3, 0, -5, random.Range(0.2, 0.4), White, random.Range(0.8, 1.6));
        }

        private void Crumble(double x, double vx)
        {
            Splinter(x, vx, 3);
            Spawn(Kind.Vapour, x, -1, random.Range(-10, 14), -random.Range(2, 6),
                random.Range(0.4, 0.7), colors[6], random.Range(1.2, 2));
        }

        private void AddFragment(double x, double y, double vx, double vy, double gravity, double bounce,
            double life, double spin, double minSize, double maxSize, int minColor, bool chunk = false)
        {
            fragments.Add(new Fragment
            {
                X = x, Y = y, Vx = vx, Vy = vy, GravityScale = gravity, Bounce = bounce,
                Life = life, Turn = random.Range(0, Tau), Spin = random.Range(-spin, spin),
                Size = random.Range(minSize, maxSize), Ink = colors[(int)random.Range(minColor, 8)], Chunk = chunk
            });
        }

        protected override void AfterParticles()
        {
            // A landing emits fresh shards after the shard step. They start moving on the next tick.
            double remaining = Max(0.001, 2.8 - 0.05 - time);
            if (full) AdvanceFragments();
            AdvancePanes(remaining);
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
            if (!full) return;
            for (int i = 0; i < particles.Count; i++)
            {
                var q = particles[i];
                if (q.Life <= remaining) continue;
                q.Life = remaining;
                particles[i] = q;
            }
            for (int i = 0; i < fragments.Count; i++)
            {
                var b = fragments[i];
                if (b.Life <= remaining) continue;
                b.Life = remaining;
                fragments[i] = b;
            }
        }

        private void AdvanceFragments()
        {
            for (int i = fragments.Count - 1; i >= 0; i--)
            {
                var b = fragments[i];
                b.Life -= Step;
                if (b.Life <= 0) { fragments.RemoveAt(i); continue; }
                if (!b.Rest)
                {
                    b.Vy += Gravity * b.GravityScale * Step;
                    b.Vx -= b.Vx * 0.6 * Step;
                    b.Vy -= b.Vy * 0.6 * Step;
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Turn += b.Spin * Step;
                    if (b.Y >= 0 && b.Vy > 0)
                    {
                        b.Y = -0.01;
                        if (b.Vy > 70)
                        {
                            b.Vy *= -b.Bounce;
                            b.Vx *= 0.7;
                            b.Spin *= 0.6;
                        }
                        else b.Rest = true;
                    }
                }
                fragments[i] = b;
            }
        }

        private void DrawFragments()
        {
            foreach (var b in fragments)
            {
                double alpha = Min(1, b.Life / 0.4), ca = Cos(b.Turn), sa = Sin(b.Turn);
                if (!b.Chunk)
                {
                    double half = b.Size / 2;
                    for (double d = -half; d <= half; d += 0.5)
                        painter.Dot(b.X + ca * d, b.Y + sa * d, d > half - 0.6 ? White : b.Ink, alpha);
                    continue;
                }
                int x = Round(b.X), y = Round(b.Y), radius = (int)Ceiling(b.Size) + 1;
                for (int py = -radius; py <= radius; py++)
                for (int px = -radius; px <= radius; px++)
                {
                    double u = (px + 0.5) * ca + (py + 0.5) * sa, v = -(px + 0.5) * sa + (py + 0.5) * ca;
                    double d = Abs(u) / b.Size + Abs(v) / (b.Size * 0.62);
                    if (d > 1.3) continue;
                    painter.Dot(x + px, y + py, colors[d > 1 ? 1 : v < 0 ? (u < 0 ? 7 : 6) : u < 0 ? 4 : 3], alpha);
                }
            }
        }
    }
}
