using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/ball-lightning.js. Orb, wake and ground zap
    // adapted from Sprite Fusion energy, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BallLightningEffect
    {
        internal const int Width = 136, Height = 104, OriginX = 68, OriginY = 92;
        internal const float Duration = 4;
        private const int Fps = 30, Zap = 62;
        private const double Tau = 2 * PI;
        private static readonly double[] Power = { 1, 0.6, 0.9, 0.4 };
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly int seed;
        private readonly uint[] colors, sparks;
        private readonly double groundX;

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xff, 0xff, 255), new Color32(0xc8, 0xf8, 0xff, 255),
            new Color32(0x7f, 0xf3, 0xff, 255), new Color32(0x1a, 0xb8, 0xe6, 255)
        };

        private BallLightningEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            groundX = Position(Zap / (double)Fps).X + new PixelFxRandom(seed, 3).Range(-10, 10);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new BallLightningEffect(timeline).Render;

        // Match the accumulated upstream clock even when seeking directly to the zap.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)Duration * Fps];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / Fps;
            return times;
        }

        private static (double X, double Y) Position(double time)
        {
            double a = time / Duration * Tau;
            return (38 * Sin(a) + 9 * Sin(2 * a + 1), -42 + 13 * Sin(2 * a + 0.4) + 6 * Sin(3 * a + 0.5));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            int frame = (int)Round(sample * Fps) % FrameTimes.Length;
            double time = FrameTimes[frame];
            var random = new PixelFxRandom(seed, 1, frame);
            var (x, y) = Position(time);
            painter.Clear();
            painter.Glow(x, -2, 30, colors[3], 0.12 + 0.3 * Clamp((y + 60) / 40, 0, 1));
            DrawWake(time, frame);
            if (sparks != null) DrawMotes(time, frame);
            double radius = 5.2 + 0.6 * Sin(time * 9) + 0.4 * random.Range(-1, 1);
            DrawOrb(ref random, time, x, y, radius);
            DrawDischarge(frame, x, y + radius);
            if (sparks != null) DrawSparks(time);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawWake(double time, int frame)
        {
            for (int i = 14; i >= 1; i--)
            {
                double u = i / 14.0, radius = 3 * (1 - u) + 0.3;
                if (u > 0.6 && (i + frame) % 2 != 0) continue;
                var (x, y) = Position(time - i * 0.034);
                painter.Circle(x, y, radius + 0.8, u < 0.35 ? colors[3] : colors[2]);
                painter.Circle(x, y, radius, u < 0.35 ? colors[6] : u < 0.7 ? colors[5] : colors[4]);
                painter.Glow(x, y, 7 * (1 - u) + 3, colors[4], 0.25 * (1 - u));
            }
        }

        private void DrawMotes(double time, int frame)
        {
            int stream = unchecked(seed + 5);
            for (int i = 0; i < 40; i++)
            {
                var timing = new PixelFxRandom(stream, i, 911);
                double age = ((time - timing.Range(0, Duration)) % Duration + Duration) % Duration;
                double life = timing.Range(0.5, 1);
                if (age >= life) continue;
                var (x, y) = Position(time - age);
                var random = new PixelFxRandom(stream, i);
                double k = 1 - age / life, angle = random.Range(0, Tau), speed = random.Range(4, 14);
                x += Cos(angle) * speed * age + random.Range(-3, 3);
                y += Sin(angle) * speed * age + 6 * age + random.Range(-3, 3);
                if (k > 0.25 || frame % 2 != 0)
                    painter.Dot(x, y, k > 0.6 ? colors[6] : k > 0.3 ? colors[4] : colors[3]);
                painter.Glow(x, y, 3, colors[4], 0.3 * k);
            }
        }

        private void DrawOrb(ref PixelFxRandom random, double time, double x, double y, double radius)
        {
            painter.Circle(x, y, radius + 1.3, colors[2]);
            painter.Circle(x, y, radius, colors[4]);
            painter.Circle(x - 0.4, y - 0.4, radius * 0.72, colors[5]);
            for (int i = 0; i < 3; i++)
            {
                double a = time * (5 + i * 2.3) + i * 2.1, d = radius * 0.6;
                painter.Circle(x + Cos(a) * d, y + Sin(a) * d * 0.8, 1.2, i == 0 ? White : colors[6]);
            }
            painter.Circle(x - 0.6, y - 0.6, radius * 0.32, White);
            for (int i = 0; i < 8; i++)
            {
                if (random.Range(0, 1) < 0.35) continue;
                double a = i / 8.0 * Tau + time * 2 + random.Range(-0.2, 0.2);
                double start = radius + 1, end = start + random.Range(1.5, 4);
                painter.Line(x + Cos(a) * start, y + Sin(a) * start, x + Cos(a) * end, y + Sin(a) * end,
                    i % 2 == 1 ? colors[5] : colors[4]);
            }
            painter.Glow(x, y, 30, colors[4], 0.3);
            painter.Glow(x, y, 9, colors[6], 0.1);

            // The original reevaluates the random loop bound before each arc.
            for (int i = 0; i < 2 + (random.Range(0, 1) < 0.4 ? 1 : 0); i++)
            {
                double a = random.Range(0, Tau), length = random.Range(5, 11);
                double x0 = x + Cos(a) * (radius + 1), y0 = y + Sin(a) * (radius + 1);
                double b = a + random.Range(-0.7, 0.7);
                bolt.Zigzag(ref random, x0, y0, x0 + Cos(b) * length, y0 + Sin(b) * length, 0.4, 0.3);
                bolt.Crackle(random.Range(0.4, 0.7), 0.25);
            }
        }

        private void DrawDischarge(int frame, double x, double y)
        {
            int index = frame - Zap;
            if (index < 0 || index >= Power.Length) return;
            double k = Power[index];
            var random = new PixelFxRandom(seed, 4, frame);
            bolt.Zigzag(ref random, x, y, groundX, 0, 0.28, 0.4);
            bolt.Stroke(k, 0.7, index == 0);
            painter.Circle(groundX, -1, 2.5 * k + 1, colors[5]);
            painter.Dot(groundX, -1, White);
            painter.Glow(groundX, -4, 34, colors[4], 0.6 * k);
        }

        private void DrawSparks(double time)
        {
            double age = ((time - Zap / (double)Fps) % Duration + Duration) % Duration;
            if (age >= 0.55) return;
            for (int i = 0; i < 14; i++)
            {
                var random = new PixelFxRandom(seed, 7, i);
                double life = random.Range(0.25, 0.55);
                if (age >= life) continue;
                double a = -PI / 2 + random.Range(-1.3, 1.3), speed = random.Range(50, 170);
                double x = groundX, y = -1, vx = Cos(a) * speed, vy = Sin(a) * speed;
                const double step = 1.0 / 120;
                for (double t = 0; t < age; t += step)
                {
                    double dt = Min(step, age - t);
                    vy += 950 * 0.45 * dt;
                    vx -= vx * 2.2 * dt;
                    vy -= vy * 2.2 * dt;
                    x += vx * dt;
                    double next = y + vy * dt;
                    if (vy > 0 && y <= 0 && next >= 0)
                    {
                        vy *= -0.45;
                        vx *= 0.7;
                        y = -0.25;
                    }
                    else y = next;
                }
                speed = Sqrt(vx * vx + vy * vy);
                if (speed == 0) speed = 1;
                double k = 1 - age / life, length = Min(9, 1 + speed * 0.022);
                double dx = vx / speed * length, dy = vy / speed * length;
                uint head = k > 0.6 ? sparks[0] : k > 0.3 ? sparks[1] : sparks[2];
                painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : sparks[3]);
                painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
                painter.Glow(x, y, 3, head, 0.45 * k);
            }
        }
    }
}
