using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/_lib.js and ice/freeze.js, translucent ice panes.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FreezeEffect
    {
        private readonly struct Point
        {
            internal readonly double X, Y;
            internal Point(double x, double y) { X = x; Y = y; }
            public static implicit operator Point((double X, double Y) p) => new Point(p.X, p.Y);
        }

        private struct Pane
        {
            internal int First, Count;
            internal double X, Y, Vx, Vy, Turn, Spin, Tilt, Tumble, Lit, Area, Life;
            internal bool Rest;
        }

        // The crown includes a concave pentagon. Clipping can add up to floor(n / 2)
        // vertices to either side, so three cuts need room for 5 -> 7 -> 10 -> 15.
        private const int MaxCorners = 15, MaxPanes = 13 * 8;
        private readonly List<Pane> panes = new List<Pane>(MaxPanes);
        private readonly Point[] paneVertices = new Point[MaxPanes * MaxCorners], paneCorners = new Point[MaxCorners];
        private int paneVertexCount;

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

        private void Chop(ReadOnlySpan<Point> polygon, int depth)
        {
            Point center = Centroid(polygon, out double area);
            if (area < 20 || depth > 2)
            {
                panes.Add(new Pane
                {
                    X = center.X, Y = center.Y, Area = area, First = paneVertexCount, Count = polygon.Length
                });
                foreach (var v in polygon) paneVertices[paneVertexCount++] = (v.X - center.X, v.Y - center.Y);
                return;
            }

            double x = center.X, y = center.Y;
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
            if (l >= 3) Chop(left.Slice(0, l), depth + 1);
            if (r >= 3) Chop(right.Slice(0, r), depth + 1);
        }

        private void BreakFacet(Facet facet)
        {
            int start = panes.Count;
            // Upstream cuts the entire facet before sampling its launch velocities.
            Chop(facet.Points, 0);
            for (int i = start; i < panes.Count; i++)
            {
                var q = panes[i];
                double dx = q.X, dy = q.Y + 21, distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double speed = random.Range(40, 85) * (1.2 - Min(0.5, q.Area / 120));
                q.Vx = dx / distance * speed + random.Range(-15, 15);
                q.Vy = dy / distance * speed * 0.6 - random.Range(90, 190);
                q.Spin = random.Range(-9, 9);
                q.Tilt = random.Range(-0.8, 0.8);
                q.Tumble = Side() * random.Range(5, 13);
                q.Lit = facet.Lit;
                q.Life = random.Range(1, 1.45);
                panes[i] = q;
            }
        }

        private double Project(Pane q)
        {
            double ca = Cos(q.Turn), sa = Sin(q.Turn), k = Cos(q.Tilt), low = double.NegativeInfinity;
            for (int j = 0; j < q.Count; j++)
            {
                var v = paneVertices[q.First + j];
                double y = v.Y * k;
                paneCorners[j] = new Point(q.X + v.X * ca - y * sa, q.Y + v.X * sa + y * ca);
                low = Max(low, paneCorners[j].Y);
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
                    q.Vy += Gravity * 0.85 * Step;
                    q.Vx -= q.Vx * 0.7 * Step;
                    q.Vy -= q.Vy * 0.7 * Step;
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
                            if (full) Land(q.X, q.Vx);
                            panes.RemoveAt(i);
                            continue;
                        }
                        q.Rest = true;
                        q.Vy = 0;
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
                    cx += paneCorners[i].X;
                    cy += paneCorners[i].Y;
                    if (paneCorners[i].Y < paneCorners[top].Y) top = i;
                }
                cx /= q.Count;
                cy /= q.Count;
                if (face > 0.25) DrawFace(q, face, flash, alpha);
                for (int i = 0; i < q.Count; i++)
                {
                    Point a = paneCorners[i], b = paneCorners[(i + 1) % q.Count];
                    double nx = b.Y - a.Y, ny = a.X - b.X;
                    if (nx * ((a.X + b.X) / 2 - cx) + ny * ((a.Y + b.Y) / 2 - cy) < 0) { nx = -nx; ny = -ny; }
                    double len = Sqrt(nx * nx + ny * ny);
                    double lit = len == 0 ? 0 : (-nx * 0.55 - ny * 0.84) / len;
                    painter.Line(a.X, a.Y, b.X, b.Y, colors[face < 0.25 || lit > 0.35 ? 7 : lit > -0.25 ? 6 : 4], alpha);
                }
                if (face > 0.7) painter.Dot(paneCorners[top].X, paneCorners[top].Y, White, alpha);
                painter.Glow(cx, cy, 5, colors[5], (flash ? 0.5 : 0.14) * alpha);
            }
        }

        private void DrawFace(Pane q, double face, bool flash, double alpha)
        {
            double light = q.Lit * (0.35 + 0.65 * face);
            uint ink = colors[flash ? 7 : Min(6, Max(3, Round(3 + light * 3)))];
            double opacity = (0.3 + 0.35 * light + (flash ? 0.3 : 0)) * alpha;
            var polygon = new ReadOnlySpan<Point>(paneCorners, 0, q.Count);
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
                if (Inside(polygon, x + 0.5, y + 0.5)) painter.BlendPixel(x, y, ink, opacity);
        }
    }
}
