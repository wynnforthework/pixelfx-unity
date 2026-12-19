using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/poof.js. Top-lit puffs adapted from
    // Sprite Fusion explosion, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class PoofEffect : ExplosionParticles
    {
        internal const int Width = 112, Height = 92, OriginX = 56, OriginY = 80;
        internal const float Duration = 1.6f;
        private const int CenterY = -17;
        private const int RingCount = 9, CoreCount = 5, FringeCount = 7;

        private struct Puff
        {
            internal double X, Y, Vx, Vy, StartRadius, EndRadius, Life, MaxLife, Delay, Radius;
        }

        private readonly Puff[] puffs = new Puff[RingCount + CoreCount + FringeCount];
        private readonly (double X, double Y, double Length, double Delay)[] lines;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelPainter center;
        private readonly uint[] colors, stars;
        private readonly bool full;
        private int count;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PoofEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))),
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private PoofEffect(PixelFxTimeline timeline, uint[] colors, uint[] stars)
            : base(timeline.Settings.seed, default, 0, (White, stars[1], stars[0], colors[2]))
        {
            this.colors = colors;
            this.stars = stars;
            full = timeline.Quality == PixelFxQuality.Full;
            if (full) lines = new (double, double, double, double)[12];
            painter.LightStrength = timeline.Settings.glow;
            center = painter.Offset(0, CenterY);
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            count = 0;
            for (int i = 0; i < RingCount; i++)
            {
                double angle = i / (double)RingCount * Tau + random.Range(-0.2, 0.2);
                double speed = random.Range(95, 140), radius = random.Range(5, 7);
                AddPuff(angle, 3, speed, 0.8, 12, radius * 0.5, radius, random.Range(0.7, 1.05), random.Range(0, 0.03));
            }
            for (int i = 0; i < CoreCount; i++)
                AddPuff(random.Range(0, Tau), 2, random.Range(20, 60), 1, 16, 4, random.Range(6.5, 8.5),
                    random.Range(0.85, 1.2), random.Range(0.02, 0.06));

            // The main cloud uses the same random draws at both quality levels.
            if (!full) return;
            for (int i = 0; i < FringeCount; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(170, 240), radius = random.Range(2.2, 3.6);
                AddPuff(angle, 4, speed, 0.75, 10, radius * 0.6, radius, random.Range(0.32, 0.5), random.Range(0.01, 0.04));
            }
            for (int i = 0; i < lines.Length; i++)
            {
                double angle = i / (double)lines.Length * Tau + random.Range(-0.12, 0.12) + 0.13;
                double y = Sin(angle), length = Min(random.Range(24, 34), y > 0.1 ? (-2 - CenterY) / y : 99);
                lines[i] = (Cos(angle), y, length, random.Range(0, 0.04));
            }
            for (int i = 0; i < 7; i++)
            {
                double angle = random.Range(-PI, 0.3), speed = random.Range(70, 125);
                double life = random.Range(0.55, 0.95);
                int pick = (int)random.Range(0, 4);
                Spawn(Kind.Star, Cos(angle) * 6, CenterY + Sin(angle) * 6, Cos(angle) * speed, Sin(angle) * speed - 30,
                    life, stars[pick == 0 ? 2 : pick == 3 ? 0 : 1], random.Range(1.3, 2.4), random.Range(0.02, 0.1));
            }
            for (int i = 0; i < 10; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(40, 110);
                Spawn(Kind.Star, Cos(angle) * 5, CenterY + Sin(angle) * 5, Cos(angle) * speed, Sin(angle) * speed - 20,
                    random.Range(0.3, 0.6), Chance(0.5) ? White : stars[1], 0.6, random.Range(0, 0.08));
            }
            for (int i = 0; i < 6; i++)
            {
                int side = Side();
                Spawn(Kind.Dust, side * random.Range(1, 6), -1, side * random.Range(25, 70), -random.Range(2, 10),
                    random.Range(0.4, 0.7), colors[2], random.Range(1.6, 3), random.Range(0.02, 0.08));
            }
        }

        private void AddPuff(double angle, double distance, double speed, double verticalScale, double lift,
            double start, double end, double life, double delay)
        {
            double x = Cos(angle), y = Sin(angle);
            puffs[count++] = new Puff
            {
                X = x * distance, Y = CenterY + y * distance, Vx = x * speed, Vy = y * speed * verticalScale - lift,
                StartRadius = start, EndRadius = end, MaxLife = life, Life = life, Delay = delay
            };
        }

        protected override void Emit()
        {
            for (int i = count - 1; i >= 0; i--)
            {
                ref Puff puff = ref puffs[i];
                if (puff.Delay > 0)
                {
                    puff.Delay -= Step;
                    continue;
                }
                puff.Life -= Step;
                if (puff.Life <= 0)
                {
                    if (full && puff.EndRadius > 4) Spawn(Kind.Star, puff.X, puff.Y, 0, -8, 0.22, White, 0.6);
                    // Preserve drawing order when two translucent puffs overlap.
                    count--;
                    Array.Copy(puffs, i + 1, puffs, i, count - i);
                    continue;
                }
                puff.Vx -= puff.Vx * 7 * Step;
                puff.Vy -= puff.Vy * 7 * Step + 30 * Step;
                puff.X += puff.Vx * Step;
                puff.Radius = Radius(puff);
                puff.Y = Min(puff.Y + puff.Vy * Step, -puff.Radius * 0.7);
            }
        }

        private static double Radius(in Puff puff)
        {
            double age = puff.MaxLife - puff.Life;
            // Overshoot on expansion (outBack, 2) and pull in sharply at the end (inBack, 1.4).
            double t = Min(1, age / 0.22) - 1;
            double grow = puff.StartRadius + (puff.EndRadius - puff.StartRadius) * (1 + 3 * Pow(t, 3) + 2 * t * t);
            double breathe = 1 + 0.06 * Sin(age * 14 + puff.EndRadius);
            double shrink = Max(0, (age / puff.MaxLife - 0.62) / 0.38);
            return grow * breathe * (1 - (2.4 * shrink * shrink * shrink - 1.4 * shrink * shrink));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double t = Min(1, Max(0, (time - 0.1) / 0.8));
                if (t < 1) painter.Glow(0, -1, 26, colors[4], 0.25 * (1 - t * t * (3 - 2 * t)));
                if (full) DrawDust();
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawCloud();
                DrawPop();
                if (full)
                {
                    DrawLines();
                    DrawParticles(painter, false);
                }
                DrawLight(46, colors[4], 0.4);
                DrawLight(22, White, 0.1);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawDust()
        {
            foreach (var particle in particles)
            {
                if (particle.Kind != Kind.Dust || particle.Delay > 0) continue;
                double k = particle.Life / particle.MaxLife;
                // The reciprocal form of k^1.3 preserves the JS blend rounding where dust overlaps on Mono.
                double alpha = (1 / Pow(k, -1.3)) * 0.7;
                painter.SoftDisc(particle.X, particle.Y, particle.Size * (0.6 + (1 - k) * 0.9), particle.Color, alpha, 0);
            }
        }

        private void DrawCloud()
        {
            // Shade the entire cloud before filling the bodies and adding the lit caps.
            for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i < count; i++)
            {
                ref readonly Puff puff = ref puffs[i];
                double r = puff.Radius;
                if (r < 0.6) continue;
                double age = puff.MaxLife - puff.Life, alpha = Min(1, age * 20);
                double x = puff.X, y = puff.Y, height = (y - CenterY + 6) / 14;
                bool lit = age < 0.12, low = height > 0.4;
                if (layer == 0)
                    painter.SoftDisc(x + r * 0.16, y + r * 0.2, r, colors[lit ? 3 : low ? 1 : 2], 0.8 * alpha, 0);
                else if (layer == 1)
                    painter.SoftDisc(x - r * 0.06, y - r * 0.08, r * 0.86, colors[lit ? 4 : low ? 2 : 3], 0.88 * alpha, 0);
                else if (!low || lit)
                {
                    painter.SoftDisc(x - r * 0.28, y - r * 0.34, r * 0.42, lit || height < -0.3 ? White : colors[4], 0.85 * alpha, 0);
                    if (age < 0.25)
                        painter.SoftDisc(x - r * 0.3, y - r * 0.38, r * 0.2, White, 0.9 * alpha * (1 - age / 0.25), 0);
                }
            }
        }

        private void DrawPop()
        {
            if (time < 0.07)
            {
                double k = time / 0.07;
                painter.Circle(0, CenterY, 9 + 3 * k, colors[4]);
                painter.Circle(0, CenterY, 7 + 3 * k, White);
                ExplosionDrawing.Flare(painter, 0, CenterY, 20 * (1 - k * 0.5), 1 - k, colors[4], colors[3]);
            }
            double u = (time - 0.03) / 0.2;
            if (u > 0 && u < 1)
                ExplosionDrawing.Ring(center, 8 + 18 * (1 - Pow(1 - u, 3)), Max(1, 2.5 * (1 - u)),
                    u < 0.3 ? White : colors[4], 1.1 - u);
        }

        private void DrawLines()
        {
            foreach (var line in lines)
            {
                double u = (time - line.Delay) / 0.2;
                if (u <= 0 || u >= 1) continue;
                double head = 8 + (line.Length - 8) * (u >= 0.6 ? 1 : 1 - Pow(2, -10 * (u / 0.6)));
                double tail = 8 + (line.Length - 8) * (u * u * u);
                double x0 = line.X * tail, y0 = CenterY + line.Y * tail;
                double x1 = line.X * head, y1 = CenterY + line.Y * head;
                painter.Line(x0, y0, x1, y1, colors[4], static (v, color) => (v > 0.6 ? White : color, 1.0));
                painter.GlowLine(x0, y0, x1, y1, 3, colors[4], 0.25);
            }
        }

        private void DrawLight(double radius, uint color, double lifetime)
        {
            double k = 1 - time / lifetime;
            if (k > 0) painter.Glow(0, CenterY, radius * (0.55 + 0.45 * k), color, 0.8 * k * k);
        }
    }
}
