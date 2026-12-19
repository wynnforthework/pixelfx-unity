using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/_lib.js, shared by Grasping Hands and Shadow Tendrils. See NOTICE.txt.
    internal abstract class ShadowPoolEffect : ExplosionParticles
    {
        protected readonly PixelPainter painter;
        protected readonly uint[] colors, dim;
        protected readonly bool full;
        protected readonly List<(double X, double Y, double Radius, double Power, double Life, double Max)> lights =
            new List<(double, double, double, double, double, double)>(12);
        protected double accumulator;
        private readonly List<Particle> drops = new List<Particle>(96);
        private readonly List<Particle> puffs = new List<Particle>(16);
        protected readonly List<(double X, double Start, double Life, double Speed)> ripples =
            new List<(double, double, double, double)>(112);
        private readonly List<(double X, double Start, bool Large)> splats = new List<(double, double, bool)>(40);

        protected ShadowPoolEffect(PixelFxTimeline timeline, uint[] palette, PixelPainter painter)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            this.painter = painter;
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = palette;
            dim = new[] { colors[0], colors[0], colors[1], colors[1], colors[3], colors[4], colors[5], colors[6] };
        }

        protected static double Clamp(double x) => Max(0, Min(1, x));
        protected static double Square(double x) => x * x;
        protected static double OutCubic(double x) => 1 - Pow(1 - x, 3);

        protected double PoolWidth(double radius, double open, double shut)
        {
            double closing = Clamp((time - shut) / 0.45);
            return radius * OutCubic(Clamp(time / open)) * (1 - closing * closing * closing);
        }

        protected override void ResetEmission()
        {
            accumulator = 0;
            lights.Clear();
            drops.Clear();
            splats.Clear();
            ripples.Clear();
            puffs.Clear();
        }

        protected void Splash(double x, double y, int count, double power, double speed, double brightness)
        {
            lights.Add((x, y - 7, 30, brightness * power, 0.25, 0.25));
            if (!full) return;
            for (int i = 0; i < count; i++)
                drops.Add(new Particle
                {
                    X = x + random.Range(-2, 2), Y = y - 1,
                    Vx = random.Range(-70, 70) * power, Vy = -random.Range(90, speed) * power,
                    Size = Chance(0.4) ? 2 : 1
                });
            ripples.Add((x, time, 0.7, 1));
        }

        protected void Puff(double x, double y, double vx, double vy, double life, double size)
        {
            puffs.Add(new Particle
            {
                X = x, Y = y, Vx = vx, Vy = vy, Life = life, MaxLife = life, Size = size, Seed = random.Range(0, 100)
            });
        }

        protected void AdvancePool(double radius)
        {
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                light.Life -= Step;
                if (light.Life <= 0) lights.RemoveAt(i);
                else lights[i] = light;
            }
            if (!full) return;
            for (int i = ripples.Count - 1; i >= 0; i--)
                if (time - ripples[i].Start > ripples[i].Life) ripples.RemoveAt(i);
            for (int i = splats.Count - 1; i >= 0; i--)
                if (time - splats[i].Start > 0.6) splats.RemoveAt(i);
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.Vy += Gravity * 0.8 * Step;
                d.Vx -= d.Vx * 0.4 * Step;
                d.X += d.Vx * Step;
                d.Y += d.Vy * Step;
                if (d.Vy <= 0 || d.Y < 0)
                {
                    drops[i] = d;
                    continue;
                }
                if (Abs(d.X) < radius * 0.95) ripples.Add((d.X, time, 0.5, 0.6));
                else splats.Add((d.X, time, d.Size > 1));
                drops.RemoveAt(i);
            }
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                var q = puffs[i];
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
        }

        protected void DrawInk(bool wideSplats = false)
        {
            foreach (var drop in drops)
            {
                painter.Dot(drop.X, drop.Y, colors[1]);
                if (drop.Size > 1.4) painter.Dot(drop.X, drop.Y + (drop.Vy < 0 ? 1 : -1), colors[1]);
                painter.Dot(drop.X, drop.Y - (drop.Size > 1.4 && drop.Vy >= 0 ? 1 : 0), colors[5]);
            }
            foreach (var spot in splats)
            {
                double k = 1 - (time - spot.Start) / 0.6;
                painter.Dot(spot.X, -0.5, colors[1], k * 1.5);
                painter.Dot(spot.X + 1, -0.5, colors[2], k);
                if (wideSplats && spot.Large) painter.Dot(spot.X - 1, -0.5, colors[2], k);
                painter.Dot(spot.X, -1.5, colors[5], k);
            }
        }

        protected void DrawLights()
        {
            foreach (var light in lights)
            {
                double q = light.Life / light.Max;
                painter.Glow(light.X, light.Y, light.Radius * (0.6 + 0.4 * q), colors[5], light.Power * q * q);
            }
        }

        protected void DrawPool(double rx, double k, double outerRadius, double outer, double middle, double inner)
        {
            double ry = rx * 0.17 + 0.6;
            if (rx >= 1)
            {
                int right = (int)Ceiling(rx + 3), bottom = (int)Ceiling(ry + 2);
                for (int row = -bottom; row <= bottom; row++)
                for (int col = -right; col <= right; col++)
                {
                    int index = PoolColor(col + 0.5, row + 0.5, rx, ry);
                    if (index >= 0) painter.Dot(col, row, colors[index]);
                }
            }
            if (k > 0)
            {
                painter.Glow(0, -16, outerRadius, colors[4], outer * k);
                painter.Glow(0, -8, rx * 1.7 + 12, colors[4], middle * k);
                painter.Glow(0, 0, rx * 1.15, colors[5], inner * k);
            }
            if (!full) return;
            DrawSoot(painter, k);
            DrawParticles(painter, true, haze: colors[4]);
        }

        private int PoolColor(double x, double y, double rx, double ry)
        {
            double dx = x / rx, dy = (y - 0.5) / ry, d = Sqrt(dx * dx + dy * dy);
            if (d > 1.18) return -1;
            if (d > 1)
            {
                if (d < 1.09) return dy >= 0 ? 2 : Abs(dx) < 0.55 ? 6 : Abs(dx) < 0.85 ? 5 : 4;
                return y > -0.5 && FireDrawing.Noise(x * 0.7, 9) > 0.15 ? 1 : -1;
            }

            // Project circular ripples onto the slanted pool with a one-pixel rim.
            double ey = (y - 0.5) / 0.17;
            foreach (var ripple in ripples)
            {
                double age = time - ripple.Start, ex = x - ripple.X;
                double distance = Sqrt(ex * ex + ey * ey);
                if (distance == 0) distance = 1;
                double gradient = Sqrt(ex * ex + Square(ey / 0.17)) / distance;
                if (Abs(distance - (age * 46 * ripple.Speed + 1)) < 0.55 * gradient && age < ripple.Life)
                    return age < ripple.Life * 0.5 ? 4 : 3;
            }
            if (dy < -0.55 && dy > -0.85 && FireDrawing.Noise(x * 0.25 + time * 1.3, 4) > 0.2)
                return FireDrawing.Noise(x * 0.6 - time * 2, 6) > 0.55 ? 5 : 2;
            if (dy < -0.35 && d > 0.72) return d > 0.9 ? 3 : 2;
            return d > 0.86 ? 1 : 0;
        }

        private void DrawSoot(PixelPainter p, double light)
        {
            uint fresh = Mix(colors[3], colors[2], 0.55), old = Mix(colors[2], colors[1], 0.5);
            uint cap = Mix(colors[4], colors[2], 0.5);
            foreach (var q in puffs)
            {
                double k = q.Life / q.MaxLife, age = 1 - k;
                double r = q.Size * (0.65 + Min(1, age * 2.5) * 0.45 + age * 0.45);
                double alpha = Min(1, age * 10) * Min(1, k * 2.2) * 0.72;
                SmokeBody(p, q.X, q.Y + r * 0.06, r, Mix(fresh, old, age), alpha);
                if (light < 0.5)
                    p.SoftDisc(q.X - r * 0.2, q.Y - r * 0.32, r * 0.48, cap,
                        alpha * 0.32 * (1 - age * 0.7) * (1 - light * 2), 0);
                if (light <= 0.02) continue;
                double dx = -q.X, dy = 6 - q.Y, distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double lit = Min(1, light * Min(1, Max(0, 1.3 - distance / 70))) * alpha;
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
