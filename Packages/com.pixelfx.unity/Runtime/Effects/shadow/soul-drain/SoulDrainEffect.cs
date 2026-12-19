using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/soul-drain.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class SoulDrainEffect
    {
        internal const int Width = 208, Height = 120, OriginX = 40, OriginY = 110;
        private const double Cycle = 3.2, Travel = 1.45, VesselY = -50, Tau = 2 * PI;
        internal const float Period = (float)Cycle;
        private static readonly double[] Times = FrameTimes();
        private static readonly Streamline[] Lines = BuildLines();
        private static readonly (double Born, int Line)[] Souls = BuildSouls();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, soul;
        private readonly int seed;
        private readonly bool full;

        internal static Color[] SoulPalette() => new Color[]
        {
            new Color32(0x2c, 0x3f, 0x66, 255), new Color32(0x7d, 0x9f, 0xd0, 255),
            new Color32(0xcf, 0xe6, 0xff, 255), new Color32(0xff, 0xff, 0xff, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SoulDrainEffect(timeline).Render;

        private SoulDrainEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            soul = Array.ConvertAll(settings.glowPalette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        // Reproduce the accumulated 30 Hz clock at pixel boundaries and wrap on frame 96.
        private static double[] FrameTimes()
        {
            var times = new double[(int)(Cycle * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Wrap(double time) => (time % Cycle + Cycle) % Cycle;

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(seconds * 30) % Times.Length];
            painter.Clear();
            if (pass != PixelFxRenderPass.Front) DrawFunnel(t);
            if (pass != PixelFxRenderPass.Back)
            {
                double pulse = 0;
                foreach (var s in Souls)
                {
                    double since = Wrap(t - s.Born - Travel);
                    if (since < 1) pulse += Exp(-since / 0.14);
                }
                pulse = Min(1.4, pulse);
                if (full) DrawParticles(t);
                double y = VesselY + Sin(Tau * t / Cycle) * 1.5;
                DrawVessel(y, pulse);
                if (full) DrawMotes(t, y);
                for (int j = 0; j < Souls.Length; j++)
                {
                    var s = Souls[j];
                    double age = Wrap(t - s.Born);
                    if (age <= Travel) DrawSoul(Lines[s.Line], t, age, j);
                }
                foreach (var s in Souls)
                {
                    double since = Wrap(t - s.Born - Travel);
                    if (since >= 0.3) continue;
                    double k = since / 0.3;
                    Ring(0, y, 6 + 18 * (1 - Pow(1 - k, 3)), Max(1, 2 * (1 - k)), colors[k < 0.4 ? 7 : k < 0.7 ? 5 : 3]);
                }
                DrawHalo(y, 0.25 * pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawVessel(double center, double pulse)
        {
            painter.Shade(-10, center - 15, 10, center + 13, (center, pulse, colors),
                static (x, y, s) =>
                {
                    double dy = y - s.center, half = dy < 0 ? 9 * (1 + dy / 14) : 9 * (1 - dy / 12);
                    if (half <= 0 || Abs(x) > half + 0.6) return default;
                    if (Abs(x) > half - 0.4) return (s.colors[s.pulse > 0.5 ? 6 : 1], 1.0);
                    if (Abs(x) + Abs(dy - 1) < 2.6 + s.pulse * 1.5)
                        return (s.pulse > 0.4 ? White : s.colors[6], 1.0);
                    if (Abs(x + dy * 0.12) < 0.6) return (s.colors[s.pulse > 0.3 ? 7 : 5], 1.0);
                    if (x < 0) return (s.colors[dy < 0 ? (s.pulse > 0.2 ? 5 : 4) : 3], 1.0);
                    return (s.colors[dy < 0 ? 2 : 1], 1.0);
                });
            painter.Glow(0, center, 30 + 14 * pulse, colors[5], 0.5 + 0.5 * pulse);
            painter.Glow(0, center + 1, 8, White, 0.25 + 0.6 * pulse);
        }

        private void DrawMotes(double t, double center)
        {
            // The upstream orbit uses depth for color, with both halves in the foreground pass.
            for (int i = 0; i < 6; i++)
            {
                double a = Tau * (2 * t) / Cycle + i * Tau / 6, z = Sin(a);
                double x = Cos(a) * 15, y = center + (z * 5 - 2);
                painter.Dot(x, y, colors[z > 0 ? 7 : 4]);
                if (z > 0) painter.Glow(x, y, 4, colors[6], 0.35);
            }
        }

        private void Ring(double x, double y, double radius, double width, uint ink)
        {
            double inner = Max(0, radius - width);
            painter.Shade(x - radius, y - radius, x + radius, y + radius, (x, y, inner, radius, ink),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y, d2 = dx * dx + dy * dy;
                    return d2 >= s.inner * s.inner && d2 < s.radius * s.radius ? (s.ink, 1.0) : default;
                });
        }

        private void DrawHalo(double center, double power)
        {
            if (power <= 0.004) return;
            int bottom = (int)Ceiling(center + 22);
            for (int row = (int)Floor(center - 22); row < bottom; row++)
            for (int col = -22; col < 22; col++)
            {
                double x = col + 0.5, dy = row + 0.5 - center, d2 = x * x + dy * dy;
                if (d2 < 16 || d2 >= 22 * 22) continue;
                double f = 1 - (Sqrt(d2) - 4) / 18;
                painter.Light(col, row, colors[6], f * f * power);
            }
        }
    }
}
