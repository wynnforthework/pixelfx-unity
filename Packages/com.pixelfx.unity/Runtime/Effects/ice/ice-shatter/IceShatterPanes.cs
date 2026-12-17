using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/_lib.js and ice/ice-shatter.js, solid ice faces.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceShatterEffect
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
            internal double X, Y, Vx, Vy, Turn, Spin, Tilt, Tumble, Tone, RestTime, Crumble, Life;
            internal bool Rest;
        }

        // A convex quad gains at most one corner per cut. Five levels produce at most 32 parts per face.
        private const int MaxCorners = 9;
        private readonly List<Pane> panes = new List<Pane>(3 * 32);
        private readonly Point[] vertices = new Point[3 * 32 * MaxCorners], corners = new Point[MaxCorners];
        private int vertexCount;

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

        private void Chop(ReadOnlySpan<Point> polygon, double maxArea, int depth)
        {
            Point center = Centroid(polygon, out double area);
            if (area < maxArea || depth > 4)
            {
                panes.Add(new Pane { X = center.X, Y = center.Y, First = vertexCount, Count = polygon.Length });
                foreach (var v in polygon) vertices[vertexCount++] = (v.X - center.X, v.Y - center.Y);
                return;
            }

            double x = center.X + random.Range(-1, 1), y = center.Y + random.Range(-1, 1);
            double angle = random.Range(0, PI), nx = -Sin(angle), ny = Cos(angle);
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
            if (l >= 3) Chop(left.Slice(0, l), maxArea, depth + 1);
            if (r >= 3) Chop(right.Slice(0, r), maxArea, depth + 1);
        }

        private void BreakFace(Point[] face, double tone, int maxArea)
        {
            int start = panes.Count;
            // All cuts for one face consume the stream before any of its launch velocities.
            Chop(face, maxArea, 0);
            for (int i = start; i < panes.Count; i++)
            {
                var q = panes[i];
                double dx = q.X - HitX, dy = q.Y - HitY, distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double speed = random.Range(50, 150) * (0.7 + 0.3 * (1 - distance / 40));
                q.Vx = dx / distance * speed * 0.9 + random.Range(40, 110);
                q.Vy = dy / distance * speed * 0.4 - random.Range(60, 200);
                q.Spin = random.Range(-10, 10);
                q.Tilt = random.Range(-0.9, 0.9);
                q.Tumble = random.Range(-7, 7);
                q.Tone = tone;
                q.HitsLeft = 3;
                q.Crumble = random.Range(0.25, 0.6);
                q.Life = random.Range(1.5, 1.9);
                panes[i] = q;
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
                        if (full) Crumble(q.X, q.Vx);
                        panes.RemoveAt(i);
                        continue;
                    }
                    if (full && Abs(q.Vx) > 8 && Chance(0.5))
                        scuffs.Add((Round(q.X + random.Range(-1, 1)), 0));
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
                    q.Vx -= q.Vx * 0.5 * Step;
                    q.Vy -= q.Vy * 0.5 * Step;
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
                            q.Vy *= -0.38;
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
            int tone = flash ? 7 : Min(6, Max(1, Round(1 + q.Tone * 5 * (0.6 + 0.4 * face))));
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
                if (Inside(polygon, x + 0.5, y + 0.5)) painter.Dot(x, y, colors[tone], alpha);
        }
    }
}
