using static System.Math;
using static PixelFx.PixelPainter;
using System.Collections.Generic;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js.
    // Sprite Fusion lightning and rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect
    {
        private sealed class Path
        {
            internal readonly (double X, double Y)[] Points;
            internal readonly double Weight;

            internal Path((double X, double Y)[] points, double weight)
            {
                Points = points;
                Weight = weight;
            }
        }

        private readonly List<Path> channel = new List<Path>(), restrike = new List<Path>(), crawler = new List<Path>();
        private readonly List<Path>[] arcs = new List<Path>[FirstFlash.Length + SecondFlash.Length];

        private static int Side(ref PixelFxRandom random) => random.Range(0, 1) < 0.5 ? -1 : 1;

        private static void Tree(List<Path> paths, ref PixelFxRandom random,
            double x0, double y0, double x1, double y1, double jag, double forks, double weight = 1, int depth = 0)
        {
            double length = Sqrt(Square(x1 - x0) + Square(y1 - y0)), offset = length * jag;
            int segments = 1;
            while (segments + 1 < 2 + length / 3) segments *= 2;
            var points = new (double X, double Y)[segments + 1];
            points[0] = (x0, y0);
            points[segments] = (x1, y1);
            // Subdivide in place, consuming the same random values in breadth-first order as weather/_lib.js.
            for (int stride = segments; stride > 1; stride /= 2)
            {
                for (int i = 0; i < segments; i += stride)
                {
                    var a = points[i];
                    var b = points[i + stride];
                    double dx = b.X - a.X, dy = b.Y - a.Y, distance = Sqrt(dx * dx + dy * dy);
                    if (distance == 0) distance = 1;
                    double r = random.Range(-offset, offset);
                    points[i + stride / 2] = ((a.X + b.X) / 2 - dy / distance * r, (a.Y + b.Y) / 2 + dx / distance * r);
                }
                offset *= 0.52;
            }
            paths.Add(new Path(points, weight));
            if (depth >= 2) return;
            double probability = forks / (1 + depth) / Max(4, points.Length / 6.0);
            for (int i = 2; i < points.Length - 3; i++)
            {
                if (random.Range(0, 1) >= probability) continue;
                var a = points[i];
                var b = points[Min(segments, i + 3)];
                double angle = Atan2(b.Y - a.Y, b.X - a.X) + Side(ref random) * random.Range(0.35, 0.95);
                double reach = (length - i / (double)points.Length * length) * random.Range(0.25, 0.55);
                Tree(paths, ref random, a.X, a.Y, a.X + Cos(angle) * reach, a.Y + Sin(angle) * reach,
                    jag * 1.1, forks, weight * 0.55, depth + 1);
            }
        }

        private void BuildPaths()
        {
            var random = new PixelFxRandom(unchecked(seed * 31 + 1));
            Tree(channel, ref random, RootX, RootY, HitX, HitY, 0.26, 0.18);
            var trunk = channel[0].Points;
            int side = Side(ref random);
            for (int i = 0; i < 3; i++)
            {
                double u = i == 0 ? 0.2 : i == 1 ? 0.38 : 0.55;
                int index = (int)Floor(u * (trunk.Length - 1));
                var a = trunk[index];
                var b = trunk[index + 3];
                double angle = Atan2(b.Y - a.Y, b.X - a.X) + (i == 1 ? -side : side) * random.Range(0.6, 1);
                double length = random.Range(36, 56) * (1 - u * 0.45);
                Tree(channel, ref random, a.X, a.Y, a.X + Cos(angle) * length, a.Y + Sin(angle) * length, 0.3, 0.5, 0.6, 1);
            }
            random = new PixelFxRandom(unchecked(seed * 31 + 2));
            Tree(restrike, ref random, RootX, RootY, HitX, HitY, 0.3, 0.3);
            restrike[0] = channel[0];
            if (restrike.Count > 3) restrike.RemoveRange(3, restrike.Count - 3);
            random = new PixelFxRandom(unchecked(seed * 7 + 3));
            Tree(crawler, ref random, -150, -138, -26, -134, 0.2, 0.7);
            if (!full) return;
            for (int i = 0; i < arcs.Length; i++)
            {
                bool first = i < FirstFlash.Length;
                int frame = first ? RoundPixel(First * 30) + i : RoundPixel(Second * 30) + i - FirstFlash.Length;
                double flash = first ? FirstFlash[i] : SecondFlash[i - FirstFlash.Length];
                random = new PixelFxRandom(unchecked(seed * 977 + frame));
                arcs[i] = new List<Path>();
                for (int j = 0; j < 4; j++)
                {
                    int dir = j % 2 == 0 ? -1 : 1;
                    double length = random.Range(10, 30) * (0.6 + 0.4 * flash);
                    double y = HitY + random.Range(-2, 3);
                    Tree(arcs[i], ref random, HitX + dir, HitY - 1, HitX + dir * length, y, 0.35, 0.5, 0.6, 1);
                }
            }
        }
    }
}
