using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/_lib.js and ice/icicle-fall.js, solid ice faces.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IcicleFallEffect
    {
        private readonly struct Point
        {
            internal readonly double X, Y;
            internal Point(double x, double y) { X = x; Y = y; }
            public static implicit operator Point((double X, double Y) p) => new Point(p.X, p.Y);
        }

        private struct Pane
        {
            internal int First, Count, HitsLeft;
            internal double X, Y, Vx, Vy, Turn, Spin, Tilt, Tumble, RestTime, Crumble, Life;
            internal bool Rest;
        }

        // Each of four cuts adds at most one vertex to a convex triangle and doubles the part count.
        private const int MaxCorners = 7, MaxParts = 16;
        private readonly List<Pane> panes = new List<Pane>(MaxParts);
        private readonly Point[] vertices = new Point[MaxParts * MaxCorners], corners = new Point[MaxCorners];

        private static bool Inside(ReadOnlySpan<Point> polygon, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Point a = polygon[i], b = polygon[j];
                if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
                    inside = !inside;
            }
            return inside;
        }

        private static Point Centroid(ReadOnlySpan<Point> polygon, out double area)
        {
            double sum = 0, x = 0, y = 0;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Point a = polygon[j], b = polygon[i];
                double cross = a.X * b.Y - b.X * a.Y;
                sum += cross;
                x += (a.X + b.X) * cross;
                y += (a.Y + b.Y) * cross;
            }
            area = Abs(sum) * 0.5;
            if (Abs(sum) >= 1e-6) return (x / (3 * sum), y / (3 * sum));
            x = y = 0;
            foreach (var p in polygon) { x += p.X; y += p.Y; }
            return (x / polygon.Length, y / polygon.Length);
        }

        private static void Split(ReadOnlySpan<Point> polygon, double x, double y, double angle,
            Span<Point> output, Span<int> lengths, ref int count)
        {
            double nx = -Sin(angle), ny = Cos(angle);
            Span<Point> left = stackalloc Point[MaxCorners];
            Span<Point> right = stackalloc Point[MaxCorners];
            int l = 0, r = 0;
            for (int i = 0; i < polygon.Length; i++)
            {
                Point a = polygon[i], b = polygon[(i + 1) % polygon.Length];
                double da = (a.X - x) * nx + (a.Y - y) * ny, db = (b.X - x) * nx + (b.Y - y) * ny;
                if (da >= 0) left[l++] = a;
                else right[r++] = a;
                if ((da >= 0) == (db >= 0)) continue;
                double u = da / (da - db);
                Point cut = (a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u);
                left[l++] = cut;
                right[r++] = cut;
            }
            if (l >= 3)
            {
                left.Slice(0, l).CopyTo(output.Slice(count * MaxCorners));
                lengths[count++] = l;
            }
            if (r >= 3)
            {
                right.Slice(0, r).CopyTo(output.Slice(count * MaxCorners));
                lengths[count++] = r;
            }
        }

        private void BreakIcicle()
        {
            // Cut all parts at one height before the next so the random stream follows splitPoly.
            Span<Point> source = stackalloc Point[MaxParts * MaxCorners];
            Span<int> lengths = stackalloc int[MaxParts];
            Span<int> nextLengths = stackalloc int[MaxParts];
            source[0] = (-HalfWidth, -Length);
            source[1] = (HalfWidth, -Length);
            source[2] = (0.5, 0);
            lengths[0] = 3;
            int count = 1;
            for (int cut = 0; cut < 4; cut++)
            {
                int next = 0;
                for (int i = 0; i < count; i++)
                {
                    var part = source.Slice(i * MaxCorners, lengths[i]);
                    if (cut < 3)
                    {
                        double height = cut == 0 ? 0.3 : cut == 1 ? 0.58 : 0.8;
                        Split(part, 0, -Length + Length * height + random.Range(-2, 2),
                            random.Range(-0.4, 0.4), vertices, nextLengths, ref next);
                        continue;
                    }

                    Point center = Centroid(part, out double area);
                    if (area > 22)
                        Split(part, center.X, center.Y, PI / 2 + random.Range(-0.5, 0.5), vertices, nextLengths, ref next);
                    else
                    {
                        part.CopyTo(vertices.AsSpan(next * MaxCorners));
                        nextLengths[next++] = part.Length;
                    }
                }
                count = next;
                nextLengths.Slice(0, count).CopyTo(lengths);
                if (cut < 3) vertices.AsSpan(0, count * MaxCorners).CopyTo(source);
            }

            for (int i = 0; i < count; i++)
            {
                int start = i * MaxCorners;
                var part = vertices.AsSpan(start, lengths[i]);
                Point center = Centroid(part, out _);
                for (int j = 0; j < part.Length; j++)
                    part[j] = (part[j].X - center.X, part[j].Y - center.Y);
                panes.Add(new Pane
                {
                    First = start, Count = part.Length, X = center.X, Y = center.Y,
                    Vx = (center.X < 0.5 ? -1 : 1) * random.Range(30, 110) + random.Range(-15, 15),
                    Vy = -random.Range(70, 200) * (0.4 + Clamp(-center.Y / Length)),
                    Spin = random.Range(-12, 12), Tilt = random.Range(-0.7, 0.7), Tumble = random.Range(-8, 8),
                    HitsLeft = 2, Crumble = random.Range(0.15, 0.45), Life = random.Range(1, 1.4)
                });
            }
        }

        private double Project(Pane q)
        {
            double ca = Cos(q.Turn), sa = Sin(q.Turn), k = Cos(q.Tilt), low = double.NegativeInfinity;
            for (int j = 0; j < q.Count; j++)
            {
                var v = vertices[q.First + j];
                double y = v.Y * k;
                corners[j] = new Point(q.X + v.X * ca - y * sa, q.Y + v.X * sa + y * ca);
                low = Max(low, corners[j].Y);
            }
            return low;
        }

        private void AdvancePanes(double remaining)
        {
            for (int i = panes.Count - 1; i >= 0; i--)
            {
                var q = panes[i];
                q.Life -= Step;
                if (q.Life <= 0) { panes.RemoveAt(i); continue; }
                if (q.Rest)
                {
                    if ((q.RestTime += Step) > q.Crumble)
                    {
                        if (full) Splinter(q.X, q.Vx, 3);
                        panes.RemoveAt(i);
                        continue;
                    }
                    q.X += q.Vx * Step;
                    q.Vx -= q.Vx * 7 * Step;
                    q.Turn += q.Spin * Step;
                    q.Spin -= q.Spin * 9 * Step;
                    q.Tumble -= q.Tumble * 9 * Step;
                    q.Tilt += q.Tumble * Step;
                    q.Y -= Project(q) + 0.5;
                }
                else
                {
                    q.Vy += Gravity * 0.9 * Step;
                    q.Vx -= q.Vx * 0.6 * Step;
                    q.Vy -= q.Vy * 0.6 * Step;
                    q.X += q.Vx * Step;
                    q.Y += q.Vy * Step;
                    q.Turn += q.Spin * Step;
                    q.Tilt += q.Tumble * Step;
                    double low = Project(q);
                    if (low >= -0.5 && q.Vy > 0)
                    {
                        q.Y -= low + 0.5;
                        if (q.Vy > 70)
                        {
                            if (full && q.Vy >= 100) Land(q.X, q.Vx);
                            if (--q.HitsLeft == 0) { panes.RemoveAt(i); continue; }
                            q.Vy *= -0.35;
                            q.Vx *= 0.75;
                            q.Spin *= 0.6;
                            q.Tumble *= 0.5;
                        }
                        else { q.Rest = true; q.Vy = 0; }
                    }
                }
                q.Life = Min(q.Life, remaining);
                panes[i] = q;
            }
        }

        private void DrawPanes()
        {
            foreach (var q in panes)
            {
                Project(q);
                double alpha = Min(1, q.Life / 0.35), tilt = Cos(q.Tilt), face = Abs(tilt);
                bool flash = face > 0.97 && !q.Rest;
                double cx = 0, cy = 0;
                int top = 0;
                for (int i = 0; i < q.Count; i++)
                {
                    cx += corners[i].X;
                    cy += corners[i].Y;
                    if (corners[i].Y < corners[top].Y) top = i;
                }
                cx /= q.Count;
                cy /= q.Count;
                if (face > 0.25) DrawFace(q, face, flash, alpha);
                for (int i = 0; i < q.Count; i++)
                {
                    Point a = corners[i], b = corners[(i + 1) % q.Count];
                    double nx = b.Y - a.Y, ny = a.X - b.X;
                    if (nx * ((a.X + b.X) / 2 - cx) + ny * ((a.Y + b.Y) / 2 - cy) < 0) { nx = -nx; ny = -ny; }
                    double len = Sqrt(nx * nx + ny * ny);
                    double lit = len == 0 ? 0 : (-nx * 0.55 - ny * 0.84) / len;
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[face < 0.25 || lit > 0.35 ? 7 : lit > -0.25 ? 6 : 1], alpha);
                }
                if (face > 0.7) painter.Dot(corners[top].X, corners[top].Y, White, alpha);
                painter.Glow(cx, cy, 5, colors[5], (flash ? 0.5 : 0.14) * alpha);
            }
        }

        private void DrawFace(Pane q, double face, bool flash, double alpha)
        {
            // The original ridge is vertical. Project its normal and face it towards the light.
            double tilt = Cos(q.Tilt), nx = -tilt * Cos(q.Turn), ny = -tilt * Sin(q.Turn);
            if (nx * -0.55 + ny * -0.84 < 0) { nx = -nx; ny = -ny; }
            double level = 0.75 * (0.35 + 0.65 * face);
            uint lit = colors[flash ? 7 : Round(3 + level * 3)], deep = colors[Round(1 + level * 2)];
            var polygon = new ReadOnlySpan<Point>(corners, 0, q.Count);
            double left = q.X, right = q.X, top = q.Y, bottom = q.Y;
            foreach (var p in polygon)
            {
                left = Min(left, p.X);
                right = Max(right, p.X);
                top = Min(top, p.Y);
                bottom = Max(bottom, p.Y);
            }
            for (int y = (int)Floor(top); y <= bottom; y++)
            for (int x = (int)Floor(left); x <= right; x++)
            {
                if (!Inside(polygon, x + 0.5, y + 0.5)) continue;
                double d = (x + 0.5 - q.X) * nx + (y + 0.5 - q.Y) * ny;
                painter.Dot(x, y, d > 0.6 ? lit : d > -0.6 ? colors[6] : deep, alpha);
            }
        }
    }
}
