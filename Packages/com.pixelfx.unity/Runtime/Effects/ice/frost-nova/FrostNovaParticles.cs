using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/frost-nova.js and core/sim.js Bits. See NOTICE.txt.
    internal sealed partial class FrostNovaEffect
    {
        private struct Fragment
        {
            internal double X, Y, Vx, Vy, Angle, Spin, Size, GravityScale, Life;
            internal uint Color;
            internal bool Drip, Rest;
        }

        private void EmitParticles()
        {
            if (time < Charge - 0.06) Gather();
            if (time <= Charge) return;

            double front = Front;
            if (time < Charge + Spread)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Spawn(Kind.Vapour, side * front + random.Range(-2, 2), -random.Range(0, 5),
                        side * random.Range(15, 75), -random.Range(2, 15), random.Range(0.6, 1),
                        colors[Chance(0.7) ? 6 : 5], random.Range(3, 5.5) * (1 - 0.4 * (front / reach)));
                    if (Chance(0.45))
                        Spawn(Kind.Flake, side * front, -2, side * random.Range(10, 45), -random.Range(30, 85),
                            random.Range(1.1, 1.9), Chance(0.5) ? White : colors[6], random.Range(0.5, 1.2));
                }
            }

            for (int i = 0; i < sites.Length; i++)
            {
                ref Site site = ref sites[i];
                if (site.Sprayed || time < site.Start) continue;
                site.Sprayed = true;
                for (int j = 0; j < 2 + Round(site.Height / 8); j++)
                    Shard(site.X, 0, -PI / 2 + random.Range(-1.3, 1.3),
                        random.Range(60, 200) * (0.5 + site.Height / 40), false);
                Spawn(Kind.Vapour, site.X, -1, random.Range(-30, 30), -random.Range(2, 8),
                    random.Range(0.5, 0.9), colors[6], random.Range(2.5, 4));
                if (site.Height > 10)
                    Spawn(Kind.Star, site.X + random.Range(-3, 3), -random.Range(4, site.Height * 0.8),
                        0, -3, random.Range(0.3, 0.6), colors[6], random.Range(1, 2.4));
            }
            if (time > Charge + 0.2 && time < Hold + 0.2)
            {
                if (Chance(0.5))
                {
                    var site = sites[(int)random.Range(0, sites.Length)];
                    if (site.Sprayed)
                        Spawn(Kind.Star, site.X + random.Range(-3, 3), -random.Range(2, site.Height * 0.9),
                            0, -3, random.Range(0.3, 0.6), Chance(0.6) ? colors[6] : White, random.Range(0.6, 2.2));
                }
                if (time < Hold - 0.3 && Chance(0.16))
                    Spawn(Kind.Flake, random.Range(-1, 1) * front, -random.Range(40, 90), random.Range(-5, 5),
                        random.Range(3, 10), random.Range(1.1, 1.5), Chance(0.5) ? White : colors[6], random.Range(0.5, 1.4));
            }
            if (time <= Hold || time >= Hold + Melt) return;
            if (Chance(0.5))
            {
                var site = sites[(int)random.Range(0, sites.Length)];
                fragments.Add(new Fragment
                {
                    X = site.X + random.Range(-3, 3), Y = -random.Range(3, site.Height * 0.6 * (1 - Sink)),
                    Drip = true, Vy = 10, GravityScale = 0.6, Life = 1, Color = colors[5]
                });
            }
            if (Chance(0.25))
                Spawn(Kind.Vapour, random.Range(-1, 1) * reach * 0.8, -random.Range(0, 3), random.Range(-10, 10),
                    -random.Range(6, 16), random.Range(0.6, 1), colors[5], random.Range(3, 5));
        }

        private void Gather()
        {
            if (Chance(0.9))
            {
                double a = random.Range(0, Tau), d = random.Range(26, 58), life = random.Range(0.2, 0.3);
                double speed = d * 3 / (Exp(3 * life) - 1);
                double x = Cos(a) * d, y = Min(CoreY + Sin(a) * d * 0.8, -2);
                double length = Sqrt(x * x + (y - CoreY) * (y - CoreY));
                Spawn(Kind.Streak, x, y, -x / length * speed, (CoreY - y) / length * speed, life, colors[Chance(0.5) ? 6 : 5]);
            }
            if (Chance(0.14))
            {
                int side = Side();
                Spawn(Kind.Vapour, side * random.Range(28, 60), -random.Range(0, 2), -side * random.Range(35, 70),
                    -random.Range(0, 3), random.Range(0.35, 0.5), colors[6], random.Range(2, 3));
            }
        }

        private void Burst()
        {
            for (int i = 0; i < 22; i++)
                Shard(0, CoreY, random.Range(-PI, 0.25), random.Range(110, 280), true);
            for (int i = 0; i < 14; i++)
            {
                double a = random.Range(-PI, 0), speed = random.Range(40, 160);
                Spawn(Kind.Flake, 0, CoreY, Cos(a) * speed, Sin(a) * speed, random.Range(1.2, 1.8),
                    Chance(0.6) ? White : colors[6], random.Range(0.5, 1.6));
            }
        }

        private void Shard(double x, double y, double angle, double speed, bool burst)
        {
            double spin = burst ? 20 : 18;
            fragments.Add(new Fragment
            {
                X = x + random.Range(-3, 3), Y = y, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                GravityScale = burst ? 0.7 : 0.8, Life = random.Range(0.9, burst ? 1.5 : 1.6),
                Angle = random.Range(0, Tau), Spin = random.Range(-spin, spin), Size = random.Range(1.5, burst ? 3.5 : 3),
                Color = colors[7 - (int)random.Range(0, 3)]
            });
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
                    if (!b.Drip)
                    {
                        b.Vx -= b.Vx * 0.6 * Step;
                        b.Vy -= b.Vy * 0.6 * Step;
                    }
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Angle += b.Spin * Step;
                    if (b.Y >= 0 && b.Vy > 0)
                    {
                        if (b.Drip) { fragments.RemoveAt(i); continue; }
                        b.Y = -0.01;
                        if (b.Vy > 70)
                        {
                            b.Vy *= -0.3;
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
                double alpha = Min(1, b.Life / 0.4);
                if (b.Drip)
                {
                    painter.Dot(b.X, b.Y, b.Color, alpha);
                    painter.Dot(b.X, b.Y - 1, b.Color, alpha * 0.5);
                    continue;
                }
                double x = Cos(b.Angle), y = Sin(b.Angle), half = b.Size / 2;
                for (double d = -half; d <= half; d += 0.5)
                    painter.Dot(b.X + x * d, b.Y + y * d, d > half - 0.6 ? White : b.Color, alpha);
            }
        }
    }
}
