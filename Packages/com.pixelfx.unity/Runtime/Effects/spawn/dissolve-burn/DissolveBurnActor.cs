using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Project spawn/_lib.js bodyOf onto the shared actor mask, retaining source colors.
    internal sealed partial class DissolveBurnEffect
    {
        private struct Cell
        {
            internal int X, Y;
            internal uint Ink;
            internal double Key;
            internal bool Gone;
        }

        private static readonly uint[] Charcoal = { Hex(0x100908), Hex(0x22130e), Hex(0x3a2016) };
        private Cell[] body = Array.Empty<Cell>();
        private bool[] covered = Array.Empty<bool>();
        private int count, remaining, left, top, width, height;

        protected override void ResetEmission()
        {
            count = remaining = 0;
            flash = 0;
            if (mask == null || !mask.TryProject(transform, out var projection)) return;
            var bounds = projection.Bounds();
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < -OriginY ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return;

            left = bounds.xMin;
            top = bounds.yMin;
            width = bounds.width;
            height = bounds.height;
            int size = width * height;
            if (covered.Length < size)
            {
                covered = new bool[size];
                body = new Cell[size];
            }
            // Emission order follows the source scan, so a seek consumes the same random draws.
            for (int my = 0; my < height; my++)
            for (int mx = 0; mx < width; mx++)
            {
                var c = projection.Sample(left + mx + 0.5, top + my + 0.5);
                covered[my * width + mx] = c.a != 0;
                if (c.a == 0) continue;
                body[count++] = new Cell { X = left + mx, Y = top + my, Ink = Rgb(c.r, c.g, c.b) };
            }
            remaining = count;
            for (int i = 0; i < count; i++)
            {
                ref var cell = ref body[i];
                int x = cell.X - left, y = cell.Y - top;
                bool edge = !On(x - 1, y) || !On(x + 1, y) || !On(x, y - 1) || !On(x, y + 1);
                cell.Key = (height - 1 - y) / (double)height + 0.08 * (PixelFxRandom.At(x, y, 3) - 0.5)
                    + 0.06 * FireDrawing.Noise(x * 0.35, 4) - (edge ? 0.02 : 0);
            }
        }

        private bool On(int x, int y) => (uint)x < width && (uint)y < height && covered[y * width + x];

        private void DrawBody(double front)
        {
            int frame = (int)Floor(time * 30);
            var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
            Color32 tint = actor == null ? Color.white : actor.color;
            for (int i = 0; i < count && remaining > 0; i++)
            {
                ref var b = ref body[i];
                if (b.Gone) continue;
                int x = b.X - left, y = b.Y - top;
                double d = b.Key - front;
                uint ink;
                if (d < 0.025) ink = PixelFxRandom.At(x, y, frame) < 0.35 ? White : colors[6];
                else if (d < 0.05) ink = PixelFxRandom.At(x, y, frame + 7) < 0.5 ? colors[5] : colors[4];
                else if (d < 0.11)
                    ink = PixelFxRandom.At(x, y, 13) < 0.15 && PixelFxRandom.At(x, frame, 2) < 0.6
                        ? colors[3] : Charcoal[d < 0.075 ? 0 : 1];
                else
                {
                    ink = Rgb((Channel(b.Ink, 0) * tint.r + 127) / 255, (Channel(b.Ink, 8) * tint.g + 127) / 255,
                        (Channel(b.Ink, 16) * tint.b + 127) / 255);
                    if (d < 0.16) ink = Mix(ink, Charcoal[2], 0.6);
                    else if (d < 0.26) ink = Mix(ink, colors[2], 0.18);
                }
                if (tint.a == 255) painter.Dot(b.X, b.Y, ink);
                else painter.BlendPixel(b.X, b.Y, ink, tint.a / 255.0);
            }
        }

        private void DrawSeam(double front)
        {
            if (front <= -0.02 || front >= 1.05) return;
            double y = Row(front), k = 1 - Smooth(0.95, 1.05, front);
            int row = Min(height - 1, Max(0, Round(y - top)));
            for (int i = 0; i < 6; i++)
            {
                double x = -9 + i * 3.6 + PixelFxRandom.At(i, 1) * 1.5;
                if (!On(Round(x - left), row)) continue;
                int seed = i * 13;
                double rise = 0.6 + 0.6 * (FireDrawing.Noise(time * 2.6 + seed, seed) * 0.5 + 0.5);
                double h = (6 + PixelFxRandom.At(i, 2) * 6) * k * rise * Smooth(-0.02, 0.06, front);
                if (h >= 1) DrawFlame(x, y + 1, h, seed);
            }
            double flicker = 0.85 + 0.15 * FireDrawing.Noise(time * 11, 9);
            painter.GlowLine(-11, y, 11, y, 9, colors[4], 0.45 * k);
            painter.Glow(0, y - 6, 56, colors[4], 0.38 * k * flicker);
            painter.Glow(0, y - 2, 18, colors[5], 0.28 * k * flicker);
        }

        private static readonly (double Width, double Height)[] FlameLayers =
            { (1, 1), (0.7, 0.8), (0.45, 0.6), (0.25, 0.35) };

        private void DrawFlame(double x, double y, double h, int seed)
        {
            for (int layer = 0; layer < FlameLayers.Length; layer++)
            {
                var scale = FlameLayers[layer];
                double length = h * scale.Height;
                for (int r = 0; r <= length; r++)
                {
                    double u = r / Max(1, length);
                    double half = 1.8 * scale.Width * Pow(1 - u, 0.9) + FireDrawing.Noise(time * 9 + r * 0.5, seed) * 0.4;
                    if (half < 0.3) continue;
                    double center = x + FireDrawing.Noise(time * 4 + r * 0.25, seed + 7) * u * 1.6;
                    for (int px = Round(center - half); px <= Round(center + half); px++)
                        painter.Dot(px, Round(y - r), colors[3 + layer]);
                }
            }
        }
    }
}
