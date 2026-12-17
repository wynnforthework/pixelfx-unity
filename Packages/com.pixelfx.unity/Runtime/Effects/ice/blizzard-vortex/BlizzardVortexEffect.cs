using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/blizzard-vortex.js. Layered bands and particles
    // adapted from Sprite Fusion's black hole, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BlizzardVortexEffect
    {
        internal const int Width = 128, Height = 116, OriginX = 64, OriginY = 102;
        internal const float Duration = 2, DefaultHeight = 80, MinHeight = 48, MaxHeight = 80;
        private const double Tilt = 0.24, Tau = 2 * PI;
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double height;
        private readonly (Cycle Cycle, double Start, double Speed, double Angle, int Steps)[] bands;
        private readonly (Cycle Cycle, double Start, double Rise, double Speed, double Angle, double Offset, bool White)[] orbiters;
        private readonly (Cycle Cycle, double Angle, double Speed, double Spread, double Rise)[] spray;
        private readonly (Cycle Cycle, double Angle)[] clouds;

        private readonly struct Cycle
        {
            private readonly double birth;
            internal readonly double Life;

            internal Cycle(int seed, int index, double minLife, double maxLife)
            {
                var timing = new PixelFxRandom(seed, index, 911);
                birth = timing.Range(0, Duration);
                Life = timing.Range(minLife, maxLife);
            }

            // Each lifetime is shorter than a period, so at most one generation is visible.
            internal double Age(double time) => (time - birth + Duration) % Duration;
        }

        private BlizzardVortexEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            height = settings.height;
            int seed = unchecked(settings.seed + 9);
            bands = new (Cycle, double, double, double, int)[58];
            for (int i = 0; i < bands.Length; i++)
            {
                var r = new PixelFxRandom(seed, i);
                double start = r.Range(2, height);
                bands[i] = (new Cycle(seed, i, 0.5, 0.9), start, r.Range(8, 12) * (1.45 - start / height),
                    r.Range(0, Tau), (int)Ceiling(r.Range(0.7, 1.5) / 0.07));
            }
            if (timeline.Quality != PixelFxQuality.Full) return;

            seed = settings.seed;
            orbiters = new (Cycle, double, double, double, double, double, bool)[76];
            for (int i = 0; i < orbiters.Length; i++)
            {
                var r = new PixelFxRandom(seed, i);
                orbiters[i] = (new Cycle(seed, i, 0.9, 1.6), r.Range(0, height * 0.6), r.Range(14, 30),
                    r.Range(7, 11), r.Range(0, Tau), r.Range(0.05, 0.3), r.Range(0, 1) < 0.5);
            }
            seed = unchecked(settings.seed + 5);
            spray = new (Cycle, double, double, double, double)[12];
            for (int i = 0; i < spray.Length; i++)
            {
                var r = new PixelFxRandom(seed, i);
                spray[i] = (new Cycle(seed, i, 0.8, 1.2), r.Range(0, Tau), r.Range(4, 6), r.Range(8, 16), r.Range(4, 10));
            }
            seed = unchecked(settings.seed + 3);
            clouds = new (Cycle, double)[10];
            for (int i = 0; i < clouds.Length; i++)
            {
                var r = new PixelFxRandom(seed, i);
                clouds[i] = (new Cycle(seed, i, 0.9, 1.3), r.Range(0, Tau));
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new BlizzardVortexEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new BlizzardVortexEffect(timeline);
            return (pixels, _, time, _, pass) => effect.Render(pixels, time, pass);
        }

        // Preserve upstream frame accumulation at pixel boundaries during reverse seeks.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)(Duration * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private double Radius(double h) => 4 + 28 * Pow(Max(0, Min(1, h / height)), 1.35);

        private double Axis(double h, double phase) =>
            (5 * Sin(Tau * phase + h * 0.05) + 1.5 * Sin(Tau * phase * 2 - h * 0.11)) * (h / height) - 2 * (h / height);

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            double time = FrameTimes[(int)Round(sample * 30) % FrameTimes.Length];
            double phase = time / Duration;
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawDrift();
                if (spray != null) DrawSpray(time, false);
                DrawBands(time, phase, false);
                if (orbiters != null) DrawOrbiters(time, phase, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawBody(phase);
                DrawBands(time, phase, true);
                if (orbiters != null)
                {
                    DrawOrbiters(time, phase, true);
                    DrawSpray(time, true);
                    DrawClouds(time, phase);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawDrift()
        {
            for (int x = -30; x <= 30; x++)
            {
                double d = Abs(x) / 30.0;
                int rows = (int)Floor((1 - d * d) * (1.5 + PixelFxRandom.At(x, 3) * 1.5) + 0.5);
                for (int j = 0; j < rows; j++) painter.Dot(x, -j, j == rows - 1 ? White : colors[5]);
                painter.Dot(x, 0, colors[6], 1 - d * 0.5);
                painter.Dot(x, 1, colors[4], 0.8 - d * 0.6);
            }
            painter.Glow(0, -2, 40, colors[4], 0.22);
        }

        private void DrawBody(double phase)
        {
            for (int y = (int)Floor(-height); y < 0; y++)
            {
                double h = -y - 0.5, k = h / height;
                double center = Axis(h, phase), radius = Radius(h);
                double fade = (k > 0.7 ? Max(0, (1 - k) / 0.3) : 1) * Min(1, h / 4);
                int right = (int)Ceiling(center + radius);
                for (int x = (int)Floor(center - radius); x <= right; x++)
                {
                    double u = (x + 0.5 - center) / radius;
                    if (u * u >= 1) continue;
                    double rim = Pow(Abs(u), 3), swirl = Sin(Asin(u) * 3 - Tau * phase * 2 + h * 0.2) * 0.5 + 0.5;
                    double alpha = (0.07 + 0.24 * rim + 0.12 * swirl) * Min(1, (1 - Abs(u)) / 0.18) * fade;
                    if (alpha < 0.03) continue;
                    painter.BlendPixel(x, y, colors[rim > 0.5 ? 6 : swirl > 0.6 ? 5 : 4], alpha);
                    if (rim > 0.3 || swirl > 0.75)
                        painter.Light(x, y, colors[5], 0.16 * Max(rim, swirl - 0.5) * (1 - k * 0.5));
                }
            }
            painter.Glow(Axis(height * 0.45, phase), -height * 0.45, 40, colors[4], 0.3);
            painter.Glow(Axis(height * 0.15, phase), -height * 0.15, 18, colors[5], 0.4 + 0.1 * Sin(Tau * phase * 4));
            painter.Glow(Axis(height * 0.05, phase), -3, 10, White, 0.3);
        }

        private void DrawBands(double time, double phase, bool front)
        {
            foreach (var band in bands)
            {
                double age = band.Cycle.Age(time);
                if (age >= band.Cycle.Life) continue;
                double angle = band.Angle + age * band.Speed;
                double fade = Min(1, age / 0.08) * Min(1, (1 - age / band.Cycle.Life) / 0.3);
                // A single arc can cross the actor plane. Classify each point independently.
                for (int j = 0; j <= band.Steps; j++)
                {
                    double a = angle - j * 0.07, depth = Sin(a);
                    if ((depth >= 0) != front) continue;
                    double h = Min(height + 4, band.Start + age * 16 - j * 0.25);
                    double radius = Radius(h) * (1 + Min(0.3, Max(0, h - height * 0.84) * 0.03));
                    double x = Axis(Min(h, height), phase) + Cos(a) * radius, y = -h + depth * radius * Tilt;
                    double u = j / (double)band.Steps;
                    uint ink = front ? (u < 0.15 ? White : colors[u < 0.5 ? 6 : 5]) : colors[u < 0.3 ? 5 : u < 0.6 ? 4 : 3];
                    painter.Dot(x, y, ink, fade * (u < 0.6 ? 1 : 1.5 - u * 1.2) * (front ? 1 : 0.85));
                }
            }
        }

        private void DrawOrbiters(double time, double phase, bool front)
        {
            for (int i = 0; i < orbiters.Length; i++)
            {
                var q = orbiters[i];
                double age = q.Cycle.Age(time);
                if (age >= q.Cycle.Life) continue;
                double h = q.Start + age * q.Rise;
                if (h > height + 8) continue;
                double angle = q.Angle + age * (q.Speed * (1.5 - h / height)), depth = Sin(angle);
                if ((depth >= 0) != front) continue;
                double fade = Min(1, age / 0.1) * Min(1, (1 - age / q.Cycle.Life) / 0.2);
                double radius = Radius(h) * (1 + q.Offset + Min(0.35, Max(0, h - height * 0.82) * 0.04));
                double center = Axis(Min(h, height), phase);
                double x = center + Cos(angle) * radius, y = -h + depth * radius * Tilt;
                double tx = center + Cos(angle - 0.25) * radius, ty = -h + 2 + Sin(angle - 0.25) * radius * Tilt;
                bool big = i % 5 == 0;
                if (!front)
                {
                    painter.Line(tx, ty, x, y, (ink: colors[3], fade), static (u, s) => (s.ink, u * s.fade * 0.8));
                    painter.Dot(x, y, colors[big ? 5 : 4], fade);
                    continue;
                }
                painter.Line(tx, ty, x, y, (colors, fade), static (u, s) => (s.colors[u > 0.6 ? 6 : 4], u * s.fade));
                painter.Dot(x, y, big || q.White ? White : colors[6], fade);
                if (!big) continue;
                painter.Dot(x + 1, y, colors[6], fade);
                painter.Dot(x - 1, y, colors[6], fade);
                painter.Dot(x, y + 1, colors[6], fade);
                painter.Dot(x, y - 1, colors[6], fade);
                painter.Glow(x, y, 5, colors[5], 0.35 * fade);
            }
        }

        private void DrawSpray(double time, bool front)
        {
            foreach (var q in spray)
            {
                double age = q.Cycle.Age(time);
                if (age >= q.Cycle.Life) continue;
                double angle = q.Angle + age * q.Speed, depth = Sin(angle);
                if ((depth >= 0) != front) continue;
                double r = 9 + age * q.Spread, k = age / q.Cycle.Life;
                double x = Cos(angle) * r, y = -2 - age * q.Rise + depth * r * 0.2;
                double size = 2 + 4 * k, alpha = 0.5 * Pow(1 - k, 1.2) * Min(1, age / 0.1);
                painter.SoftDisc(x, y, size, colors[front ? 6 : 5], alpha, 1);
                painter.SoftDisc(x - size * 0.25, y - size * 0.3, size * 0.5, White, alpha * 0.5 * (1 - k), 1);
            }
        }

        private void DrawClouds(double time, double phase)
        {
            double center = Axis(height, phase);
            foreach (var q in clouds)
            {
                double age = q.Cycle.Age(time);
                if (age >= q.Cycle.Life) continue;
                double k = age / q.Cycle.Life, r = Min(32 * (0.6 + age * 0.9), 36);
                double x = center + Cos(q.Angle) * r, y = -height - 2 - age * 4 + Sin(q.Angle) * r * Tilt;
                double size = 3 + 6 * k;
                painter.SoftDisc(x, y, size * 0.8, colors[6], 0.24 * (1 - k) * Min(1, age / 0.15), 1);
                painter.Glow(x, y, size * 1.5, colors[4], 0.08 * (1 - k));
            }
        }
    }
}
