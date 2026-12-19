using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SoulRiseEffect
    {
        private struct Cell
        {
            internal uint Ink;
            internal int Tone;
        }

        private Cell[] body = Array.Empty<Cell>();
        private (int X, int Y)[] rim = Array.Empty<(int, int)>();
        private int rimCount, left, top, columns, rows, waist, maskVersion = -1;
        private Matrix4x4 lastTransform;

        private bool Covered(int x, int y) =>
            (uint)x < columns && (uint)y < rows && body[y * columns + x].Ink != 0;

        private void RefreshBody()
        {
            if (mask == null) return;
            var matrix = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            if (maskVersion == mask.Version && lastTransform.Equals(matrix)) return;
            maskVersion = mask.Version;
            lastTransform = matrix;
            // Particles start on the projected rim, so a new sprite or projection needs a fresh replay.
            if (time > 0) Advance(0);
            rimCount = 0;
            if (!mask.TryProject(matrix, out var projection)) return;
            var bounds = projection.Bounds();
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < -OriginY ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return;
            left = bounds.xMin;
            top = bounds.yMin;
            columns = bounds.width;
            rows = bounds.height;
            waist = Round(rows * 0.6);
            if (body.Length < columns * rows) body = new Cell[columns * rows];
            int capacity = (columns + 2) * (rows + 2);
            if (rim.Length < capacity) rim = new (int, int)[capacity];

            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
            {
                var color = projection.Sample(left + x + 0.5, top + y + 0.5);
                ref var cell = ref body[y * columns + x];
                cell.Ink = color.a == 0 ? 0 : Rgb(color.r, color.g, color.b);
                double luma = (0.299 * color.r + 0.587 * color.g + 0.114 * color.b) / 255;
                cell.Tone = 3 + Min(2, (int)(luma * 3.6));
            }

            // The inner edge is white. The outer edge supplies the ordered spawn sites, including holes.
            for (int y = -1; y <= rows; y++)
            for (int x = -1; x <= columns; x++)
            {
                bool a = Covered(x - 1, y), b = Covered(x + 1, y);
                bool c = Covered(x, y - 1), d = Covered(x, y + 1);
                if (Covered(x, y))
                {
                    if (!(a && b && c && d)) body[y * columns + x].Tone = 6;
                }
                else if (a || b || c || d) rim[rimCount++] = (x, y);
            }
        }

        private void DrawBody()
        {
            if (rimCount == 0) return;
            if (timeline.ActorMask == null && timeline.PreviewActor)
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                    if (Covered(x, y)) painter.Dot(left + x, top + y, body[y * columns + x].Ink);
            if (time < Leave + 0.3)
            {
                double k = time < Leave ? time / Leave : 1 - (time - Leave) / 0.3;
                int frame = (int)Floor(time * 30);
                for (int i = 0; i < rimCount; i++)
                {
                    var cell = rim[i];
                    if (PixelFxRandom.At(cell.X, cell.Y, frame) < 0.25 + 0.7 * k)
                        painter.Dot(left + cell.X, top + cell.Y, k > 0.7 ? White : colors[5]);
                }
                painter.Glow(0, -19, 26, colors[4], 0.45 * k);
            }
            double dim = Smooth(Leave, Leave + 0.6) * (1 - Smooth(Gone, 3.2 - 0.1));
            if (dim <= 0) return;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++)
                if (Covered(x, y)) painter.BlendPixel(left + x, top + y, Shadow, 0.45 * dim);
        }

        private void DrawSoul()
        {
            double progress = Progress, stretch = 1 + 0.22 * progress;
            double melt = Smooth(Leave + 0.1, Leave + 0.9), thin = Smooth(Peak - 0.25, Gone);
            double y0 = top * stretch - height * progress, sx = 1 - 0.12 * (stretch - 1) * 4;
            int tail = Round(10 * melt);
            double fade = Clamp((time - Leave) / 0.15);
            int last = (int)Ceiling(y0 + (rows + tail) * stretch);
            // Work backwards from each destination pixel so a stretched silhouette has no gaps.
            for (int y = (int)Floor(y0); y <= last; y++)
            {
                int row = (int)Floor((y + 0.5 - y0) / stretch);
                if (row < 0) continue;
                double k = row >= waist ? (row - waist + 1.0) / Max(1, rows - waist + tail) : 0;
                double narrow = 1 - k * melt * 0.95;
                if (narrow <= 0.05) continue;
                double center = Sway(row) + Sin(row * 0.7 - time * 8) * 2 * k * melt;
                double alpha = (1 - k * 0.45) * fade;
                int start = (int)Floor(center + Min(-columns / 2.0, left) - 4);
                int end = (int)Ceiling(center + Max(columns / 2.0, left + columns) + 4);
                for (int x = start; x <= end; x++)
                {
                    int col = (int)Floor((x + 0.5 - center) / (sx * narrow) - left);
                    if (thin > 0 && row / (double)(rows + tail) >
                        1 - thin * 1.25 + 0.25 * PixelFxRandom.At(col, row, 5) - 0.1) continue;
                    int tone;
                    if (row < rows)
                    {
                        if (!Covered(col, row)) continue;
                        tone = body[row * columns + col].Tone;
                    }
                    else
                    {
                        double wisp = (1 - (row - rows) / (double)Max(1, tail)) * 3.2 * melt;
                        double distance = Abs(x + 0.5 - center);
                        if (distance > wisp) continue;
                        tone = distance > wisp - 1 ? 5 : 4;
                    }
                    if (time < Leave + 0.07) painter.Dot(x, y, tone >= 6 ? colors[5] : White);
                    else if (tone >= 5) painter.Dot(x, y, tone >= 6 ? White : colors[5], Min(1, alpha * 1.3));
                    else painter.BlendPixel(x, y, colors[tone], alpha * 0.7);
                }
            }
            double cy = y0 + rows * stretch * 0.45;
            painter.Glow(Sway(10), cy, 30, colors[4], 0.42 * fade * (1 - thin));
            painter.Glow(Sway(10), cy - 6, 14, colors[5], 0.3 * fade * (1 - thin));
        }
    }
}
