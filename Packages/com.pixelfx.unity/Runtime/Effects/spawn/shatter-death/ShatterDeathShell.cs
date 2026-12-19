using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ShatterDeathEffect
    {
        private const int SiteCount = 22;

        private struct Cell
        {
            internal int Facet;
            internal uint Source, Ink, Glass, Frozen;
            internal bool Solid;
        }

        private struct Spike
        {
            internal double X, Height, Width, Lean, Birth;
            internal int Base;
        }

        private readonly (double X, double Y)[] sites = new (double, double)[SiteCount];
        private readonly Spike[] spikes = new Spike[11];
        private readonly List<(double X, double Y)> points = new List<(double, double)>(256);
        private readonly List<(int Start, int Count)> cracks = new List<(int, int)>(32);
        private Cell[] cells = Array.Empty<Cell>();
        private int w, h, left, top, spikeCount;
        private int HitX => left + Round(w * 0.48);
        private int HitY => top + Round(h * 0.42);
        private double Level => h * Pow(1 - Clamp(time / Lock), 3);

        private bool At(int x, int y) => (uint)x < w && (uint)y < h && cells[y * w + x].Facet >= 0;

        private void BuildShell()
        {
            facetCount = spikeCount = 0;
            points.Clear();
            cracks.Clear();
            // Leave a neutral origin for the independent mist and flash if projection fails.
            left = -13;
            top = -39;
            w = 26;
            h = 39;
            if (!mask.TryProject(transform, out var projection)) return;
            var bounds = projection.Bounds();
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < 1 - OriginX || bounds.yMin < 1 - OriginY ||
                bounds.xMax > Width - OriginX - 1 || bounds.yMax > Height - OriginY) return;

            left = bounds.xMin - 1;
            top = bounds.yMin - 1;
            w = bounds.width + 2;
            h = bounds.height + 1;
            if (cells.Length < w * h) cells = new Cell[w * h];
            bool occupied = false;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                ref var cell = ref cells[y * w + x];
                cell = new Cell { Facet = -1 };
                var c = projection.Sample(left + x + 0.5, top + y + 0.5);
                if (c.a == 0) continue;
                cell.Source = Rgb((c.r * tint.r + 127) / 255, (c.g * tint.g + 127) / 255, (c.b * tint.b + 127) / 255);
                occupied = true;
            }
            if (!occupied) return;

            // Grow the original silhouette by one pixel, stopping at the feet.
            bool Body(int x, int y) => (uint)x < w && (uint)y < h && cells[y * w + x].Source != 0;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (Body(x, y) || (y < h - 1 && (Body(x - 1, y) || Body(x + 1, y) || Body(x, y - 1) || Body(x, y + 1))))
                    cells[y * w + x].Facet = 0;

            for (int i = 0; i < sites.Length; i++)
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    sites[i] = (random.Range(0, w), random.Range(0, h));
                    if (At((int)sites[i].X, (int)sites[i].Y)) break;
                }

            Array.Clear(facets, 0, facets.Length);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (At(x, y)) ShadeCell(x, y);

            BuildMaps();
            BuildSpikes();
            for (int i = 0; i < 7; i++)
                Walk(HitX - left, HitY - top, i / 7.0 * Tau + random.Range(-0.3, 0.3), 20);
        }

        private void ShadeCell(int x, int y)
        {
            double first = double.MaxValue, second = double.MaxValue;
            int key = 0;
            for (int i = 0; i < sites.Length; i++)
            {
                double dx = x + 0.5 - sites[i].X, dy = (y + 0.5 - sites[i].Y) * 0.85;
                double d = dx * dx + dy * dy;
                if (d < first) { second = first; first = d; key = i; }
                else if (d < second) second = d;
            }
            ref var cell = ref cells[y * w + x];
            cell.Facet = key;
            var site = sites[key];
            double lit = Clamp(0.55 + 0.35 * (PixelFxRandom.At(key, 41) - 0.5)
                - 0.5 * ((site.X - w / 2.0) / w) - 0.55 * ((site.Y - h / 2.0) / h));
            cell.Ink = cell.Source != 0 ? Mix(cell.Source, colors[4], 0.36) : colors[3];
            cell.Glass = colors[3 + Min(2, (int)(lit * 3))];
            uint edge = 0;
            if (Sqrt(second) - Sqrt(first) < 0.42)
            {
                if (cell.Source == 0) edge = colors[lit > 0.5 ? 6 : 5];
                else cell.Ink = Mix(cell.Ink, colors[6], 0.45);
            }
            if (!At(x - 1, y) || !At(x, y - 1)) edge = colors[6];
            if (!At(x + 1, y) || (!At(x, y + 1) && y < h - 1)) edge = colors[3];
            cell.Solid = edge != 0;
            if (cell.Solid) cell.Ink = edge;
            cell.Frozen = cell.Solid ? cell.Ink : Mix(cell.Ink, cell.Glass, 0.3);

            // Map iteration in the JS burst follows the first occurrence in row-major order.
            ref var facet = ref facets[key];
            if (facet.Count++ == 0) order[facetCount++] = key;
            facet.X += x + 0.5;
            facet.Y += y + 0.5;
        }

        private void BuildSpikes()
        {
            for (int i = 0; i < 7; i++)
            {
                int x = (int)random.Range(1, w - 1), y = (int)random.Range(2, Max(3, h - 2));
                while (y > 0 && At(x, y - 1)) y--;
                if (!At(x, y)) continue;
                spikes[spikeCount++] = new Spike
                {
                    X = left + x + 0.5, Base = top + y + 1, Height = random.Range(3, 6),
                    Width = random.Range(2.5, 3.5), Lean = random.Range(-2.5, 2.5), Birth = Lock + random.Range(-0.02, 0.08)
                };
            }
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 2; i++)
            {
                double height = i == 0 ? random.Range(8, 11) : random.Range(5, 7);
                spikes[spikeCount++] = new Spike
                {
                    X = side * (i == 0 ? random.Range(7, 9) : random.Range(11, 13)), Height = height,
                    Width = i == 0 ? 4.5 : 3.5, Lean = side * height * random.Range(0.25, 0.45),
                    Birth = random.Range(0.08, 0.2)
                };
            }
        }

        private void Walk(double x, double y, double angle, double length)
        {
            int start = points.Count, count = 1;
            // Reserve the parent path so child branches can finish and draw before it.
            for (int i = 0; i <= Ceiling(length); i++) points.Add(default);
            points[start] = (x, y);
            for (int i = 0; i < length; i++)
            {
                angle += random.Range(-0.5, 0.5);
                x += Cos(angle) * random.Range(1.4, 2.4);
                y += Sin(angle) * random.Range(1.4, 2.4);
                if (!At((int)Floor(x), (int)Floor(y))) break;
                points[start + count++] = (x, y);
                if (count > 3 && cracks.Count < 18 && Chance(0.15))
                    Walk(x, y, angle + Side() * random.Range(0.6, 1.1), length / 2);
            }
            cracks.Add((start, count));
        }
    }
}
