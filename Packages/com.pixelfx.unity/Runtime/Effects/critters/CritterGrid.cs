using System;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/_lib.js. See NOTICE.txt.
    // A local cell grid allows a single outline around overlapping body parts.
    internal sealed class CritterGrid
    {
        private readonly int left, top, width, height;
        private readonly uint[] ink, original;
        private readonly float[] opacity;
        private readonly byte[] tags, depths;

        internal CritterGrid(int left, int top, int width, int height)
        {
            this.left = left;
            this.top = top;
            this.width = width;
            this.height = height;
            ink = new uint[width * height];
            original = new uint[ink.Length];
            opacity = new float[ink.Length];
            tags = new byte[ink.Length];
            depths = new byte[ink.Length];
        }

        internal void Clear()
        {
            Array.Clear(ink, 0, ink.Length);
            Array.Clear(tags, 0, tags.Length);
        }

        private int Index(double x, double y)
        {
            int col = (int)Floor(x) - left, row = (int)Floor(y) - top;
            return (uint)col < width && (uint)row < height ? row * width + col : -1;
        }

        internal void Set(double x, double y, uint color, double alpha = 1, byte tag = 0)
        {
            int i = Index(x, y);
            if (i < 0 || color == 0) return;
            ink[i] = color;
            opacity[i] = (float)alpha;
            tags[i] = tag;
        }

        internal void Ellipse(double x, double y, double rx, double ry, uint color, double alpha = 1) =>
            Ellipse(x, y, rx, ry, color, static (_, _, c) => c, alpha);

        internal void Ellipse<T>(double x, double y, double rx, double ry, T state,
            Func<double, double, T, uint> shade, double alpha = 1)
        {
            if (rx <= 0 || ry <= 0) return;
            for (int py = (int)Floor(y - ry); py <= y + ry; py++)
            for (int px = (int)Floor(x - rx); px <= x + rx; px++)
            {
                double nx = (px + 0.5 - x) / rx, ny = (py + 0.5 - y) / ry;
                if (nx * nx + ny * ny <= 1) Set(px, py, shade(nx, ny, state), alpha);
            }
        }

        internal void Line(double x0, double y0, double x1, double y1, uint color, double alpha = 1) =>
            Line(x0, y0, x1, y1, color, static (_, c) => c, alpha);

        internal void Line<T>(double x0, double y0, double x1, double y1, T state,
            Func<double, T, uint> shade, double alpha = 1)
        {
            double dx = x1 - x0, dy = y1 - y0;
            int n = Max(1, (int)Ceiling(Max(Abs(dx), Abs(dy))));
            for (int i = 0; i <= n; i++)
                Set(x0 + dx * i / n, y0 + dy * i / n, shade((double)i / n, state), alpha);
        }

        internal void Tube<T>((double x, double y)[] points, T state, Func<double, T, double> radius,
            Func<double, double, T, uint> shade, double alpha = 1)
        {
            for (int i = 1; i < points.Length; i++)
            {
                var a = points[i - 1];
                double dx = points[i].x - a.x, dy = points[i].y - a.y, length = Max(1, Sqrt(dx * dx + dy * dy));
                for (double s = 0; s <= length; s += 0.5)
                {
                    double u = (i - 1 + s / length) / (points.Length - 1), r = radius(u, state);
                    double x = a.x + dx * s / length, y = a.y + dy * s / length;
                    if (r < 0.75)
                    {
                        Set(x, y, shade(u, 0, state), alpha);
                        continue;
                    }
                    for (int py = (int)Floor(y - r); py <= y + r; py++)
                    for (int px = (int)Floor(x - r); px <= x + r; px++)
                    {
                        double vx = px + 0.5 - x, vy = py + 0.5 - y, d = Sqrt(vx * vx + vy * vy) / r;
                        if (d <= 1) Set(px, py, shade(u, d, state), alpha);
                    }
                }
            }
        }

        internal void Polygon((double x, double y)[] points, uint color, double alpha = 1) =>
            Polygon(points, color, static (_, _, c) => c, alpha);

        internal void Polygon<T>((double x, double y)[] points, T state,
            Func<double, double, T, uint> shade, double alpha = 1)
        {
            double x0 = double.PositiveInfinity, x1 = double.NegativeInfinity, y0 = x0, y1 = x1;
            foreach (var p in points)
            {
                x0 = Min(x0, p.x);
                x1 = Max(x1, p.x);
                y0 = Min(y0, p.y);
                y1 = Max(y1, p.y);
            }
            for (int py = (int)Floor(y0); py <= y1; py++)
            for (int px = (int)Floor(x0); px <= x1; px++)
            {
                double x = px + 0.5, y = py + 0.5;
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    var a = points[i];
                    var b = points[j];
                    if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
                if (inside) Set(px, py, shade(x, y, state), alpha);
            }
        }

        // Four-neighbor distance to the outside, measured in cells and capped at the requested depth.
        internal void MeasureDepth(int limit = 4)
        {
            for (int i = 0; i < ink.Length; i++)
            {
                int x = i % width;
                int leftDepth = x == 0 ? 0 : depths[i - 1];
                int above = i < width ? 0 : depths[i - width];
                depths[i] = ink[i] == 0 ? (byte)0 : (byte)Min(limit, 1 + Min(leftDepth, above));
            }
            for (int i = ink.Length - 1; i >= 0; i--)
            {
                if (depths[i] < 2) continue;
                int right = i % width == width - 1 ? 0 : depths[i + 1];
                int below = i + width >= ink.Length ? 0 : depths[i + width];
                depths[i] = (byte)Min(depths[i], 1 + Min(right, below));
            }
        }

        internal int Depth(double x, double y)
        {
            int i = Index(x, y);
            return i < 0 ? 0 : depths[i];
        }

        internal void Outline(uint color, double alpha = 1) =>
            Outline(color, static (_, _, _, _, c) => c, alpha);

        internal void Outline<T>(T state, Func<int, int, int, int, T, uint> shade, double alpha = 1)
        {
            Array.Copy(ink, original, ink.Length);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                if (original[i] != 0) continue;
                bool l = x > 0 && original[i - 1] != 0, r = x + 1 < width && original[i + 1] != 0;
                bool u = y > 0 && original[i - width] != 0, d = y + 1 < height && original[i + width] != 0;
                if (!l && !r && !u && !d) continue;
                uint edge = shade(left + x, top + y, (l ? 1 : 0) - (r ? 1 : 0), (u ? 1 : 0) - (d ? 1 : 0), state);
                if (edge == 0) continue;
                ink[i] = edge;
                opacity[i] = (float)alpha;
                tags[i] = 255;
            }
        }

        internal void Recolor<T>(T state, Func<int, int, uint, float, byte, T, uint> shade)
        {
            for (int i = 0; i < ink.Length; i++)
                if (ink[i] != 0) ink[i] = shade(left + i % width, top + i / width, ink[i], opacity[i], tags[i], state);
        }

        internal void Draw(PixelPainter painter, double dx = 0, double dy = 0, double fade = 1, float? alpha = null)
        {
            int x0 = left + (int)Floor(dx + 0.5), y0 = top + (int)Floor(dy + 0.5);
            for (int i = 0; i < ink.Length; i++)
            {
                if (ink[i] == 0) continue;
                int x = x0 + i % width, y = y0 + i / width;
                double a = alpha ?? opacity[i];
                if (a >= 0.999) painter.Dot(x, y, ink[i], fade);
                else painter.BlendPixel(x, y, ink[i], a * fade);
            }
        }
    }
}
