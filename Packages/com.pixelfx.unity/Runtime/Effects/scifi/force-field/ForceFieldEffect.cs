using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/force-field.js. Shield impact adapted from
    // Sprite Fusion, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ForceFieldEffect
    {
        internal const int Width = 184, Height = 104, OriginX = 76, OriginY = 84;
        internal const int MinRadius = 24, DefaultRadius = 44, MaxRadius = 62;
        internal const double Period = 2.4;
        private const double Tau = 2 * PI;
        private static readonly Shot Heavy = new Shot(0.42, 0.66, 0.62);
        private static readonly Shot Light = new Shot(1.5, 0.95, 0.26);
        private static readonly double[] FrameTimes = BuildFrameTimes();

        private readonly struct Shot
        {
            internal readonly double Time, Longitude, Latitude;
            private readonly double x, y, z;

            internal Shot(double time, double longitude, double latitude)
            {
                Time = time;
                Longitude = longitude;
                Latitude = latitude;
                x = Cos(latitude) * Sin(longitude);
                y = Sin(latitude);
                z = Cos(latitude) * Cos(longitude);
            }

            internal double Distance(double u, double v, double w) =>
                Acos(Max(-1, Min(1, u * x + v * y + w * z)));
        }

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, sparks;
        private readonly int seed, radius;
        private readonly bool full;
        private readonly SciFiLoopParticles particles;

        internal static Color[] SparkPalette() => new Color[]
        {
            new Color32(0xff, 0xf3, 0xa6, 255), new Color32(0xff, 0xe2, 0x6b, 255),
            new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xf2, 0x56, 0x1d, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ForceFieldEffect(timeline).Render;

        private ForceFieldEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            radius = settings.fieldRadius;
            seed = settings.seed;
            shell = cachedShell;
            if (shell == null || shell.Radius != radius) shell = cachedShell = new Shell(radius);
            full = timeline.Quality == PixelFxQuality.Full;
            if (!full) return;
            BuildCracks();
            particles = new SciFiLoopParticles(Period, (sparks[0], sparks[1], sparks[2], sparks[3]));
            ScheduleParticles();
        }

        private static double[] BuildFrameTimes()
        {
            // The upstream 30 Hz clock accumulates dt. This affects the second tracer's first pixel.
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Since(double t, double start) => ((t - start) % Period + Period) % Period;
        private static double Clamp(double x) => Max(0, Min(1, x));

        private (double X, double Y, double Facing) Project(double lon, double lat)
        {
            double x = Cos(lat) * Sin(lon), y = Sin(lat), z = Cos(lat) * Cos(lon);
            return (radius * x, -radius * (y * CosTilt - z * Tilt), y * Tilt + z * CosTilt);
        }

        private bool Glints(int q, int r) => PixelFxRandom.At(seed, q, r, 3) < 0.2;

        private double GlintTime(int q, int r)
        {
            double g = PixelFxRandom.At(seed, q, r) * 1.7;
            return g < 1.4 ? 1 + g : g - 1.4;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            double t = FrameTimes[(int)Round(sample * 30) % FrameTimes.Length];
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                for (double x = -radius; x <= radius; x += radius / 3.0)
                    painter.Glow(x, -1, 22, colors[3], 0.1);
                DrawFoot(t, false);
                DrawShell(t, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawShell(t, true);
                DrawFoot(t, true);
                DrawShot(t, Heavy, true);
                DrawShot(t, Light, false);
                painter.Glow(0, -radius * 0.45, radius * 1.3, colors[3], 0.11 + 0.1 * Max(0, 1 - Since(t, Heavy.Time) * 2));
                particles?.Draw(painter, t, -70, -80, Width - OriginX - 6, 14);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawFoot(double t, bool near)
        {
            int count = (int)Ceiling((radius + 1) * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, s = Sin(angle);
                if ((s >= 0) != near) continue;
                double c = Cos(angle);
                for (double offset = 2; offset >= 0; offset -= 0.5)
                {
                    double u = offset / 2, r = radius + 1 - offset;
                    uint ink = colors[u < 0.15 ? 6 : u < 0.4 ? 5 : u < 0.7 ? 3 : 1];
                    painter.Dot(c * r, s * r * Tilt, ink, u < 0.4 ? 1.2 : 1.15 - u);
                }
            }
            for (int i = 0; i < 10; i++)
            {
                double a = i / 10.0 * Tau + 0.31;
                if ((Sin(a) >= 0) != near) continue;
                double x = Cos(a) * (radius - 0.5), y = Sin(a) * radius * Tilt;
                double k = 0.5 + 0.5 * Cos(Tau * (2 * (t / Period) - i / 10.0));
                painter.Dot(x - 1, y, colors[2]);
                painter.Dot(x + 1, y, colors[2]);
                painter.Dot(x, y, k > 0.6 ? White : colors[5]);
                painter.Glow(x, y, 6 + 4 * k, colors[4], (near ? 0.25 : 0.15) * (0.4 + k));
            }
        }

        private void DrawShot(double t, Shot shot, bool heavy)
        {
            var hit = Project(shot.Longitude, shot.Latitude);
            double age = Since(t, shot.Time), size = heavy ? 1 : 0.6;
            if (full && heavy && age < 0.9) DrawCracks(age);
            double progress = (t - (shot.Time - 0.1)) / 0.1;
            if (progress >= 0 && progress < 1) DrawTracer(hit.X, hit.Y, progress);
            if (age < 0.14)
                ExplosionDrawing.Sparkle(painter, hit.X, hit.Y, (7 * (1 - age / 0.14) + 1) * size, colors[6], colors[5], 0.4);
            Flash(hit.X, hit.Y, t - shot.Time, 56 * size, colors[4], 0.45, 0.45);
            Flash(hit.X, hit.Y, t - shot.Time, 12, White, 0.5 * size, 0.08);
            Flash(hit.X + 3, hit.Y, t - shot.Time, 22, sparks[1], 0.4 * size, 0.15);
        }

        private void Flash(double x, double y, double age, double r, uint ink, double strength, double life)
        {
            if (age < 0 || age >= life) return;
            double k = 1 - age / life;
            painter.Glow(x, y, r * (0.55 + 0.45 * k), ink, strength * k * k);
        }

        private void DrawTracer(double x, double y, double progress)
        {
            const double start = Width - OriginX - 3;
            double top = y - 12, dx = x - start, dy = y - top;
            double length = Sqrt(dx * dx + dy * dy), head = length * progress;
            (double X, double Y) At(double d) => (start + dx * Max(0, d) / length, top + dy * Max(0, d) / length);
            var a = At(head - 16);
            var b = At(head - 7);
            var c = At(head - 2);
            var tip = At(head);
            painter.Line(a.X, a.Y, b.X, b.Y, sparks[3]);
            painter.Line(b.X, b.Y, c.X, c.Y, sparks[1]);
            painter.Line(c.X, c.Y, tip.X, tip.Y, sparks[0]);
            painter.Dot(tip.X, tip.Y, White);
            painter.Glow(tip.X, tip.Y, 9, sparks[1], 0.55);
        }
    }
}
