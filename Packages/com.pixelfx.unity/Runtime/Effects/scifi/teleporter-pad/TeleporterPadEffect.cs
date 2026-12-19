using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/teleporter-pad.js. Column and rising rings adapted
    // from Sprite Fusion heal, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class TeleporterPadEffect
    {
        internal const int Width = 96, Height = 104, OriginX = 48, OriginY = 92;
        internal const double Period = 2.4;
        private const double Tau = 2 * PI, RadiusX = 31, RadiusY = 7, Inner = 0.78, Well = RadiusX * Inner;
        private const int PadY = -3, Top = -84;
        private static readonly double[] Times = BuildTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, metal;
        private readonly SciFiLoopParticles particles;
        private readonly (double Born, double Life, double X)[] streaks;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new TeleporterPadEffect(timeline).Render;

        private TeleporterPadEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality != PixelFxQuality.Full) return;

            // cycle() uses separate random streams for each streak's lifetime and position.
            streaks = new (double, double, double)[30];
            int seed = unchecked(settings.seed + 3);
            for (int i = 0; i < streaks.Length; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                var position = new PixelFxRandom(seed, i);
                streaks[i] = (clock.Range(0, Period), clock.Range(0.6, 1.1), position.Range(-0.9, 0.9) * Well);
            }

            particles = new SciFiLoopParticles(Period, default);
            var rng = new PixelFxRandom(settings.seed);
            for (int i = 0; i < 40; i++)
            {
                double a = rng.Range(0, Tau), r = Sqrt(rng.Range(0, 1)) * RadiusX * Inner * 0.9;
                double born = rng.Range(0, Period), x = Cos(a) * r, y = PadY + Sin(a) * r * (RadiusY / RadiusX);
                double vx = rng.Range(-4, 4), vy = -rng.Range(30, 75), life = rng.Range(0.7, 1.3);
                int index = (int)rng.Range(0, 3);
                uint ink = index == 0 ? White : colors[7 - index];
                if (i % 3 == 0) particles.Star(born, x, y, vx, vy, life, ink, rng.Range(1.8, 3.4));
                else particles.Mote(born, x, y, vx, vy, life, ink, rng.Range(0.6, 1.2));
            }
        }

        private static double[] BuildTimes()
        {
            // Sample the accumulated JS clock even on backward seeks at ring births.
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Since(double t, double birth) => ((t - birth) % Period + Period) % Period;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(sample * 30) % Times.Length], phase = t / Period;
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawPad(phase);
                DrawColumn(t);
                DrawRings(t, false);
                for (int y = PadY - 6; y > Top + 20; y -= 12)
                    painter.Glow(0, y, Well + 8, colors[4], 0.16 * (1 - (y - PadY) / (double)(Top - PadY)));
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawRings(t, true);
                particles?.Draw(painter, t, -46, -90, 46, 10);
                double pulse = 0.85 + 0.15 * Sin(Tau * 2 * phase);
                for (int i = -1; i <= 1; i++) painter.Glow(i * RadiusX * 0.6, PadY, 20, colors[4], 0.25 * pulse);
                painter.Glow(0, PadY, 10, White, 0.3 * pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawPad(double phase)
        {
            // The source shade box samples through the last row at y = 2.5.
            painter.Shade(-RadiusX - 1, PadY - RadiusY - 1, RadiusX + 1, 3,
                (phase, colors, metal), static (x, y, s) =>
                {
                    double u = x / RadiusX, v = (y - PadY) / RadiusY, d = Sqrt(u * u + v * v);
                    if (d > 1)
                    {
                        double side = (y - 3 - PadY) / RadiusY;
                        if (Abs(x) > RadiusX || y <= PadY || y > 1 || Sqrt(u * u + side * side) > 1) return default;
                        return (s.metal[Abs(x) > RadiusX - 1 ? 0 : x < -RadiusX * 0.4 ? 3 : x > RadiusX * 0.4 ? 1 : 2], 1);
                    }
                    if (d > 0.97) return (s.metal[0], 1);
                    if (d > Inner)
                    {
                        if (Abs(d - (Inner + 0.1)) < 0.03) return (s.metal[1], 1);
                        return (d < Inner + 0.03 ? s.colors[3] : s.metal[v < -0.3 ? 5 : v < 0.2 ? 4 : 3], 1);
                    }

                    double r = d / Inner, heat = Pow(1 - r, 1.5);
                    bool ripple = ((r * 3 - s.phase * 3) % 1 + 1) % 1 < 0.16;
                    if (r > 0.94) return (s.colors[3], 1);
                    if (ripple) return (heat > 0.3 ? White : s.colors[6], 1);
                    return (s.colors[heat > 0.55 ? 6 : heat > 0.25 ? 5 : r > 0.8 ? 3 : 4], 1);
                });
            for (int i = 0; i < 10; i++)
            {
                double a = i / 10.0 * Tau + 0.15, x = Cos(a) * RadiusX * 0.885, y = PadY + Sin(a) * RadiusY * 0.885;
                double k = 0.5 + 0.5 * Cos(Tau * (2 * phase - i / 10.0));
                painter.Dot(x, y, k > 0.7 ? White : k > 0.4 ? colors[5] : colors[2]);
                if (k > 0.5) painter.Glow(x, y, 4, colors[4], 0.35 * k);
            }
        }

        private void DrawColumn(double t)
        {
            for (int y = Top; y < PadY; y++)
            {
                double v = (y - PadY) / (double)(Top - PadY);
                double fade = Pow(1 - v, 1.6), baseLight = 0.12 * Pow(1 - v, 4);
                for (int x = (int)Floor(-Well); x <= Ceiling(Well); x++)
                {
                    double q = Abs(x + 0.5) / Well;
                    if (q > 1) continue;
                    painter.BlendPixel(x + 0.5, y + 0.5, q > 0.9 ? colors[6] : colors[5],
                        fade * (0.07 + 0.26 * Pow(q, 4) + baseLight));
                }
            }
            if (streaks == null) return;
            foreach (var streak in streaks)
            {
                double age = Since(t, streak.Born);
                if (age >= streak.Life) continue;
                double k = age / streak.Life, y = PadY - 2 + (Top + 10 - (PadY - 2)) * k;
                painter.Line(streak.X, y, streak.X, y + (3 + 7 * k), (colors, alpha: (1 - k) * 1.2),
                    static (u, s) => (u < 0.3 ? s.colors[6] : s.colors[4], s.alpha));
            }
        }

        private void DrawRings(double t, bool near)
        {
            for (int i = 0; i < 4; i++)
            {
                double k = Since(t, i / 4.0 * Period) / 1.25;
                if (k >= 1) continue;
                double y = PadY + (Top + 12 - PadY) * Pow(k, 0.85);
                double rx = Well * (1 + 0.08 * k), ry = rx * (RadiusY / RadiusX);
                uint ink = k < 0.12 ? White : colors[k < 0.4 ? 6 : k < 0.65 ? 5 : k < 0.85 ? 4 : 3];
                if (!near) ink = k < 0.4 ? colors[5] : colors[3];
                double glint = (i * 0.37 + k * 1.5) % 1 * Tau;
                int count = (int)Ceiling(rx * 7);
                for (int j = 0; j < count; j++)
                {
                    double a = j / (double)count * Tau, depth = Sin(a);
                    if ((depth >= 0) != near || (k > 0.85 && (j & 1) != 0)) continue;
                    double x = Cos(a) * rx, row = y + depth * ry;
                    bool hot = Abs((a - glint + PI * 3) % Tau - PI) < 0.25;
                    painter.Dot(x, row, hot && k < 0.8 ? White : ink);
                    if (k < 0.3) painter.Dot(x, row + 1, near ? colors[5] : colors[3]);
                }
                if (near) painter.Glow(0, y + ry * 0.5, rx + 8, colors[4], 0.22 * (1 - k));
            }
        }
    }
}
