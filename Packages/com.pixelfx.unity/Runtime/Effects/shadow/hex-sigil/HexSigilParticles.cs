using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/hex-sigil.js, shadow/_lib.js and core/sim.js. See NOTICE.txt.
    internal sealed partial class HexSigilEffect
    {
        private struct Fragment
        {
            internal Rock Body;
            internal double Weight;
            internal uint Color;
        }

        private readonly List<Fragment> fragments = new List<Fragment>(220);
        private readonly List<Particle> embers = new List<Particle>(32);
        private readonly List<Particle> puffs = new List<Particle>(15);

        private void EmitPenParticles()
        {
            if (time > Start && time < Path.End)
            {
                var q = Path.Points[pen];
                if (Chance(Step * 70))
                    Spawn(Kind.Spark, q.X, q.Y, random.Range(-70, 70), random.Range(-100, 20), random.Range(0.12, 0.35));
                if (Chance(Step * 10))
                    Ember(q.X, q.Y, random.Range(-12, 12), random.Range(5, 25), random.Range(0.5, 0.9));
            }
            if (time > 0.2 && time < Flare - 0.05 && Chance(Step * (8 + 14 * Smooth(0.2, Flare, time))))
            {
                double a = random.Range(0, Tau), distance = random.Range(40, 60), life = random.Range(0.22, 0.32);
                double v = distance * 3 / (Exp(3 * life) - 1);
                Spawn(Kind.Streak, Cos(a) * distance, CenterY + Sin(a) * distance,
                    -Cos(a) * v, -Sin(a) * v, life, Chance(0.5) ? colors[7] : colors[6]);
            }
        }

        private void BreakStrokes()
        {
            // Follow the pen tangent so the pieces briefly preserve the shape of the sigil.
            for (int i = 0; i < Path.Points.Length - 1; i += 7)
            {
                var q = Path.Points[i];
                var next = Path.Points[i + 1];
                double vx = random.Range(-8, 8), vy = random.Range(-12, 6), weight = random.Range(0.22, 0.45);
                var body = new Rock
                {
                    X = q.X, Y = q.Y, Vx = vx, Vy = vy, Angle = Atan2(next.Y - q.Y, next.X - q.X),
                    Life = random.Range(0.8, 1.2), Spin = random.Range(-3, 3), Size = random.Range(2.5, 3.5)
                };
                int pick = (int)random.Range(0, 4);
                fragments.Add(new Fragment { Body = body, Weight = weight, Color = colors[pick == 0 ? 7 : pick == 3 ? 5 : 6] });
                if (i % 27 == 0)
                    Ember(q.X, q.Y, random.Range(-10, 10), -random.Range(10, 40), random.Range(0.6, 1.1));
            }
            foreach (var glyph in glyphs)
                Puff(glyph.X, glyph.Y, random.Range(-6, 6), -random.Range(8, 18), random.Range(0.7, 1.1), random.Range(3, 5));
            for (int i = 0; i < 8; i++)
                Puff(random.Range(-20, 20), CenterY + random.Range(-20, 20), random.Range(-8, 8),
                    -random.Range(6, 16), random.Range(0.8, 1.2), random.Range(3, 6), random.Range(0, 0.15));
        }

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < fragments.Count; i++)
            {
                var f = fragments[i];
                if (f.Body.Life <= 0) continue;
                // AdvanceRock adds full gravity, so compensate for the weight of this fragment.
                if (!f.Body.Rest) f.Body.Vy -= Gravity * (1 - f.Weight) * Step;
                AdvanceRock(ref f.Body, 0.6, 0.25);
                fragments[i] = f;
            }
        }

        private void DrawDebris()
        {
            foreach (var f in fragments)
            {
                var b = f.Body;
                if (b.Life <= 0) continue;
                double fade = Min(1, b.Life / 0.4), c = Cos(b.Angle), s = Sin(b.Angle);
                for (double d = -b.Size / 2; d <= b.Size / 2; d += 0.5)
                    painter.Dot(b.X + c * d, b.Y + s * d, d > b.Size / 2 - 0.6 ? White : f.Color, fade);
            }
            DrawParticles(painter);
            foreach (var q in embers)
            {
                double k = q.Life / q.MaxLife;
                if (k < 0.25 && Sin(time * 40 + q.Seed) < 0) continue;
                uint ink = colors[k > 0.6 ? 7 : k > 0.3 ? 6 : 5];
                painter.Dot(q.X, q.Y, ink);
                painter.Glow(q.X, q.Y, 4, ink, 0.35 * k);
            }
        }

        private void Ember(double x, double y, double vx, double vy, double life)
        {
            embers.Add(new Particle
            {
                Kind = Kind.Ember, X = x, Y = y, Vx = vx, Vy = vy,
                Life = life, MaxLife = life, Seed = random.Range(0, 100)
            });
        }

        private void AdvanceEmbers()
        {
            for (int i = embers.Count - 1; i >= 0; i--)
            {
                var q = embers[i];
                if ((q.Life -= Step) <= 0)
                {
                    embers.RemoveAt(i);
                    continue;
                }
                q.Vy += (-30 + Sin(time * 3 + q.Seed) * 20) * Step;
                q.Vx += Cos(time * 2.3 + q.Seed) * 45 * Step;
                q.Vx -= q.Vx * 1.6 * Step;
                q.Vy -= q.Vy * 1.6 * Step;
                q.X += q.Vx * Step;
                q.Y += q.Vy * Step;
                embers[i] = q;
            }
        }

        private void Puff(double x, double y, double vx, double vy, double life, double size, double delay = 0)
        {
            puffs.Add(new Particle
            {
                X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life,
                Size = size, Delay = delay, Seed = random.Range(0, 100)
            });
        }

        protected override void AfterParticles()
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var q = puffs[i];
                if (q.Delay > 0)
                {
                    q.Delay -= Step;
                    puffs[i] = q;
                    continue;
                }
                if ((q.Life -= Step) <= 0)
                {
                    puffs.RemoveAt(i);
                    continue;
                }
                q.Vy -= 18 * Step;
                q.Vx += Sin(time * 1.3 + q.Seed) * 8 * Step;
                q.Vx -= q.Vx * 1.6 * Step;
                q.Vy -= q.Vy * 1.3 * Step;
                q.X += q.Vx * Step;
                q.Y += q.Vy * Step;
                if (q.Y > -q.Size * 0.6)
                {
                    q.Y = -q.Size * 0.6;
                    q.Vy = Min(0, q.Vy);
                    q.Vx *= 1 - 2 * Step;
                }
                puffs[i] = q;
            }
            AdvanceEmbers();
        }

        private void DrawSoot()
        {
            const double light = 0.3;
            var p = painter;
            uint fresh = Mix(colors[3], colors[2], 0.5), old = Mix(colors[2], colors[1], 0.5);
            uint cap = Mix(colors[4], colors[2], 0.5);
            foreach (var q in puffs)
            {
                if (q.Delay > 0) continue;
                double k = q.Life / q.MaxLife, age = 1 - k;
                double r = q.Size * (0.65 + Min(1, age * 2.5) * 0.45 + age * 0.45);
                double alpha = Min(1, age * 10) * Min(1, k * 2.2) * 0.72;
                SmokeBody(p, q.X, q.Y + r * 0.06, r, Mix(fresh, old, age), alpha);
                p.SoftDisc(q.X - r * 0.2, q.Y - r * 0.32, r * 0.48, cap,
                        alpha * 0.32 * (1 - age * 0.7) * (1 - light * 2), 0);
                double dx = -q.X, dy = CenterY - q.Y, distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double lit = Min(1, light * Min(1, Max(0, 1.3 - distance / 50))) * alpha;
                if (lit <= 0.02) continue;
                double ux = dx / distance, uy = dy / distance;
                p.SoftDisc(q.X + ux * r * 0.26, q.Y + uy * r * 0.26, r * 0.72, colors[4], lit * 0.55, 0);
                p.SoftDisc(q.X + ux * r * 0.5, q.Y + uy * r * 0.5, r * 0.46, colors[5], lit * 0.5, 0);
                if (r > 3)
                    p.SoftDisc(q.X + ux * r * 0.68, q.Y + uy * r * 0.68, r * 0.24, colors[6], lit * 0.4, 0);
            }
        }

        // Blend the core and rim in one pass to keep the source's alpha rounding.
        private static void SmokeBody(PixelPainter p, double x, double y, double radius, uint color, double alpha)
        {
            double edge = alpha * 0.5, core = 1 - (1 - edge) * (1 - alpha * 0.62);
            int right = (int)Ceiling(x + radius), bottom = (int)Ceiling(y + radius);
            for (int row = (int)Floor(y - radius); row < bottom; row++)
            for (int col = (int)Floor(x - radius); col < right; col++)
            {
                double dx = col + 0.5 - x, dy = row + 0.5 - y, d2 = dx * dx + dy * dy;
                if (d2 <= radius * radius)
                    p.BlendPixel(col, row, color, Sqrt(d2) / radius < 0.72 ? core : edge);
            }
        }
    }
}
