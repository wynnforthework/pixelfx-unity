using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ShatterDeathEffect
    {
        private struct Facet
        {
            internal double X, Y, Radius;
            internal int Count, Extent;
        }

        private struct Piece
        {
            internal double X, Y, Vx, Vy, Life, MaxLife, Angle, Spin;
            internal bool Rest;
        }

        private readonly int[] order = new int[SiteCount];
        private readonly Facet[] facets = new Facet[SiteCount];
        private readonly Piece[] pieces = new Piece[SiteCount];
        private readonly uint[][] maps = new uint[SiteCount][];
        private readonly List<(double X, double Width, double Time)> rime =
            new List<(double, double, double)>(SiteCount * 2);
        private int facetCount;

        private void BuildMaps()
        {
            for (int i = 0; i < facetCount; i++)
            {
                ref var f = ref facets[order[i]];
                f.X /= f.Count;
                f.Y /= f.Count;
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!At(x, y)) continue;
                ref var f = ref facets[cells[y * w + x].Facet];
                double dx = x + 0.5 - f.X, dy = y + 0.5 - f.Y;
                f.Radius = Max(f.Radius, Sqrt(dx * dx + dy * dy) + 1);
            }
            for (int i = 0; i < facetCount; i++)
            {
                int key = order[i];
                ref var f = ref facets[key];
                f.Extent = (int)Ceiling(f.Radius);
                int size = 2 * f.Extent + 1;
                if (maps[key] == null || maps[key].Length < size * size) maps[key] = new uint[size * size];
                else Array.Clear(maps[key], 0, size * size);
            }
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                ref readonly var cell = ref cells[y * w + x];
                if (cell.Facet < 0) continue;
                ref readonly var f = ref facets[cell.Facet];
                int u = Round(x + 0.5 - f.X) + f.Extent, v = Round(y + 0.5 - f.Y) + f.Extent;
                maps[cell.Facet][v * (2 * f.Extent + 1) + u] = cell.Frozen;
            }
        }

        private void LaunchPieces()
        {
            for (int i = 0; i < facetCount; i++)
            {
                ref readonly var f = ref facets[order[i]];
                double dx = f.X - (HitX - left), dy = f.Y - (HitY - top);
                double distance = Sqrt(dx * dx + dy * dy);
                if (distance == 0) distance = 1;
                double speed = random.Range(55, 115), life = random.Range(1.3, 1.85);
                pieces[i] = new Piece
                {
                    X = left + f.X, Y = top + f.Y,
                    Vx = dx / distance * speed + random.Range(-18, 18),
                    Vy = dy / distance * speed * 0.6 - random.Range(110, 220),
                    Spin = random.Range(-9, 9), Life = life, MaxLife = life
                };
            }
        }

        private void AdvancePieces()
        {
            for (int i = facetCount - 1; i >= 0; i--)
            {
                ref var p = ref pieces[i];
                if ((p.Life -= Step) <= 0) continue;
                if (p.Rest)
                {
                    if (full && time < 2.4 && Chance(0.02))
                        Spawn(Kind.Vapour, p.X, p.Y - 1, random.Range(-4, 4), -random.Range(4, 10),
                            random.Range(0.5, 0.8), colors[5], random.Range(1.5, 2.5));
                    continue;
                }
                p.Vy += 900 * Step;
                p.Vx -= p.Vx * 0.5 * Step;
                p.X += p.Vx * Step;
                p.Y += p.Vy * Step;
                p.Angle += p.Spin * Step;
                ref readonly var f = ref facets[order[i]];
                double floor = -f.Radius * 0.55;
                if (p.Y <= floor || p.Vy <= 0) continue;
                p.Y = floor;
                if (p.Vy > 90)
                {
                    rime.Add((p.X, 2 + f.Radius * 0.6, time));
                    p.Vy *= -0.32;
                    p.Vx *= 0.65;
                    p.Spin = p.Spin * 0.5 + random.Range(-4, 4);
                    if (!full) continue;
                    if (f.Count > 8) Spawn(Kind.Star, p.X, p.Y, 0, -6, 0.3, White, 1.2);
                    for (int j = 0; j < 2; j++)
                        Spawn(Kind.Dust, p.X + random.Range(-2, 2), -0.5, Side() * random.Range(10, 30), -random.Range(2, 8),
                            random.Range(0.3, 0.5), colors[5], random.Range(1.2, 2));
                }
                else if (Abs(p.Vx) > 12)
                {
                    p.Vy = 0;
                    p.Vx *= 0.9;
                    p.Spin *= 0.85;
                }
                else p.Rest = true;
            }
        }

        private void DrawPieces()
        {
            for (int i = 0; i < facetCount; i++)
            {
                ref readonly var p = ref pieces[i];
                if (p.Life <= 0) continue;
                ref readonly var f = ref facets[order[i]];
                int r = f.Extent, stride = 2 * r + 1;
                var map = maps[order[i]];
                double c = Cos(p.Angle), s = Sin(p.Angle), fade = Min(1, p.Life / 0.5);
                int px = (int)Floor(p.X), py = (int)Floor(p.Y);
                // Sample the original cells backwards to keep rotating facets solid.
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    int u = Round(x * c + y * s), v = Round(-x * s + y * c);
                    if (Abs(u) > r || Abs(v) > r) continue;
                    uint ink = map[(v + r) * stride + u + r];
                    if (ink != 0 && PixelFxRandom.At(u, v, i + 1) < fade)
                        painter.Dot(px + x, py + y, p.MaxLife - p.Life < 0.05 ? White : ink);
                }
                if (f.Count > 6) painter.Glow(p.X, p.Y, 6, colors[5], 0.2 * fade);
            }
        }
    }
}
