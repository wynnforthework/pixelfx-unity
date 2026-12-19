using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/summon-rise.js. Construct once for every seed and palette.
    internal static class SummonRiseBeast
    {
        internal const int Size = 46, Half = Size / 2;
        private const int Count = Size * Size;
        private const double C = 22.5;
        // The first occupied part wins. Shading still uses the entire underlying shape.
        private enum Part { Empty, Head, Horns, Arms, Shoulders, Chest, Waist, Legs, Tail }

        internal struct Cell
        {
            internal int Shade;
            internal float Rim, Down;
            internal double Fade;
        }

        internal static readonly Cell[] Cells = new Cell[Count];
        internal static readonly (int X, int Y, double Fade)[] Outline;
        internal static readonly int[] Top = new int[Size];
        internal static readonly (int X, int Y)[] Eyes = { (20, 12), (19, 12), (24, 12), (25, 12) };
        internal static readonly (int X, int Y)[] Tusks = { (19, 16), (18, 15), (25, 16), (26, 15) };
        internal static readonly int[] Glints = { -4, 2 };
        internal const int EyeY = 12 - Size;

        private static double Dissolve(int x, int y) =>
            0.06 + 0.86 * (0.55 * (1 - (double)y / Size) + 0.45 * PixelFxRandom.At(x, y, 3));

        static SummonRiseBeast()
        {
            var parts = BuildParts();
            var visible = new Part[Count];
            for (int i = 0; i < Count; i++)
                for (int p = 1; p < parts.Length; p++)
                    if (parts[p][i] != 0)
                    {
                        visible[i] = (Part)p;
                        break;
                    }

            Part At(int x, int y) => (uint)x < Size && (uint)y < Size ? visible[y * Size + x] : Part.Empty;
            var outline = new List<(int, int, double)>();
            for (int y = -1; y <= Size; y++)
            for (int x = -1; x <= Size; x++)
                if (At(x, y) == Part.Empty && (At(x - 1, y) != 0 || At(x + 1, y) != 0 ||
                    At(x, y - 1) != 0 || At(x, y + 1) != 0))
                    outline.Add((x, y, Dissolve(x, Min(Size - 1, Max(0, y)))));
            Outline = outline.ToArray();
            for (int x = 0; x < Size; x++)
                while (Top[x] < Size && At(x, Top[x]) == Part.Empty) Top[x]++;

            // A tusk may extend outside the head mask.
            foreach (var point in Tusks) Cells[point.Y * Size + point.X].Fade = Dissolve(point.X, point.Y);
            var scratch = new float[Count];
            for (int p = 1; p < parts.Length; p++)
            {
                var mask = parts[p];
                Blur(mask, scratch);
                double Value(int x, int y) => (uint)x < Size && (uint)y < Size ? mask[y * Size + x] : 0;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = y * Size + x;
                    if ((int)visible[i] != p) continue;
                    double gx = Value(x + 1, y) - Value(x - 1, y), gy = Value(x, y + 1) - Value(x, y - 1);
                    double length = Sqrt(gx * gx + gy * gy);
                    if (length == 0) length = 1e-6;
                    double nx = -gx / length, ny = -gy / length, edge = Min(1, length / 0.28);
                    float ambient = (float)(0.42 + edge * (0.4 * Max(0, -ny) + 0.14 * Max(0, -nx)
                        - 0.3 * Max(0, ny) - 0.08 * Max(0, nx)));
                    bool crease = (int)At(x + 1, y) > p || (int)At(x - 1, y) > p ||
                        (int)At(x, y + 1) > p || (int)At(x, y - 1) > p;
                    int shade = crease ? 0 : ambient > 0.74 ? 4 : ambient > 0.56 ? 3 : ambient > 0.36 ? 2 : 1;
                    if (visible[i] == Part.Horns && shade > 0) shade = Min(4, shade + (y < 3 ? 2 : 1));
                    double gap = Abs(x + 0.5 - C) < 7 && y > 27 ? 0.3 : 1;
                    double rim = At(x, y + 1) == 0 ? 1 : At(x, y + 2) == 0 ? 0.5 : 0;
                    Cells[i] = new Cell
                    {
                        Shade = (visible[i] == Part.Horns ? SummonRiseEffect.Horn : SummonRiseEffect.Body) + shade,
                        Rim = (float)(rim * gap), Down = (float)(edge * Max(0, ny) * gap), Fade = Dissolve(x, y)
                    };
                }
            }
        }

        private static void Blur(float[] pixels, float[] scratch)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    double sum = 0;
                    for (int u = Max(0, x - 2); u <= Min(Size - 1, x + 2); u++) sum += pixels[y * Size + u];
                    scratch[y * Size + x] = (float)(sum / 5);
                }
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    double sum = 0;
                    for (int v = Max(0, y - 2); v <= Min(Size - 1, y + 2); v++) sum += scratch[v * Size + x];
                    pixels[y * Size + x] = (float)(sum / 5);
                }
            }
        }

        private static float[][] BuildParts()
        {
            var parts = new float[(int)Part.Tail + 1][];
            for (int i = 1; i < parts.Length; i++) parts[i] = new float[Count];
            float[] current = null;
            void Ellipse(double cx, double cy, double rx, double ry)
            {
                for (int y = Max(0, (int)Floor(cy - ry)); y <= Min(Size - 1, Ceiling(cy + ry)); y++)
                for (int x = Max(0, (int)Floor(cx - rx)); x <= Min(Size - 1, Ceiling(cx + rx)); x++)
                {
                    double dx = (x + 0.5 - cx) / rx, dy = (y + 0.5 - cy) / ry;
                    if (dx * dx + dy * dy <= 1) current[y * Size + x] = 1;
                }
            }

            void Stroke(double start, double end, params (double X, double Y)[] points)
            {
                var lengths = new double[points.Length];
                double total = 0, distance = 0;
                for (int i = 1; i < points.Length; i++)
                {
                    double dx = points[i].X - points[i - 1].X, dy = points[i].Y - points[i - 1].Y;
                    total += lengths[i] = Sqrt(dx * dx + dy * dy);
                }
                for (int i = 1; i < points.Length; distance += lengths[i], i++)
                {
                    int n = (int)Ceiling(lengths[i] * 3) + 1;
                    var a = points[i - 1];
                    var b = points[i];
                    for (int j = 0; j <= n; j++)
                    {
                        double t = (double)j / n, r = start + (end - start) * ((distance + lengths[i] * t) / total);
                        Ellipse(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, r, r);
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                double X(double d) => C + side * d;
                current = parts[(int)Part.Horns];
                Stroke(2.3, 0.45, (X(4), 11), (X(8), 8), (X(12), 6.5), (X(15), 4), (X(16), 1.5), (X(15.2), 0));
                current = parts[(int)Part.Shoulders];
                Ellipse(X(10), 16, 7, 5);
                Ellipse(X(8.5), 19.5, 5.5, 4.2);
                current = parts[(int)Part.Arms];
                Stroke(4, 3.2, (X(14.5), 16.5), (X(17.5), 22), (X(18.5), 28));
                Stroke(3.4, 2.8, (X(18.5), 28), (X(19), 33), (X(19.2), 36.5));
                Ellipse(X(19.2), 37.8, 3, 2.3);
                Stroke(0.9, 0.4, (X(17.2), 39), (X(16.6), 41.8));
                Stroke(0.9, 0.4, (X(19.2), 39.5), (X(19.3), 42.6));
                Stroke(0.9, 0.4, (X(21.2), 38.8), (X(22), 41.4));
                current = parts[(int)Part.Legs];
                Stroke(4, 3, (X(5.5), 31), (X(8), 37), (X(7.5), 42));
                Ellipse(X(8.5), 44.3, 4.2, 1.7);
            }
            current = parts[(int)Part.Tail];
            Stroke(2.3, 0.6, (C, 30), (C + 0.5, 36), (C + 2.5, 41.5), (C + 7, 44.6), (C + 12.5, 44.2), (C + 14.5, 42.5));
            current = parts[(int)Part.Chest];
            Ellipse(C, 22.5, 8.2, 7.5);
            current = parts[(int)Part.Waist];
            Ellipse(C, 29.5, 6.2, 4.5);
            current = parts[(int)Part.Head];
            Ellipse(C, 12.5, 5.2, 4.6);
            Ellipse(C, 16, 4.2, 2.8);
            return parts;
        }
    }
}
