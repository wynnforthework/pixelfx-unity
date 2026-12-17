using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/frost-breath.js. Puffs and streaks adapted from
    // Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class FrostBreathEffect
    {
        internal const int Width = 184, Height = 104, OriginX = 12, OriginY = 50;
        internal const float Duration = 1.2f;
        internal const float MinSpread = 0.08f, DefaultSpread = 0.21f, MaxSpread = 0.24f;
        internal const float MinPower = 0.6f, DefaultPower = 1, MaxPower = 1.15f;
        private const double Period = 1.2, Sink = 9, Tau = 2 * PI;
        private enum Stream { Rear, Front, Snow, Streaks, Crystals }
        private const int FrameRate = 30;
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly double slope;
        private readonly Particle[] rear, front, snow, streaks, crystals;

        private struct Particle
        {
            internal double Born, Life, Y, Vx, Vy, Phase, Spin, Size;
            internal uint Ink;

            internal double Age(double time) => (time - Born + Period) % Period;

            internal (double X, double Y) Fly(double start, double age, double gravity, double drag)
            {
                double f = (1 - Exp(-drag * age)) / drag, terminal = gravity / drag;
                return (start + Vx * f, Y + terminal * age + (Vy - terminal) * f);
            }
        }

        // Match the upstream player's accumulated 30 FPS clock even when seeking backwards.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)(Period * FrameRate)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / FrameRate;
            return times;
        }

        private FrostBreathEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            double spread = settings.frostSpread == DefaultSpread ? 0.21 : settings.frostSpread;
            slope = Tan(spread) * 1.08;
            if (timeline.Quality != PixelFxQuality.Full) return;

            rear = CreateStream(Stream.Rear, 12, 1, 1.25, spread, 170, 230, settings.frostPower, 1);
            front = CreateStream(Stream.Front, 10, 0.7, 0.95, spread * 0.8, 190, 260, settings.frostPower, 1);
            snow = CreateStream(Stream.Snow, 18, 0.8, 1.1, spread * 1.1, 120, 190);
            streaks = CreateStream(Stream.Streaks, 26, 0.22, 0.36, spread * 0.9, 280, 380, offset: 2);
            crystals = CreateStream(Stream.Crystals, 9, 0.65, 0.9, spread, 150, 230);
        }

        private Particle[] CreateStream(Stream kind, int count, double minLife, double maxLife, double spread,
            double minSpeed, double maxSpeed, double power = 1, double offset = 0)
        {
            int stream = unchecked(seed + (int)kind);
            var result = new Particle[count];
            for (int i = 0; i < count; i++)
            {
                var timing = new PixelFxRandom(stream, i, 911);
                var r = new PixelFxRandom(stream, i);
                ref Particle q = ref result[i];
                q.Born = timing.Range(0, Period);
                q.Life = timing.Range(minLife, maxLife);
                double angle = r.Range(-spread, spread), speed = r.Range(minSpeed, maxSpeed) * power;
                q.Vx = speed * Cos(angle);
                q.Vy = speed * Sin(angle);
                if (offset > 0) q.Y = r.Range(-offset, offset);
                if (kind == Stream.Snow || kind == Stream.Crystals)
                {
                    q.Phase = r.Range(0, Tau);
                    if (kind == Stream.Snow) q.Ink = r.Range(0, 1) < 0.5 ? White : colors[6];
                    else
                    {
                        q.Spin = r.Range(9, 15) * (r.Range(0, 1) < 0.5 ? -1 : 1);
                        q.Size = r.Range(1.5, 2.6);
                    }
                }
            }
            return result;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new FrostBreathEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new FrostBreathEffect(timeline);
            return (pixels, _, time, _, pass) => effect.Render(pixels, time, pass);
        }

        private void Render(byte[] pixels, double time, PixelFxRenderPass pass)
        {
            time = FrameTimes[(int)Round(time * FrameRate) % FrameTimes.Length];
            double phase = time / Period;
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawGust(phase);
                if (rear != null) DrawPuffs(rear, time, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                painter.GlowLine(4, 0, 120, 6, 24, colors[4], 0.26);
                painter.GlowLine(2, 0, 50, 1, 9, colors[6], 0.3);
                painter.Glow(60, 4, 44, colors[3], 0.16);
                if (front != null)
                {
                    DrawPuffs(front, time, true);
                    DrawSnow(time);
                    DrawStreaks(time);
                    DrawCrystals(time);
                }
                DrawMouth(phase);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private static double Clamp(double value) => Max(0, Min(1, value));

        private static double Noise(double x, double y, int seed, int period = 0)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            int x0 = period == 0 ? ix : (ix % period + period) % period;
            int x1 = period == 0 ? ix + 1 : (x0 + 1) % period;
            double a = PixelFxRandom.At(x0, iy, seed), b = PixelFxRandom.At(x1, iy, seed);
            double c = PixelFxRandom.At(x0, iy + 1, seed), d = PixelFxRandom.At(x1, iy + 1, seed);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        private void DrawGust(double phase)
        {
            // Scroll both noise octaves by one full tile per cycle.
            for (int col = 2; col < 170; col++)
            {
                double x = col + 0.5, u = x / 170, half = 2.5 + x * slope, center = 7 * u * u;
                double nx = x * 0.055 - phase * 10;
                double fade = Pow(1 - u, 0.8), core = Pow(1 - u, 1.5);
                int top = Max(-46, (int)Floor(center - half)), bottom = Min(46, (int)Ceiling(center + half));
                for (int row = top; row <= bottom; row++)
                {
                    double y = row + 0.5 - center, v = y / half;
                    if (v * v >= 1) continue;
                    double ny = y * 0.15 + 7;
                    double noise = (Noise(nx, ny, seed, 10) * 0.5
                        + Noise(nx * 2, ny * 2, unchecked(seed + 101), 20) * 0.25) / 0.75;
                    double edge = (1 - v * v) * Min(1, u / 0.08) * fade;
                    double d = Clamp(0.5 + noise * 1.3 + (1 - Abs(v)) * 0.35 * core) * edge;
                    if (d < 0.08) continue;
                    uint ink = colors[d > 0.72 ? 7 : d > 0.52 ? 6 : d > 0.32 ? 5 : 4];
                    painter.BlendPixel(col, row, ink, Min(0.78, d * 0.95) * Clamp((d - 0.08) / 0.3));
                    if (d > 0.3) painter.Light(col, row, colors[d > 0.6 ? 6 : 5], 0.2 * d);
                }
            }
        }

        private void DrawPuffs(Particle[] stream, double time, bool near)
        {
            uint body = colors[near ? 5 : 4], cap = colors[near ? 7 : 6], core = Mix(body, colors[3], 0.3);
            foreach (var q in stream)
            {
                // A rear puff can live for 1.25 s, overlapping the next birth at 1.2 s.
                for (double age = q.Age(time); age < q.Life; age += Period)
                {
                    var (x, y) = q.Fly(3, age, Sink, near ? 1.6 : 1.4);
                    double k = age / q.Life;
                    double r = near ? 1.5 + 8 * Pow(k, 0.7) : 2 + 12 * Pow(k, 0.75);
                    double a = near ? 0.85 * Pow(1 - k, 1.3) * Min(1, age / 0.06)
                        : 0.75 * Pow(1 - k, 1.2) * Min(1, age / 0.08);
                    y = Min(y, 40 - r);
                    DrawDisc(x, y, r, body, a * 0.6);
                    DrawDisc(x + r * 0.06, y + r * 0.12, r * 0.68, core, a * 0.5);
                    if (k < 0.55)
                        DrawDisc(x - r * 0.25, y - r * 0.3, r * 0.5, cap, a * 0.7 * (1 - k / 0.55));
                    painter.Glow(x, y, r * 1.7, colors[4], 0.1 * a);
                }
            }
        }

        // Sample in local coordinates, as in the upstream painter. Translating
        // first changes the byte rounding where translucent puffs overlap.
        private void DrawDisc(double x, double y, double radius, uint ink, double alpha)
        {
            if (alpha <= 0.004) return;
            int right = (int)Ceiling(x + radius), bottom = (int)Ceiling(y + radius);
            for (int row = (int)Floor(y - radius); row <= bottom; row++)
            for (int col = (int)Floor(x - radius); col <= right; col++)
            {
                double dx = col + 0.5 - x, dy = row + 0.5 - y;
                double squared = dx * dx + dy * dy;
                if (squared > radius * radius) continue;
                double d = Sqrt(squared) / radius;
                painter.BlendPixel(col, row, ink, alpha * (1 - d * d));
            }
        }

        private void DrawSnow(double time)
        {
            foreach (var q in snow)
            {
                double age = q.Age(time);
                if (age >= q.Life || (age / q.Life >= 0.85 && age * 30 % 2 >= 1)) continue;
                var (x, y) = q.Fly(4, age, Sink * 1.4, 1.5);
                painter.Dot(x, y + Sin(age * 9 + q.Phase) * 1.5, q.Ink);
            }
        }

        private void DrawStreaks(double time)
        {
            foreach (var q in streaks)
            {
                double age = q.Age(time);
                if (age >= q.Life) continue;
                var (x, y) = q.Fly(6, age, 0, 0.9);
                double decay = Exp(-0.9 * age), vx = q.Vx * decay, vy = q.Vy * decay;
                double speed = Sqrt(vx * vx + vy * vy), length = 4 + speed * 0.03, k = age / q.Life;
                painter.Line(x - vx / speed * length, y - vy / speed * length, x, y,
                    (colors, alpha: Min(1, (1 - k) / 0.25)), static (u, s) =>
                        (u > 0.8 ? White : s.colors[u > 0.4 ? 6 : 4], Min(1, u / 0.35) * s.alpha));
                painter.Glow(x, y, 3, colors[5], 0.3 * (1 - k));
            }
        }

        private void DrawCrystals(double time)
        {
            foreach (var q in crystals)
            {
                double age = q.Age(time);
                if (age >= q.Life || (age / q.Life > 0.85 && age * 30 % 2 < 1)) continue;
                var (x, y) = q.Fly(5, age, Sink, 1.1);
                double angle = q.Phase + age * q.Spin, dx = Cos(angle) * q.Size, dy = Sin(angle) * q.Size;
                painter.Line(x - dx, y - dy, x + dx, y + dy, colors[5]);
                painter.Dot(x + dx, y + dy, White);
                if (Cos(angle * 2) > 0.92)
                {
                    painter.Dot(x + 1, y, colors[6]);
                    painter.Dot(x - 1, y, colors[6]);
                    painter.Dot(x, y + 1, colors[6]);
                    painter.Dot(x, y - 1, colors[6]);
                    painter.Dot(x, y, White);
                    painter.Glow(x, y, 6, colors[5], 0.5);
                }
                else painter.Glow(x, y, 3, colors[5], 0.2);
            }
        }

        private void DrawMouth(double phase)
        {
            double x = Cos(phase * Tau) * 1.2 + 50, y = Sin(phase * Tau) * 1.2 + 50;
            for (int i = 0; i < 3; i++)
            {
                double length = 9 + 6 * Noise(x, y, unchecked(seed + i * 7)), dy = (i - 1) * 1.4;
                painter.Line(2, dy * 0.5, 2 + length, dy, colors[6],
                    static (u, ink) => (u < 0.5 ? White : ink, u < 0.6 ? 1 : 1 - (u - 0.6) / 0.4));
            }
            Ellipse(2.5, 4.6, 3, colors[6]);
            Ellipse(2, 3, 1.8, White);
            double light = 0.85 + 0.15 * Sin(phase * Tau * 3);
            painter.Glow(2, 0, 24, colors[5], 0.7 * light);
            painter.Glow(2, 0, 9, White, 0.5 * light);
        }

        private void Ellipse(double center, double rx, double ry, uint ink)
        {
            painter.Shade(center - rx, -ry, center + rx, ry, (center, rx, ry, ink), static (x, y, s) =>
            {
                double dx = (x - s.center) / s.rx, dy = y / s.ry;
                return dx * dx + dy * dy <= 1 ? (s.ink, 1) : default;
            });
        }
    }
}
