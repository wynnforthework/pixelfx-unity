using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/burn-away.js. See NOTICE.txt for MIT attribution.
    internal sealed partial class BurnAwayEffect : ScreenTransition
    {
        internal const double Period = 3;
        private const double Close = 1.18, Cover = 1.35, Smoulder = 1.5, Pop = 1.8, Open = 2.62;
        private readonly Fields data;
        private readonly Combustion particles;
        private readonly uint charred, scorch, warm;
        private readonly float[] flicker = new float[64], heatShift = new float[64];
        private readonly bool[] twinkle = new bool[64];
        private readonly int[] line = new int[Area];
        private int length;
        private static readonly (double Width, double Height, int Color)[] Layers =
        {
            (1, 1, 2), (0.76, 0.86, 4), (0.54, 0.68, 6), (0.3, 0.42, 8)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BurnAwayEffect(timeline).Render;

        private BurnAwayEffect(PixelFxTimeline timeline) : base(timeline)
        {
            data = recent;
            if (data == null || data.Seed != seed * 13) data = recent = new Fields(seed * 13);
            charred = Mix(ink, colors[0], 0.45);
            scorch = Mix(ink, Hex(0x3a2216), 0.6);
            warm = Mix(colors[4], colors[5], 0.4);
            if (full) particles = new Combustion(seed, data, colors, warm);
        }

        private static double Threshold(Field field, bool closing, double t)
        {
            if (closing) return field.Low - 8 + (field.High - field.Low + 8) * Pow(Max(0, t) / Close, 1.25);
            if (t < Pop)
            {
                double u = Unit((t - Smoulder) / (Pop - Smoulder));
                return field.Low - 24 + 24 * (u * u);
            }
            double v = 1 - Unit((t - Pop) / (Open - Pop));
            return field.Low + (field.High - field.Low + 16) * (1 - v * v);
        }

        protected override void Draw(double seconds)
        {
            double t = 0;
            for (int i = 0; i < RoundPixel(seconds * 120); i++) t += 1.0 / 120;
            if (t >= Cover && t < Smoulder) Rect(0, 0, Width, Height, ink);
            else if (t < Open + 0.25) DrawFront(t);
            if (!full) return;
            particles.Advance(seconds);
            particles.Draw(painter);
        }

        private void DrawFront(double t)
        {
            bool closing = t < Cover;
            Field field = closing ? data.Closing : data.Opening;
            double threshold = Threshold(field, closing, t);
            double f = Unit((t - (Cover - 0.15)) / (Cover - (Cover - 0.15)));
            double fade = closing ? 1 - f * f * (3 - 2 * f) : 1;
            for (int j = 0; j < 64; j++)
            {
                double q = j / 63.0;
                flicker[j] = (float)(0.75 + 0.25 * Sin(t * 7 + q * 9));
                heatShift[j] = (float)(0.3 * Sin(t * 5.5 + q * 11));
                twinkle[j] = Sin(t * 13 + q * 40) > -0.5;
            }
            double u = Unit((t - Smoulder) / (Pop - Smoulder)), radius = 5 + 17 * u;
            double glow = t < Smoulder ? 0 : t < Pop ? 0.3 + 0.7 * u : 1 - (t - Pop) / 0.3;
            int lo = field.Below(threshold - (closing ? 33 : 48));
            int hi = field.Below(Max(threshold + (closing ? 48 : 33), glow > 0 ? data.Opening.Low + radius : -1e9));
            length = 0;
            // Only retained flecks still need shading deep inside the opaque cover.
            for (int j = closing ? 0 : hi; j < (closing ? lo : Area); j++)
            {
                int i = field.Order[j];
                if (data.Fleck[i] != 0) Shade(i, field, threshold, closing, fade, radius, glow);
                else painter.Dot(i % Width, i / Width, ink);
            }
            for (int j = lo; j < hi; j++) Shade(field.Order[j], field, threshold, closing, fade, radius, glow);
            for (int j = 0; j < length; j++)
            {
                int i = line[j], x = i % Width, y = i / Width;
                double down = closing ? -field.NormalY[i] : field.NormalY[i];
                if (PixelFxRandom.At(x, y >> 3, data.Seed + 51) > 0.12 + 0.6 * Max(0, down)) continue;
                int n = (x * 7 + (y >> 4) * 131) % 977;
                double heat = data.Heat[i];
                double leap = 1 + Max(0, FireDrawing.Noise(t * 2.6 + n * 3.1, n + 70) - 0.5) * 1.8;
                double h = (5 + 7 * PixelFxRandom.At(x, 1, data.Seed + 53))
                    * (0.6 + 0.4 * FireDrawing.Noise(t * 3.3 + n * 1.7, n))
                    * (0.6 + 0.6 * heat) * leap * fade * (down > 0 ? 0.65 + 0.5 * down : 0.5);
                if (h >= 1.5) Tongue(x + 0.5, y + 1, h, (1.1 + 0.7 * heat) * (0.8 + h / 16),
                    FireDrawing.Noise(t * 2.2 + n, n + 40) * 1.5, t, n);
            }
        }

        private void Shade(int i, Field field, double threshold, bool closing, double fade, double radius, double glow)
        {
            int x = i % Width, y = i / Width, phase = data.Phase[i];
            double value = field.Value[i], e = closing ? threshold - value : value - threshold;
            double distance = e * field.Scale[i];
            if (e < 0)
            {
                if (closing && distance > -2.5) painter.BlendPixel(x, y, scorch, 0.5 * (1 + distance / 2.5));
                double halo = Max(0, 1 + e / 24), pool = 1 + e / 48;
                painter.Light(x, y, warm, (0.3 * halo * halo + 0.12 * pool * pool) * flicker[phase]);
                return;
            }
            double heat = Unit((double)data.Heat[i] + heatShift[phase]);
            double thickness = 0.6 + 0.6 * heat, u = distance / thickness;
            if (u < 6.4)
            {
                if (u < 0.9) line[length++] = i;
                int color = u < 0.9 ? (heat > 0.6 ? 8 : 7) : u < 1.7 ? 6 : u < 2.4 ? 5 : u < 3.1 ? 4
                    : u < 3.8 ? 3 : u < 4.6 ? 2 : u < 5.5 ? 1 : 0;
                painter.Dot(x, y, colors[color]);
                if (u < 4.6) painter.Light(x, y, warm, 0.45 * (1 - u / 4.6) * (0.7 + 0.3 * heat));
                return;
            }
            if (glow > 0 && value < data.Opening.Low + radius)
            {
                double power = (1 - (value - data.Opening.Low) / radius) * glow * (0.7 + 0.6 * heat);
                if (data.Vein[i] < 0.04 + 0.08 * power)
                {
                    painter.Dot(x, y, colors[power > 0.95 ? 6 : power > 0.75 ? 5 : power > 0.55 ? 4
                        : power > 0.38 ? 3 : power > 0.22 ? 2 : 1]);
                    painter.Light(x, y, warm, 0.4 * power);
                    return;
                }
                painter.Light(x, y, warm, 0.2 * power * power);
            }
            double fleck = data.Fleck[i] * (0.8 + 0.4 * heat);
            if (fleck > 0 && distance < fleck)
            {
                double v = (distance - 6.4 * thickness) / Max(1, fleck - 6.4 * thickness);
                if (v < 1 && twinkle[(phase * 5) & 63] && !(fade < 1 && fade <= data.Jitter[i] / 1.5 + 0.5))
                {
                    painter.Dot(x, y, colors[v < 0.3 ? 4 : v < 0.55 ? 3 : v < 0.8 ? 2 : 1]);
                    painter.Light(x, y, warm, 0.3 * (1 - v));
                    return;
                }
            }
            if (e < 22) painter.Light(x, y, warm, 0.2 * Pow(1 - e / 22, 2));
            painter.Dot(x, y, u - 6.4 < 1.6 * thickness + data.Jitter[i] ? charred : ink);
        }

        private void Tongue(double x, double y, double h, double w, double sway, double t, int n)
        {
            foreach (var layer in Layers)
            {
                double height = h * layer.Height;
                for (int r = 0; r <= height; r++)
                {
                    double u = r / Max(1, height);
                    double half = w * layer.Width * Pow(1 - u, 0.85) * Min(1, (r + 1.5) / 3.5)
                        + FireDrawing.Noise(t * 9 + r * 0.45, n) * 0.5;
                    if (half < 0.3) continue;
                    double cx = x + sway * u * u * layer.Height + FireDrawing.Noise(t * 4 + r * 0.2, n + 7) * u * 1.1;
                    for (int col = RoundPixel(cx - half); col <= RoundPixel(cx + half); col++)
                        painter.Dot(col, RoundPixel(y - r), colors[layer.Color]);
                }
            }
        }
    }
}
