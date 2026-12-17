using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-spikes.js and core/sim.js Bits and Lights.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceSpikesEffect
    {
        private struct Fragment
        {
            internal double X, Y, Vx, Vy, GravityScale, Drag, Bounce, Life, Turn, Spin, Size;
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

        protected override void Emit()
        {
            if (time - Step <= Start && time > Start)
            {
                if (full)
                    for (int i = 0; i < 4; i++)
                        Spawn(Kind.Vapour, random.Range(0, 6), -random.Range(0, 3), random.Range(10, 60),
                            -random.Range(2, 12), random.Range(0.4, 0.7), colors[6], random.Range(2, 3.2));
                AddLight(4, -4, 26, colors[5], 0.6, 0.25);
            }
            if (full && time > Start && time < Start + Run) SprayFront(Front);
            while (nextCluster < count && time >= clusters[nextCluster].Arrival)
            {
                Erupt(clusters[nextCluster], nextCluster == crest);
                nextCluster++;
            }

            if (full && time > Start + Run && time < Tremble && Chance(0.09))
            {
                var c = clusters[(int)random.Range(0, count)];
                var b = blades[c.First + (int)random.Range(0, c.Count)];
                double g = Growth(time - c.Arrival - b.Delay), u = random.Range(0.3, 0.95);
                Spawn(Kind.Star, b.X + b.Lean * g * u, -b.Height * g * u, 0, -3, random.Range(0.25, 0.5),
                    Chance(0.6) ? White : colors[6], random.Range(0.6, 2));
            }
            if (full && !trembled && time >= Tremble)
            {
                trembled = true;
                for (int i = 0; i < count; i++)
                {
                    var b = blades[clusters[i].First + 1];
                    for (int j = 0; j < 2; j++)
                        AddFragment(b.X + random.Range(-4, 4), -random.Range(4, b.Height * 0.8), random.Range(-20, 20),
                            -random.Range(0, 30), 0.8, 0.5, 0.3, random.Range(0.3, 0.6), 18, 1, 1.8, 5);
                }
            }
            if (!broke && time >= Shatter)
            {
                broke = true;
                for (int i = 0; i < count; i++)
                {
                    var c = clusters[i];
                    for (int j = 0; j < c.Count; j++) BreakBlade(blades[c.First + j]);
                    var main = blades[c.First + 1];
                    if (full) ShatterDust(main);
                    AddLight(c.X, -main.Height * 0.5, 22 + main.Height, White, 0.45, 0.12);
                }
                for (int i = 0; i < 5; i++) AddLight(reach * (i + 0.5) / 5, -18, 40, colors[4], 0.4, 0.5);
            }
            if (full && broke && time < Shatter + 0.8 && Chance(0.1) && fragments.Count > 0)
            {
                var b = fragments[(int)random.Range(0, fragments.Count)];
                Spawn(Kind.Star, b.X, b.Y - 1, 0, -3, random.Range(0.2, 0.4),
                    Chance(0.5) ? White : colors[6], random.Range(0.6, 1.5));
            }
        }

        private void SprayFront(double x)
        {
            if (x >= reach - 1) return;
            if (Chance(0.5))
                Spawn(Kind.Streak, x - random.Range(4, 12), -random.Range(1, 3), random.Range(40, 80),
                    -random.Range(0, 6), random.Range(0.08, 0.14), Chance(0.5) ? colors[6] : White);
            if (Chance(0.3))
                Spawn(Kind.Flake, x, -1, random.Range(10, 50), -random.Range(20, 70), random.Range(0.5, 0.9),
                    Chance(0.5) ? White : colors[6], random.Range(0.5, 1.2));
            if (Chance(0.12))
                Spawn(Kind.Vapour, x, -random.Range(0, 3), random.Range(20, 60), -random.Range(2, 10),
                    random.Range(0.4, 0.7), colors[6], random.Range(1.6, 2.8));
        }

        private void Erupt(Cluster c, bool big)
        {
            var main = blades[c.First + 1];
            double h = main.Height;
            AddLight(c.X, -h * 0.4, 16 + h * 0.6, colors[5], 0.5, 0.18);
            if (big) AddLight(c.X, -h * 0.5, 54, White, 0.5, 0.14);
            if (!full) return;

            for (int i = 0; i < 3 + Round(h / 8); i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1), speed = random.Range(60, 190) * (0.45 + h / 44);
                AddFragment(c.X + random.Range(-3, 3), -1, Cos(a) * speed + 25, Sin(a) * speed,
                    0.8, 0.6, 0.3, random.Range(0.6, 1.1), 18, 1.2, 3, 5);
            }
            Spawn(Kind.Vapour, c.X, -1, random.Range(-10, 40), -random.Range(2, 10),
                random.Range(0.5, 0.9), colors[6], random.Range(2.2, 3.4) * (0.6 + h / 60));
            for (int i = 0; i < 2; i++)
                Spawn(Kind.Flake, c.X + random.Range(-4, 4), -random.Range(2, h * 0.5),
                    random.Range(-20, 40), -random.Range(20, 60), random.Range(0.6, 1.1),
                    Chance(0.5) ? White : colors[6], random.Range(0.5, 1.3));
            if (h > 16)
                Spawn(Kind.Star, c.X + main.Lean, -h * 0.96, 0, -4, random.Range(0.3, 0.5),
                    White, random.Range(1.4, 2.6), 0.08);
            if (big)
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Vapour, c.X + random.Range(-6, 6), -random.Range(0, 4), random.Range(-40, 60),
                        -random.Range(4, 16), random.Range(0.6, 1), colors[6], random.Range(3, 4.5));
        }

        private void ShatterDust(Blade main)
        {
            double x = main.X, h = main.Height;
            for (int i = 0; i < 2; i++)
                Spawn(Kind.Vapour, x + random.Range(-6, 6), -random.Range(1, 8), random.Range(-30, 50),
                    -random.Range(4, 18), random.Range(0.6, 1.1), colors[6], random.Range(2.4, 4) * (0.7 + h / 60));
            if (Chance(0.7))
                Spawn(Kind.Star, x + random.Range(-6, 6), -random.Range(4, h), random.Range(-10, 10),
                    -random.Range(6, 20), random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2.2));
            for (int i = 0; i < 2; i++)
                Spawn(Kind.Flake, x + random.Range(-6, 6), -random.Range(4, h), random.Range(-30, 60),
                    -random.Range(30, 90), random.Range(0.9, 1.5), Chance(0.6) ? White : colors[6], random.Range(0.5, 1.5));
        }

        private void Scatter(double x, double dx, double dy, double h)
        {
            for (int i = 0; i < 2 + h / 7; i++)
            {
                double u = random.Range(0, 1);
                bool chunk = Chance(0.15);
                AddFragment(x + dx * u + random.Range(-1.5, 1.5), dy * u, random.Range(-60, 90),
                    -random.Range(60, 230), 0.9, 0.6, 0.3, random.Range(0.7, 1.3), 20, 1.2, 3.2, 4, chunk);
            }
        }

        private void Splinter(double x, double vx)
        {
            for (int i = 0; i < 3; i++)
                AddFragment(x + random.Range(-2, 2), -1, vx * 0.5 + random.Range(-45, 45), -random.Range(30, 100),
                    0.8, 0.6, 0.35, random.Range(0.4, 0.75), 18, 1.2, 2.4, 4);
        }

        private void Land(double x, double vx)
        {
            Spawn(Kind.Vapour, x, -1, random.Range(-20, 20), -random.Range(2, 8),
                random.Range(0.4, 0.7), colors[6], random.Range(1.4, 2.4));
            Splinter(x, vx);
            if (Chance(0.3)) Spawn(Kind.Star, x, -2, 0, -5, random.Range(0.2, 0.4), White, random.Range(0.8, 1.6));
        }

        private void Crumble(double x)
        {
            Splinter(x, 0);
            Spawn(Kind.Vapour, x, -1, random.Range(-12, 12), -random.Range(2, 8),
                random.Range(0.4, 0.7), colors[6], random.Range(1.4, 2.2));
        }

        private void AddFragment(double x, double y, double vx, double vy, double gravity, double drag, double bounce,
            double life, double spin, double minSize, double maxSize, int minColor, bool chunk = false)
        {
            fragments.Add(new Fragment
            {
                X = x, Y = y, Vx = vx, Vy = vy, GravityScale = gravity, Drag = drag, Bounce = bounce,
                Life = life, Turn = random.Range(0, Tau), Spin = random.Range(-spin, spin),
                Size = random.Range(minSize, maxSize), Ink = colors[(int)random.Range(minColor, 8)], Chunk = chunk
            });
        }

        protected override void AfterParticles()
        {
            // A landing emits fresh shards after the shard step. They start moving on the next tick.
            double remaining = Max(0.001, Duration - 0.05 - time);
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
                    b.Vx -= b.Vx * b.Drag * Step;
                    b.Vy -= b.Vy * b.Drag * Step;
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
