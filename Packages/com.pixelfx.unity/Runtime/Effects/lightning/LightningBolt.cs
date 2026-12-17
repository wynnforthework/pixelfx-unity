using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/_lib.js. Bolt geometry and inking adapted
    // from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class LightningBolt
    {
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly int width, height, originX, originY;
        private readonly List<(double X, double Y)> points = new List<(double, double)>(128);
        private readonly List<(int Start, int End, double Weight)> paths = new List<(int, int, double)>(16);
        private readonly byte[] levels;
        private readonly List<int> touched = new List<int>(512);

        internal LightningBolt(PixelPainter painter, uint[] colors, int width, int height, int originX, int originY)
        {
            this.painter = painter;
            this.colors = colors;
            this.width = width;
            this.height = height;
            this.originX = originX;
            this.originY = originY;
            levels = new byte[width * height];
        }

        internal void Zigzag(ref PixelFxRandom random, double x0, double y0, double x1, double y1,
            double jag, double forks)
        {
            points.Clear();
            paths.Clear();
            AddPath(ref random, x0, y0, x1, y1, jag, forks, 1, 0);
        }

        private static double Length(double dx, double dy) => Sqrt(dx * dx + dy * dy);

        private void AddPath(ref PixelFxRandom random, double x0, double y0, double x1, double y1,
            double jag, double forks, double weight, int depth)
        {
            double length = Length(x1 - x0, y1 - y0), offset = length * jag;
            int start = points.Count, segments = 1;
            while (segments < 1 + length / 3) segments *= 2;
            int end = start + segments;
            points.Add((x0, y0));
            for (int i = 1; i < segments; i++) points.Add(default);
            points.Add((x1, y1));

            // Fill each subdivision left to right, preserving the JS random stream.
            for (int step = segments; step > 1; step /= 2)
            {
                for (int i = start; i < end; i += step)
                {
                    var a = points[i];
                    var b = points[i + step];
                    double dx = b.X - a.X, dy = b.Y - a.Y, span = Length(dx, dy);
                    if (span == 0) span = 1;
                    double displacement = random.Range(-offset, offset);
                    points[i + step / 2] = ((a.X + b.X) / 2 - dy / span * displacement,
                        (a.Y + b.Y) / 2 + dx / span * displacement);
                }
                offset *= 0.52;
            }
            paths.Add((start, end, weight));
            if (depth >= 2) return;
            int count = segments + 1;
            double chance = forks / (1 + depth) / Max(4, count / 6.0);
            for (int i = 2; i < count - 3; i++)
            {
                if (random.Range(0, 1) >= chance) continue;
                var a = points[start + i];
                var b = points[start + i + 3];
                double angle = Atan2(b.Y - a.Y, b.X - a.X)
                    + (random.Range(0, 1) < 0.5 ? -1 : 1) * random.Range(0.35, 0.9);
                double size = (length - i / (double)count * length) * random.Range(0.25, 0.55);
                AddPath(ref random, a.X, a.Y, a.X + Cos(angle) * size, a.Y + Sin(angle) * size,
                    jag * 1.1, forks, weight * 0.55, depth + 1);
            }
        }

        // Accumulate the brightest ink at crossings so a fork cannot cover the core.
        private void Mark(double x, double y, byte level)
        {
            int col = (int)Floor(x) + originX, row = (int)Floor(y) + originY;
            if ((uint)col >= width || (uint)row >= height) return;
            int index = row * width + col;
            if (levels[index] == 0) touched.Add(index);
            if (levels[index] < level) levels[index] = level;
        }

        private void Stamp(double x, double y, double radius, byte level)
        {
            if (radius <= 0.5)
            {
                Mark(x + 0.5, y + 0.5, level);
                return;
            }
            for (int py = (int)Floor(y - radius); py <= Ceiling(y + radius); py++)
            for (int px = (int)Floor(x - radius); px <= Ceiling(x + radius); px++)
            {
                double dx = px + 0.5 - x, dy = py + 0.5 - y;
                if (dx * dx + dy * dy <= radius * radius) Mark(px, py, level);
            }
        }

        private void Flush(uint halo, uint fork, uint body, uint core, double haloAlpha = 1)
        {
            foreach (int index in touched)
            {
                byte level = levels[index];
                levels[index] = 0;
                uint color = level == 1 ? halo : level == 2 ? fork : level == 3 ? body : core;
                painter.Dot(index % width - originX, index / width - originY, color, level == 1 ? haloAlpha : 1);
            }
            touched.Clear();
        }

        internal void Crackle(double power, double light)
        {
            if (power <= 0.02) return;
            DrawPaths(power, light, 1, true);
            Flush(colors[3], colors[5], colors[5], colors[7], Min(1, (power - 0.45) * 1.6));
        }

        internal void Stroke(double power, double scale, bool flash)
        {
            if (power <= 0.02) return;
            DrawPaths(power, 0.5, scale, false);
            if (flash) Flush(colors[3], colors[6], colors[7], colors[7]);
            else Flush(colors[2], colors[4], colors[5], colors[7]);
        }

        private void DrawPaths(double power, double light, double scale, bool thin)
        {
            foreach (var path in paths)
            {
                bool trunk = path.Weight >= 1;
                if (!thin && !trunk && power < 0.5) continue;
                double halo = (trunk ? (power > 0.6 ? 2.1 : 1.6) : 1.1) * scale;
                double body = (trunk ? (power > 0.6 ? 1.3 : 0.8) : 0.5) * scale;
                double radius = thin ? (trunk ? 9 : 5) * (0.5 + power * 0.5) : (trunk ? 14 : 7) * scale;
                for (int i = path.Start; i < path.End; i++)
                {
                    var a = points[i];
                    var b = points[i + 1];
                    double dx = b.X - a.X, dy = b.Y - a.Y, length = Max(1, Length(dx, dy));
                    for (double d = 0; d <= length; d += 0.5)
                    {
                        double x = a.X + dx * d / length, y = a.Y + dy * d / length;
                        if (thin) MarkCrackle(x, y, power, path.Weight);
                        else
                        {
                            Stamp(x, y, halo, 1);
                            Stamp(x, y, body, trunk ? (byte)3 : (byte)2);
                            if (trunk && power > 0.3) Mark(x, y, 4);
                        }
                    }
                    if ((i - path.Start) % 3 == 0)
                        painter.Glow(a.X, a.Y, radius, colors[4], light * power * path.Weight);
                }
            }
        }

        private void MarkCrackle(double x, double y, double power, double weight)
        {
            if (power > 0.45 && weight >= 1)
            {
                Mark(x + 1.5, y, 1);
                Mark(x - 1.5, y, 1);
                Mark(x, y + 1.5, 1);
                Mark(x, y - 1.5, 1);
            }
            if (power > 0.25 && weight > 0.4)
            {
                Mark(x + 1, y, 2);
                Mark(x, y + 1, 2);
            }
            Mark(x, y, weight >= 1 && power > 0.3 ? (byte)4 : (byte)3);
        }
    }
}
