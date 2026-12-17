using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/freeze.js and core/sim.js Bits.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FreezeEffect
    {
        private struct Fragment
        {
            internal double X, Y, Vx, Vy, GravityScale, Drag, Bounce, Life, Turn, Spin, Size;
            internal uint Ink;
            internal bool Drip, Rest;
        }

        private readonly List<Fragment> fragments = new List<Fragment>(320);

        private void ResetDebris()
        {
            fragments.Clear();
            panes.Clear();
            paneVertexCount = 0;
        }

        private void Shard(double x, double y, double vx, double vy, double gravity, double drag, double bounce,
            double life, double spin, double minSize, double maxSize, int minColor)
        {
            fragments.Add(new Fragment
            {
                X = x, Y = y, Vx = vx, Vy = vy, GravityScale = gravity, Drag = drag, Bounce = bounce,
                Life = life, Turn = random.Range(0, Tau), Spin = random.Range(-spin, spin),
                Size = random.Range(minSize, maxSize), Ink = colors[(int)random.Range(minColor, 8)]
            });
        }

        private void Land(double x, double vx)
        {
            for (int i = 0; i < 3; i++)
                Shard(x + random.Range(-2, 2), -1, vx * 0.6 + random.Range(-50, 50), -random.Range(30, 100),
                    0.8, 0.6, 0.35, random.Range(0.4, 0.8), 18, 1.2, 2.4, 5);
            Spawn(Kind.Vapour, x, -1, random.Range(-25, 25), -random.Range(2, 10),
                random.Range(0.4, 0.7), colors[6], random.Range(1.4, 2.4));
            if (Chance(0.4)) Spawn(Kind.Star, x, -2, 0, -6, random.Range(0.2, 0.4), White, random.Range(0.8, 1.6));
        }

        private void BurstDebris()
        {
            foreach (var facet in Facets) BreakFacet(facet);
            if (!full) return;
            for (int i = 0; i < 50; i++)
            {
                int x = 0, y = 0;
                for (int k = 0; k < 12 && FacetAt(x, y) < 0; k++)
                {
                    x = (int)Floor(random.Range(-18, 18));
                    y = (int)Floor(random.Range(-53, 0));
                }
                double dx = x, dy = y + 21, distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double speed = random.Range(50, 130);
                Shard(x, y, dx / distance * speed, dy / distance * speed * 0.7 - random.Range(60, 170),
                    0.85, 0.9, 0.3, random.Range(0.8, 1.4), 22, 1.5, 3.2, 4);
            }
            foreach (var f in feathers)
            {
                if (!Chance(0.5)) continue;
                fragments.Add(new Fragment
                {
                    X = f.X, Y = f.Y, Vx = f.Dx * random.Range(20, 70), Vy = -random.Range(20, 90),
                    GravityScale = 0.8, Drag = 0.8, Bounce = 0.3, Life = random.Range(0.4, 0.8),
                    Turn = random.Range(0, Tau), Spin = random.Range(-20, 20), Size = random.Range(1, 1.8), Ink = White
                });
            }
            for (int i = 0; i < 12; i++)
            {
                int s = Side();
                Spawn(Kind.Vapour, s * random.Range(2, 16), -random.Range(1, 6), s * random.Range(30, 90),
                    -random.Range(4, 16), random.Range(0.6, 1.1), colors[6], random.Range(2.2, 4));
            }
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Vapour, random.Range(-14, 14), -random.Range(8, 40), random.Range(-30, 30),
                    -random.Range(10, 30), random.Range(0.6, 1), colors[6], random.Range(3, 5));
            for (int i = 0; i < 18; i++)
            {
                double angle = random.Range(-PI, 0), speed = random.Range(40, 130);
                Spawn(Kind.Flake, random.Range(-10, 10), -21 + random.Range(-12, 12), Cos(angle) * speed,
                    Sin(angle) * speed, random.Range(1, 1.5), Chance(0.6) ? White : colors[6], random.Range(0.5, 1.6));
            }
            for (int i = 0; i < 7; i++)
                Spawn(Kind.Star, random.Range(-26, 26), -random.Range(6, 52), random.Range(-12, 12),
                    -random.Range(4, 16), random.Range(0.4, 0.8), Chance(0.5) ? White : colors[6], random.Range(1, 2.4));
        }

        private void SettleDebris()
        {
            if (!full || time < Burst) return;
            if (time < Burst + 0.9 && Chance(0.07))
            {
                // Even the empty-list fallback consumes one random pick.
                int index = (int)random.Range(0, Max(1, fragments.Count));
                var b = fragments.Count > 0 ? fragments[index] : new Fragment { Y = -10 };
                Spawn(Kind.Star, b.X, b.Y - 1, 0, -3, random.Range(0.2, 0.4),
                    Chance(0.5) ? White : colors[6], random.Range(0.6, 1.6));
            }
            if (time < Burst + Thaw && Chance(0.12))
            {
                double t = Clamp((time - Burst) / Thaw);
                fragments.Add(new Fragment
                {
                    X = random.Range(-9, 9), Y = -actorHeight + t * t * actorHeight,
                    Vy = 10, GravityScale = 0.5, Life = 0.8, Ink = colors[5], Drip = true
                });
            }
        }

        protected override void AfterParticles()
        {
            // A landing emits fresh shards after the shard step. They start moving on the next tick.
            double remaining = Max(0.001, Duration - 0.05 - time);
            if (full) AdvanceFragments();
            AdvancePanes(remaining);
            AdvanceLights();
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
                        if (b.Drip) b.Life = 0;
                        else if (b.Vy > 70)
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

        private void DrawDebris()
        {
            DrawPanes();
            if (!full) return;
            foreach (var b in fragments)
            {
                double alpha = Min(1, b.Life / 0.4);
                if (b.Drip)
                {
                    painter.Dot(b.X, b.Y, b.Ink, alpha);
                    painter.Dot(b.X, b.Y - 1, b.Ink, alpha * 0.5);
                    continue;
                }
                double ca = Cos(b.Turn), sa = Sin(b.Turn), half = b.Size / 2;
                for (double d = -half; d <= half; d += 0.5)
                    painter.Dot(b.X + ca * d, b.Y + sa * d, d > half - 0.6 ? White : b.Ink, alpha);
            }
        }
    }
}
