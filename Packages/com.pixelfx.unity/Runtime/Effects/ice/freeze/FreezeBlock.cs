using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/freeze.js and ice/_lib.js.
    // Sprite Fusion ice, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FreezeEffect
    {
        // First the eleven boundary vertices, then the eight interior ones.
        // The order also determines where the seeded glints appear.
        private static readonly Point[] Vertices =
        {
            (-15, 0), (-17, -10), (-17, -31), (-12, -45), (-6, -42), (0, -52),
            (6, -43), (12, -47), (17, -30), (16, -9), (14, 0),
            (-6, -36), (6, -35), (-9, -21), (3, -25), (9, -13), (-5, -8), (2, 0), (0, -40)
        };

        private static ReadOnlySpan<Point> Outline => new ReadOnlySpan<Point>(Vertices, 0, 11);

        private readonly struct Facet
        {
            internal readonly Point[] Points;
            internal readonly Point Center;
            internal readonly double Lit, At, Perimeter, Delay;
            internal readonly int Tint;

            internal Facet(double lit, double delay, params int[] indices)
            {
                Lit = lit;
                At = Seal + delay;
                Points = Array.ConvertAll(indices, i => Vertices[i]);
                Center = Centroid(Points, out _);
                Tint = 3 + Round(lit * 3);
                Delay = Clamp((Center.X + 0.55 * Center.Y + 36) / 46) * 0.32;
                Perimeter = 0;
                for (int i = 0; i < Points.Length; i++)
                    Perimeter += EdgeLength(Points[i], Points[(i + 1) % Points.Length]);
            }
        }

        private static double EdgeLength(Point a, Point b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y;
            return Sqrt(dx * dx + dy * dy);
        }

        private static readonly Facet[] Facets =
        {
            new Facet(0.62, 0,    0, 1, 16, 17),
            new Facet(0.42, 0.03, 16, 15, 17),
            new Facet(0.20, 0.05, 15, 8, 9, 10, 17),
            new Facet(0.74, 0.08, 1, 2, 13, 16),
            new Facet(0.50, 0.10, 13, 14, 15, 16),
            new Facet(0.28, 0.13, 12, 8, 15, 14),
            new Facet(0.70, 0.15, 2, 11, 13),
            new Facet(0.58, 0.18, 11, 12, 14, 13),
            new Facet(0.52, 0.20, 4, 18, 6, 12, 11),
            new Facet(0.40, 0.23, 12, 6, 7, 8),
            new Facet(0.88, 0.25, 2, 3, 4, 11),
            new Facet(0.66, 0.28, 5, 6, 18),
            new Facet(1.00, 0.31, 4, 5, 18)
        };

        private const int BlockLeft = -18, BlockTop = -53, BlockWidth = 36;
        private static readonly sbyte[] FacetMap = BuildFacetMap();

        private static int FacetAt(int x, int y) =>
            x < BlockLeft || x >= BlockLeft + BlockWidth || y < BlockTop || y >= 0
                ? -1 : FacetMap[(y - BlockTop) * BlockWidth + x - BlockLeft];

        private static sbyte[] BuildFacetMap()
        {
            var map = new sbyte[BlockWidth * -BlockTop];
            int index = 0;
            for (int y = BlockTop; y < 0; y++)
            for (int x = BlockLeft; x < BlockLeft + BlockWidth; x++, index++)
            {
                map[index] = -1;
                if (!Inside(Outline, x + 0.5, y + 0.5)) continue;
                double nearest = double.PositiveInfinity;
                for (int i = 0; i < Facets.Length; i++)
                {
                    ref readonly var f = ref Facets[i];
                    if (Inside(f.Points, x + 0.5, y + 0.5))
                    {
                        map[index] = (sbyte)i;
                        break;
                    }
                    // Give unclaimed seam pixels to the closest pane.
                    double dx = f.Center.X - x, dy = f.Center.Y - y;
                    double distance = dx * dx + dy * dy;
                    if (distance >= nearest) continue;
                    nearest = distance;
                    map[index] = (sbyte)i;
                }
            }
            return map;
        }

        private struct Edge
        {
            internal Point A, B;
            internal int First, Second;
            internal double Lit;
        }

        private static readonly Edge[] Edges = BuildEdges();

        private static Edge[] BuildEdges()
        {
            var edges = new List<Edge>();
            var byEnds = new Dictionary<(double, double, double, double), int>();
            for (int i = 0; i < Facets.Length; i++)
            {
                var points = Facets[i].Points;
                for (int j = 0; j < points.Length; j++)
                {
                    Point a = points[j], b = points[(j + 1) % points.Length];
                    if (a.Y == 0 && b.Y == 0) continue;
                    var key = (a.X, a.Y, b.X, b.Y);
                    if (byEnds.TryGetValue(key, out int index))
                    {
                        var edge = edges[index];
                        edge.Second = i;
                        edges[index] = edge;
                        continue;
                    }
                    byEnds[key] = byEnds[(b.X, b.Y, a.X, a.Y)] = edges.Count;
                    var center = Facets[i].Center;
                    double nx = b.Y - a.Y, ny = a.X - b.X;
                    if (nx * ((a.X + b.X) / 2 - center.X) + ny * ((a.Y + b.Y) / 2 - center.Y) < 0)
                    {
                        nx = -nx;
                        ny = -ny;
                    }
                    edges.Add(new Edge
                    {
                        A = a, B = b, First = i, Second = -1,
                        Lit = (-nx * 0.55 - ny * 0.84) / EdgeLength(a, b)
                    });
                }
            }
            return edges.ToArray();
        }

        private struct Fracture
        {
            internal Point Start, End;
            internal double From, To;
            internal bool Glow;
        }

        private readonly List<Fracture> firstCracks = new List<Fracture>(96);
        private readonly List<Fracture> secondCracks = new List<Fracture>(384);

        private void BuildCracks()
        {
            Fractures(firstCracks, (0, -21), 3, 9, -2.2, 3.6, 0.16);
            Fractures(secondCracks, (1, -23), 6, 16, random.Range(0, Tau), Tau, 0.22);
        }

        private void Fractures(List<Fracture> cracks, Point origin, int count, int length,
            double direction, double spread, double fork)
        {
            cracks.Clear();
            for (int i = 0; i < count; i++)
            {
                double angle = direction + i / (double)count * spread + random.Range(-0.3, 0.3) * (spread / Tau);
                Walk(cracks, origin, 0, angle, length, 0, fork);
            }
        }

        // Forks draw before the path that spawned them. Keep the original random walk order on rewind.
        private void Walk(List<Fracture> cracks, Point p, double distance, double angle, int length, int depth, double fork)
        {
            Span<Fracture> path = stackalloc Fracture[16];
            int steps = 0;
            for (; steps < length; steps++)
            {
                angle += random.Range(-0.55, 0.55);
                double step = random.Range(1.6, 2.6);
                Point next = (p.X + Cos(angle) * step, p.Y + Sin(angle) * step);
                if (!Inside(Outline, next.X, next.Y)) break;
                path[steps] = new Fracture
                {
                    Start = p, End = next, From = distance, To = distance + step, Glow = (steps & 1) == 0
                };
                p = next;
                distance += step;
                if (depth < 2 && steps >= 1 && Chance(fork))
                    Walk(cracks, p, distance, angle + Side() * random.Range(0.6, 1.2), (length + 1) / 2, depth + 1, fork);
            }
            for (int i = 0; i < steps; i++) cracks.Add(path[i]);
        }

        private void DrawCracks(List<Fracture> cracks, double reach, int offset)
        {
            for (int pass = 0; pass < 2; pass++)
            foreach (var line in cracks)
            {
                if (line.From >= reach) continue;
                double u = Min(1, (reach - line.From) / Max(0.01, line.To - line.From));
                double x = line.Start.X + offset, y = line.Start.Y;
                double endX = x + (line.End.X - line.Start.X) * u, endY = y + (line.End.Y - y) * u;
                if (pass == 0)
                {
                    painter.Line(x, y + 1, endX, endY + 1, colors[2]);
                    continue;
                }
                bool tip = reach - line.To < 3;
                painter.Line(x, y, endX, endY, tip ? White : colors[6]);
                if (tip || line.Glow) painter.Glow(endX, endY, tip ? 5 : 3, colors[5], tip ? 0.5 : 0.18);
            }
        }

        private void DrawBlock()
        {
            if (time < Seal - 0.08 || time >= Burst) return;
            int jolt = time >= Crack && time < Crack + 0.06 ? 1 :
                time >= Crack2 && time < Flash ? ((int)Floor(time * 40) % 2 == 1 ? 1 : -1) : 0;
            bool white = time >= Flash;

            // Each face lights as a whole. Keep the changing tint and light local to this render.
            Span<(uint Ink, double Alpha, double Light, bool Fresh)> faces =
                stackalloc (uint, double, double, bool)[Facets.Length];
            for (int i = 0; i < Facets.Length; i++)
            {
                ref readonly var f = ref Facets[i];
                double age = time - f.At;
                double sweep = Max(Sin(PI * Clamp((time - 1.12 - f.Delay) / 0.13)),
                    Sin(PI * Clamp((time - 1.82 - f.Delay) / 0.13))) * (0.35 + 0.65 * f.Lit);
                double fresh = 1 - Clamp((age - 0.03) / 0.1);
                uint ink = fresh > 0.5 || sweep > 0.5 ? colors[6] : colors[f.Tint];
                faces[i] = age < 0.03 ? (colors[7], 0.55, 0, true) :
                    (ink, 0.2 + 0.24 * f.Lit + 0.25 * fresh + 0.15 * sweep, sweep, age < 0.1 || sweep > 0.6);
            }

            int index = 0;
            for (int y = BlockTop; y < 0; y++)
            for (int x = BlockLeft; x < BlockLeft + BlockWidth; x++, index++)
            {
                int id = FacetMap[index];
                if (id < 0 || time < Facets[id].At) continue;
                if (white) painter.Dot(x + jolt, y, White);
                else
                {
                    var f = faces[id];
                    painter.BlendPixel(x + jolt, y, f.Ink, f.Alpha);
                    if (f.Light > 0.05) painter.Light(x + jolt, y, colors[5], 0.42 * f.Light);
                }
            }

            // Facets are ordered by crystallization time, so the first neighbor opens the edge.
            foreach (var edge in Edges)
            {
                if (time < Facets[edge.First].At) continue;
                bool outer = edge.Second < 0;
                bool fresh = faces[edge.First].Fresh || (!outer && faces[edge.Second].Fresh);
                double x0 = edge.A.X + jolt, y0 = edge.A.Y, x1 = edge.B.X + jolt, y1 = edge.B.Y;
                if (outer && edge.Lit < 0 && !white) painter.Line(x0 + 1, y0, x1 + 1, y1, colors[1]);
                if (outer) painter.GlowLine(x0, y0, x1, y1, 5, colors[4], 0.1);
                uint ink = white ? colors[6] : fresh ? White :
                    outer ? (edge.Lit > 0.3 ? White : edge.Lit > -0.2 ? colors[6] : colors[4]) :
                    (y0 + y1) / 2 < -30 ? colors[6] : colors[5];
                painter.Line(x0, y0, x1, y1, ink);
            }
            foreach (var f in Facets)
            {
                double age = time - f.At;
                if (age < -0.07 || age >= 0) continue;
                double left = (age + 0.07) / 0.07 * f.Perimeter;
                for (int i = 0; i < f.Points.Length && left > 0; i++)
                {
                    Point a = f.Points[i], b = f.Points[(i + 1) % f.Points.Length];
                    double length = EdgeLength(a, b), u = Min(1, left / length);
                    left -= length;
                    double x = a.X + jolt + (b.X - a.X) * u, y = a.Y + (b.Y - a.Y) * u;
                    painter.Line(a.X + jolt, a.Y, x, y, White);
                    if (u < 1) painter.Glow(x, y, 6, colors[6], 0.6);
                }
            }
            if (time >= Crack && !white) DrawCracks(firstCracks, (time - Crack) * 150, jolt);
            if (time >= Crack2 && !white) DrawCracks(secondCracks, (time - Crack2) * 190, jolt);
        }
    }
}
