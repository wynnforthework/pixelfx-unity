using System.Collections.Generic;
using UnityEngine;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/_lib.js. Bolt geometry and inking adapted
    // from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class LightningBolt
    {
        internal static readonly uint[] Volt =
            { 0x120a33, 0x2a1b78, 0x4630c0, 0x5a62f0, 0x58a6ff, 0x9ed8ff, 0xe4f6ff, 0xffffff };

        internal static Color[] DefaultSparkPalette() => new Color[]
        {
            new Color32(0xff, 0xff, 0xff, 255), new Color32(0xc8, 0xf8, 0xff, 255),
            new Color32(0x7f, 0xf3, 0xff, 255), new Color32(0x1a, 0xb8, 0xe6, 255)
        };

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

        internal void Bowed(ref PixelFxRandom random, double x0, double y0, double x1, double y1,
            double bow, double jag, double forks)
        {
            double length = Length(x1 - x0, y1 - y0);
            if (length == 0) length = 1;
            double mx = (x0 + x1) / 2 - (y1 - y0) / length * bow + random.Range(-2, 2);
            double my = (y0 + y1) / 2 + (x1 - x0) / length * bow;
            Zigzag(ref random, x0, y0, mx, my, jag, forks);
            int second = paths.Count;
            AddPath(ref random, mx, my, x1, y1, jag, forks, 1, 0);

            // Join the trunks without repeating the midpoint. Forks can lie between
            // the two spans in the point buffer, so preserve their original indices.
            var left = paths[0];
            var right = paths[second];
            int start = points.Count;
            for (int i = left.Start; i <= left.End; i++) points.Add(points[i]);
            for (int i = right.Start + 1; i <= right.End; i++) points.Add(points[i]);
            paths[0] = (start, points.Count - 1, 1);
            paths.RemoveAt(second);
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

        // Reconstruct a spark at any point in the loop, including its floor bounces.
        internal void DrawSpark(double x, double y, double vx, double vy, double age, double life, uint[] sparks)
        {
            const double step = 1.0 / 120;
            for (double t = 0; t < age; t += step)
            {
                double dt = Min(step, age - t);
                vy += 950 * 0.45 * dt;
                vx -= vx * 2.2 * dt;
                vy -= vy * 2.2 * dt;
                x += vx * dt;
                double next = y + vy * dt;
                if (vy > 0 && y <= 0 && next >= 0)
                {
                    vy *= -0.45;
                    vx *= 0.7;
                    y = -0.25;
                }
                else y = next;
            }
            double speed = Sqrt(vx * vx + vy * vy);
            if (speed == 0) speed = 1;
            double k = 1 - age / life, length = Min(9, 1 + speed * 0.022);
            double dx = vx / speed * length, dy = vy / speed * length;
            uint head = k > 0.6 ? sparks[0] : k > 0.3 ? sparks[1] : sparks[2];
            painter.Line(x - dx, y - dy, x - dx * 0.4, y - dy * 0.4, k > 0.5 ? head : sparks[3]);
            painter.Line(x - dx * 0.45, y - dy * 0.45, x, y, head);
            painter.Glow(x, y, 3, head, 0.45 * k);
        }

        // Save a seeded channel once. A strike can reuse its trunk for later
        // flashes while the same rasterizer handles short-lived ground arcs.
        internal readonly struct Path
        {
            internal readonly (double X, double Y)[] Points;
            internal readonly double Weight;

            internal Path((double X, double Y)[] points, double weight)
            {
                Points = points;
                Weight = weight;
            }
        }

        internal Path[] CapturePaths(double maxX, double top, double bottom)
        {
            var result = new List<Path>(paths.Count);
            foreach (var path in paths)
            {
                int count = path.End - path.Start + 1;
                if (path.Weight < 1)
                {
                    count = 0;
                    for (int i = path.Start; i <= path.End; i++)
                    {
                        var p = points[i];
                        if (Abs(p.X) > maxX || p.Y < top || p.Y > bottom) break;
                        count++;
                    }
                    if (count < 4) continue;
                }
                var copy = new (double, double)[count];
                points.CopyTo(path.Start, copy, 0, count);
                result.Add(new Path(copy, path.Weight));
            }
            return result.ToArray();
        }

        internal void LoadPaths(Path[] source)
        {
            points.Clear();
            paths.Clear();
            foreach (var path in source)
            {
                int start = points.Count;
                points.AddRange(path.Points);
                paths.Add((start, points.Count - 1, path.Weight));
            }
        }

        internal void LoadTrunk((double X, double Y)[] source, int count)
        {
            points.Clear();
            paths.Clear();
            for (int i = 0; i < count; i++) points.Add(source[i]);
            paths.Add((0, count - 1, 1));
        }

        internal void Crackle(double power, double light)
        {
            if (power <= 0.02) return;
            DrawPaths(power, light, 1, true);
            Flush(colors[3], colors[5], colors[5], colors[7], Min(1, (power - 0.45) * 1.6));
        }

        internal void Stroke(double power, double scale, bool flash, double core = 0,
            double minY = double.NegativeInfinity, double light = 0.5)
        {
            if (power <= 0.02) return;
            DrawPaths(power, light, scale, false, core: core, minY: minY);
            if (flash) Flush(colors[3], colors[6], colors[7], colors[7]);
            else Flush(colors[2], colors[4], colors[5], colors[7]);
        }

        internal (double X, double Y) DrawLeader(double progress, double scale)
        {
            var trunk = paths[0];
            int count = trunk.End - trunk.Start + 1;
            int visible = Max(2, (int)Ceiling(count * progress));
            DrawPaths(1, 0.5, scale, false, visible);
            Flush(colors[2], colors[4], colors[5], colors[7]);
            return points[trunk.Start + (int)Floor(progress * (count - 1))];
        }

        internal void Trace(uint color, double alpha)
        {
            var trunk = paths[0];
            for (int i = trunk.Start; i < trunk.End; i++)
            {
                var a = points[i];
                var b = points[i + 1];
                painter.Line(a.X, a.Y, b.X, b.Y, color, alpha);
            }
        }

        private void DrawPaths(double power, double light, double scale, bool thin, int leaderPoints = 0,
            double core = 0, double minY = double.NegativeInfinity)
        {
            foreach (var path in paths)
            {
                bool trunk = path.Weight >= 1;
                if (!trunk && (leaderPoints > 0 || (!thin && power < 0.5))) continue;
                int end = leaderPoints > 0 ? Min(path.End, path.Start + leaderPoints - 1) : path.End;
                double halo = (trunk ? (power > 0.6 ? 2.1 : 1.6) : 1.1) * scale;
                double body = (trunk ? (power > 0.6 ? 1.3 : 0.8) : 0.5) * scale;
                double radius = thin ? (trunk ? 9 : 5) * (0.5 + power * 0.5) : (trunk ? 14 : 7) * scale;
                for (int i = path.Start; i < end; i++)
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
                            if (trunk && power > 0.3)
                            {
                                if (core > 0) Stamp(x, y, core, 4);
                                else Mark(x, y, 4);
                            }
                        }
                    }
                    if ((i - path.Start) % 3 == 0 && a.Y > minY)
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
