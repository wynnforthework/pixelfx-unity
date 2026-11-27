using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518. Fire recipes adapt Sprite Fusion fire,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CampfireEffect
    {
        internal const int Width = 128, Height = 128, OriginX = 64, OriginY = 112;
        internal const int Duration = 3;
        private const double FlameHeight = 22, Cross = 0.56;
        private static readonly uint[] Wood =
            { Hex(0x0e080a), Hex(0x24130f), Hex(0x3b2216), Hex(0x5a3520), Hex(0x8a5a34), Hex(0xb9884f) };
        private static readonly uint[] Ash = { Hex(0x2a2530), Hex(0x4a4350), Hex(0x6b6270) };
        private static readonly (double X, double Y, double EndX, double EndY)[] Logs =
            { (-19, 2, 15, -12), (19, 2, -15, -12) };
        private static readonly (double Width, double Height, int Heat)[] BigLayers =
            { (1, 1, 6), (0.8, 0.9, 5), (0.62, 0.78, 4), (0.44, 0.6, 3), (0.26, 0.4, 1), (0.12, 0.22, 0) };
        private static readonly (double X, double Y, double Height, double Width, bool Back)[] TongueDesign =
        {
            (-7.5, -7, 0.42, 1.8, true), (7.5, -7, 0.46, 1.8, true),
            (-3, -9, 0.78, 2, true), (3.2, -9, 0.82, 2, true),
            (-12, -3, 0.14, 1.3, false), (12.5, -3, 0.16, 1.3, false),
            (-9.5, -4.5, 0.3, 1.9, false), (9.5, -4.5, 0.34, 1.9, false),
            (-5, -6, 0.6, 2.6, false), (5.2, -6, 0.66, 2.6, false), (0, -7, 1, 3.4, false),
        };
        private static readonly (double X, double Y, double Strength)[] LightCenters =
            { (-6, -17, 0.85), (0, -21, 1), (6, -17, 0.85) };

        private readonly PixelPainter painter;
        private readonly uint[] heat;
        private readonly uint glow, smokeInk;
        private readonly int seed;
        private readonly bool full;
        private readonly (double X, double Y, double Height, double Width, bool Back, int Seed)[] tongues =
            new (double, double, double, double, bool, int)[TongueDesign.Length];

        private CampfireEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.25);
            smokeInk = Mix(Hex(0x5b5566), heat[6], 0.25);
            seed = settings.seed;
            var random = new PixelFxRandom(seed);
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = TongueDesign[i];
                tongues[i] = (q.X + random.Range(-0.4, 0.4), q.Y, 3 + FlameHeight * q.Height * random.Range(0.92, 1.08),
                    q.Width * random.Range(0.9, 1.1), q.Back, unchecked((seed * 7 + i) * 13));
            }
            full = timeline.Quality == PixelFxQuality.Full;
            if (full) InitParticles();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new CampfireEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        private void Render(byte[] pixels, double sample)
        {
            double time = sample >= 0 && sample < Duration ? sample : Wrap(sample);
            painter.Clear();
            if (full)
            {
                DrawPlume(time);
                GatherTipPuffs(time);
            }
            DrawCoals(time);
            foreach (var log in Logs) DrawLog(log, Cross, 1, time);
            DrawTongues(time, true);
            if (full) DrawWoodPuffs(time);
            DrawTongues(time, false);
            if (full) DrawTipFlames(time);
            foreach (var log in Logs) DrawLog(log, 0, Cross, time);
            if (full)
            {
                DrawPops(time);
                DrawEmbers(time);
            }
            DrawLight(time);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawTongues(double time, bool back)
        {
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = tongues[i];
                if (q.Back != back) continue;
                double height = TongueHeight(i, time);
                Tongue(painter, q.X, q.Y, height, q.Width, Sweep(i, time, height), time, q.Seed, heat,
                    back ? BackLayers : q.Width > 2.2 ? BigLayers : HotLayers, Duration, 1.1 + height * 0.04);
            }
        }

        private void DrawLog((double X, double Y, double EndX, double EndY) log, double start, double end, double time)
        {
            const double radius = 3.4, rim = 1 - 1.05 / radius;
            double dx = log.EndX - log.X, dy = log.EndY - log.Y;
            double length = Sqrt(dx * dx + dy * dy), ax = dx / length, ay = dy / length;
            double side = ax < 0 ? -1 : 1, nx = -ay * side, ny = ax * side;
            painter.Shade(Min(log.X, log.EndX) - radius - 1, Min(log.Y, log.EndY) - radius - 1,
                Max(log.X, log.EndX) + radius + 1, Max(log.Y, log.EndY) + radius + 1,
                (log, start, end, time, length, ax, ay, nx, ny, seed: unchecked(seed + 11), heat, painter), static (x, y, q) =>
                {
                    double along = (x - q.log.X) * q.ax + (y - q.log.Y) * q.ay, u = along / q.length;
                    double s = ((x - q.log.X) * q.nx + (y - q.log.Y) * q.ny) / radius;
                    if (u < q.start || u > q.end || Abs(s) > 1) return default;
                    double burn = Clamp(1.2 - Abs(x) / 8);
                    int lane = (int)Floor(s * radius * 0.85 + 0.5);
                    double run = PixelFxRandom.At((int)Floor(along / 3), lane, q.seed);
                    if (Abs(s) > rim || along > q.length - 1) return (s < 0 && burn > 0.4 ? q.heat[7] : Wood[0], 1);
                    if (burn > 0.35 && lane < 2)
                    {
                        if (run < 0.55 && lane > -2)
                        {
                            double g = 0.5 + 0.5 * Sin(q.time / Duration * PI * 6
                                + PixelFxRandom.At((int)Floor(along / 2), lane, q.seed + 1) * 6.3);
                            uint ink = q.heat[g > 0.72 ? 3 : g > 0.4 ? 4 : 5];
                            q.painter.Light(x, y, ink, 0.3 * burn * g);
                            return (ink, 1);
                        }
                        return (Wood[lane < -1 ? 1 : 0], 1);
                    }
                    if (lane <= -2) return (run < 0.25 ? Wood[2] : Mix(Wood[3], q.heat[4], 0.45 * burn), 1);
                    if (lane == -1) return (Wood[run < 0.45 ? 1 : 2], 1);
                    if (lane == 0) return (Wood[run < 0.2 ? 1 : 2], 1);
                    return (Wood[run < 0.4 ? 0 : 1], 1);
                });
            if (start > 0) return;
            const double rx = radius * 0.62, ry = radius + 0.2;
            painter.Shade(log.X - rx, log.Y - ry, log.X + rx, log.Y + ry, log, static (x, y, q) =>
            {
                double dx = (x - q.X) / rx, dy = (y - q.Y) / ry, d = Sqrt(dx * dx + dy * dy);
                return d > 1 ? default : (Wood[d > 0.78 ? 0 : d > 0.56 ? 5 : d > 0.32 ? 4 : 3], 1);
            });
        }

        private void DrawCoals(double time)
        {
            painter.Shade(-15, -3, 15, 2, (time, seed, heat, painter), static (x, y, q) =>
            {
                double dx = x / 14, dy = (y + 0.3) / 2.2, d = dx * dx + dy * dy;
                if (d > 1) return default;
                double h = PixelFxRandom.At((int)Floor(x / 2), (int)Floor(y), q.seed + 20);
                if (d > 0.55 && h < 0.55) return (Ash[h < 0.15 ? 2 : h < 0.32 ? 1 : 0], 1);
                if (h <= 0.5) return (Wood[h > 0.3 ? 1 : 0], 1);
                double g = (0.5 + 0.5 * Sin(q.time / Duration * PI * 4 + h * 40)) * (1.1 - d);
                uint ink = q.heat[g > 0.7 ? 2 : g > 0.5 ? 3 : g > 0.3 ? 4 : 5];
                q.painter.Light(x, y, ink, 0.35 * g);
                return (ink, 1);
            });
        }

        private void DrawLight(double time)
        {
            double flame = Flicker(time), breath = 0.92 + 0.08 * NoiseAt(time, 0.67, seed + 3), x = Lean(time) * 12;
            painter.Glow(x, -8, 74 * breath * (0.9 + 0.1 * flame), glow, 0.3 * flame);
            foreach (var q in LightCenters)
            {
                painter.Glow(q.X + x, q.Y, 46 * breath, glow, 0.3 * q.Strength * flame);
                painter.Glow(q.X * 0.6, q.Y + 13, 15, heat[2], 0.16 * q.Strength * flame);
            }
            painter.Glow(0, -3, 9, heat[0], 0.16 * flame);
            for (int y = -8; y <= 8; y++)
            for (int px = -48; px < 48; px++)
            {
                double dx = (px + 0.5) / 48, dy = y / 8.0, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double f = 1 - Sqrt(d);
                painter.Light(px, y, glow, f * f * (0.3 * flame));
            }
        }

        private static double Wrap(double time) => (time % Duration + Duration) % Duration;
        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double NoiseAt(double time, double rate, int stream) => LoopNoise(time, rate, stream, Duration);
        private double Flicker(double time) => 0.74 + 0.16 * NoiseAt(time, 7.3, seed + 1) + 0.1 * NoiseAt(time, 19, seed + 2);
        private double Lean(double time) => NoiseAt(time, 0.67, seed + 90) * 0.12;

        private double TongueHeight(int i, double time)
        {
            var q = tongues[i];
            double leap = Max(0, NoiseAt(time, 2.6, q.Seed + 70) - 0.55) * 1.4;
            return (q.Height + 0.25 * q.Height * NoiseAt(time, 3.3, q.Seed) + q.Height * leap) * (0.9 + 0.1 * Flicker(time));
        }

        private double Sweep(int i, double time, double height)
        {
            var q = tongues[i];
            return NoiseAt(time, 2.2, q.Seed + 40) * (1 + height * 0.08) + Lean(time) * height * 0.9
                - Max(-2.5, Min(2.5, q.X * 0.3));
        }

        private (double X, double Y) Tip(int i, double time)
        {
            double h = TongueHeight(i, time);
            return (tongues[i].X + Sweep(i, time, h) * 0.85, tongues[i].Y - h * 0.88 + 3);
        }
    }
}
