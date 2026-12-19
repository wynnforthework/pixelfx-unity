using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.TransitionPolygon;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/shatter-wipe.js. Both sides of a fracture share the same polyline.
    internal sealed partial class ShatterWipeEffect
    {
        private struct Crack
        {
            internal int X, Y, Order;
            internal double Start;
        }

        private sealed class Cell
        {
            internal readonly Point[] Points, Projected;
            internal readonly double X, Y, Distance, Radius, Release;

            internal Cell(Point[] points, double x, double y, double distance, double radius, double delay)
            {
                Points = points;
                Projected = new Point[points.Length];
                X = x;
                Y = y;
                Distance = distance;
                Radius = radius;
                Release = Break + distance / 520 + delay;
            }
        }

        private static double Length(double x, double y) => Sqrt(x * x + y * y);

        private sealed class Pattern
        {
            private const int Rays = 13;
            private static readonly int[] Ring = { 0, 9, 21, 37, 58, 86, 122, 168, 232 };
            internal readonly double X, Y;
            internal readonly List<Crack> Cracks = new List<Crack>(10000);
            internal readonly List<Cell> Cells = new List<Cell>(96);
            internal readonly PixelFxRandom RandomAfterPattern;
            private PixelFxRandom random;

            internal Pattern(int seed)
            {
                random = new PixelFxRandom(seed);
                X = Width * random.Range(0.4, 0.6);
                Y = Height * random.Range(0.36, 0.54);
                var angles = new double[Rays];
                var speeds = new double[Rays];
                for (int i = 0; i < Rays; i++) angles[i] = (i + random.Range(-0.3, 0.3)) / Rays * (2 * PI);
                for (int i = 0; i < Rays; i++) speeds[i] = random.Range(800, 1300);
                int n = Ring.Length;
                var v = new Point[Rays, n];
                for (int i = 0; i < Rays; i++)
                {
                    v[i, 0] = new Point(X, Y);
                    for (int j = 1; j < n; j++)
                    {
                        double r = Ring[j] * random.Range(0.84, 1.16), a = angles[i] + random.Range(-0.07, 0.07);
                        v[i, j] = new Point(X + Cos(a) * r, Y + Sin(a) * r);
                    }
                }
                var rays = new Point[Rays, n - 1][];
                var rings = new Point[Rays, n][];
                var keep = new bool[Rays, n];
                for (int i = 0; i < Rays; i++)
                for (int j = 0; j < n - 1; j++) rays[i, j] = Jag(v[i, j], v[i, j + 1]);
                for (int i = 0; i < Rays; i++)
                for (int j = 1; j < n; j++) rings[i, j] = Jag(v[i, j], v[(i + 1) % Rays, j]);
                for (int i = 0; i < Rays; i++)
                for (int j = 0; j < n; j++) keep[i, j] = j <= 2 || j == n - 1 || random.Range(0, 1) < 0.78 - 0.07 * j;

                for (int i = 0; i < Rays; i++)
                for (int j = 0; j < n - 1; j++) Trace(rays[i, j], X, Y, Strike, speeds[i]);
                for (int i = 0; i < Rays; i++)
                for (int j = 1; j < n - 1; j++)
                {
                    if (!keep[i, j]) continue;
                    int next = (i + 1) % Rays;
                    var a = v[i, j];
                    var b = v[next, j];
                    double start = Max(Strike + Length(a.X - X, a.Y - Y) / speeds[i],
                        Strike + Length(b.X - X, b.Y - Y) / speeds[next]) + random.Range(0.02, 0.07);
                    Trace(rings[i, j], a.X, a.Y, start, 420);
                }
                Cracks.Sort((a, b) => a.Start == b.Start ? a.Order.CompareTo(b.Order) : a.Start.CompareTo(b.Start));

                var points = new List<Point>(64);
                for (int i = 0; i < Rays; i++)
                for (int j = 0, end; j < n - 1; j = end + 1)
                {
                    end = j;
                    while (!keep[i, end + 1]) end++;
                    points.Clear();
                    points.Add(v[i, j]);
                    for (int k = j; k <= end; k++) Append(points, rays[i, k], false);
                    Append(points, rings[i, end + 1], false);
                    for (int k = end; k >= j; k--) Append(points, rays[(i + 1) % Rays, k], true);
                    if (j != 0) Append(points, rings[i, j], true);
                    points.RemoveAt(points.Count - 1);
                    AddCell(points);
                }
                RandomAfterPattern = random;
            }

            private static void Append(List<Point> points, Point[] edge, bool reverse)
            {
                for (int i = 1; i < edge.Length; i++) points.Add(edge[reverse ? edge.Length - 1 - i : i]);
            }

            private Point[] Jag(Point a, Point b)
            {
                double dx = b.X - a.X, dy = b.Y - a.Y, length = Length(dx, dy);
                if (length == 0) length = 1;
                int n = length > 18 ? 2 : 1;
                var points = new Point[n + 2];
                points[0] = a;
                for (int k = 1; k <= n; k++)
                {
                    double u = k / (double)(n + 1) + random.Range(-0.08, 0.08);
                    double off = random.Range(-1, 1) * Min(3, length * 0.07);
                    points[k] = new Point(a.X + dx * u - dy / length * off, a.Y + dy * u + dx / length * off);
                }
                points[n + 1] = b;
                return points;
            }

            private void Trace(Point[] points, double originX, double originY, double start, double speed)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    var a = points[i - 1];
                    double dx = points[i].X - a.X, dy = points[i].Y - a.Y;
                    int steps = (int)Ceiling(Length(dx, dy) * 2);
                    for (int s = 0; s < steps; s++)
                    {
                        double x = a.X + dx * s / steps, y = a.Y + dy * s / steps;
                        if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                        Cracks.Add(new Crack { X = (int)x, Y = (int)y, Order = Cracks.Count,
                            Start = start + Length(x - originX, y - originY) / speed });
                    }
                }
            }

            private void AddCell(List<Point> points)
            {
                double left = double.PositiveInfinity, top = left, right = double.NegativeInfinity, bottom = right;
                foreach (var p in points)
                {
                    left = Min(left, p.X);
                    top = Min(top, p.Y);
                    right = Max(right, p.X);
                    bottom = Max(bottom, p.Y);
                }
                if (right < 0 || bottom < 0 || left >= Width || top >= Height) return;
                double x = (Max(0, left) + Min(Width, right)) / 2, y = (Max(0, top) + Min(Height, bottom)) / 2;
                Cells.Add(new Cell(points.ToArray(), x, y, Length(x - X, y - Y),
                    Length(right - left, bottom - top) / 2, random.Range(0, 0.04)));
            }
        }
    }
}
