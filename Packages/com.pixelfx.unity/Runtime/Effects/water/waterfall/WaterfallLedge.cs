using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/waterfall.js. See NOTICE.txt.
    internal sealed partial class WaterfallEffect
    {
        // Geometry stays fixed for the lifetime of a renderer. Only the wet faces and trickles move.
        private sealed class Ledge
        {
            private const int Rows = 26;
            private readonly (double X, double Y, double Rx, double Ry)[] lumps;
            private readonly int left, top, columns;
            private readonly sbyte[] ids;
            private readonly float[] lighting;

            internal Ledge(int w, int h, int seed)
            {
                left = -w - 29;
                top = -h - 15;
                columns = w + 21 - left + 1;
                ids = new sbyte[columns * Rows];
                lighting = new float[ids.Length];
                lumps = new (double, double, double, double)[]
                {
                    (-w - 11, -h - 4, 13, 10), (w + 8, -h - 2, 9, 7.5), (0, -h + 3.5, w + 3, 4.2),
                    (-w - 21, -h + 4, 7, 5.5), (w + 15, -h + 4.5, 5, 4), (-2, -h - 5, w + 7, 6.5),
                };
                for (int j = 0; j < Rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    double x = left + i + 0.5, y = top + j + 0.5, z = -1e9, lit = 0;
                    int best = -1;
                    for (int k = 0; k < lumps.Length; k++)
                    {
                        var lump = lumps[k];
                        double nx = (x - lump.X) / lump.Rx, ny = (y - lump.Y) / lump.Ry, d = nx * nx + ny * ny;
                        if (d >= 1) continue;
                        double nz = Sqrt(1 - d), depth = nz * lump.Ry + (k == 5 ? -6 : k == 2 ? -3 : k > 2 ? -1 : 0);
                        if (depth <= z) continue;
                        z = depth;
                        best = k;
                        lit = nx * -0.55 + ny * -0.72 + nz * 0.42;
                    }
                    int index = j * columns + i;
                    ids[index] = (sbyte)best;
                    lighting[index] = (float)(lit + 0.2 * Noise(x * 0.32, y * 0.32, seed + 70));
                }
            }

            private int At(int i, int j) => i < 0 || j < 0 || i >= columns || j >= Rows ? -1 : ids[j * columns + i];

            internal void Draw(WaterfallEffect effect, double phase)
            {
                int w = effect.width, h = effect.height, seed = effect.seed;
                var p = effect.painter;
                var c = effect.colors;
                for (int row = -h; row <= -h + 20; row++)
                for (int col = -w - 26; col <= w + 18; col++)
                {
                    double dx = (col + 0.5 + 4) / (w + 22), dy = (row + 0.5 + h) / 20;
                    double k = 1 - Sqrt(dx * dx + dy * dy);
                    if (k > 0) p.BlendPixel(col, row, Rock[0], 0.4 * Min(1, k * 3));
                }
                for (int j = 0; j < Rows; j++)
                for (int i = 0; i < columns; i++)
                {
                    int k = At(i, j), x = left + i, y = top + j;
                    if ((k == 2 || k == 5 || k < 0) && y >= -h - 5 && y < -h + 1 && Abs(x + 0.5) < w + 1.5) continue;
                    int right = At(i + 1, j), below = At(i, j + 1);
                    if (k < 0)
                    {
                        if (At(i - 1, j) >= 0 || right >= 0 || At(i, j - 1) >= 0 || below >= 0) p.Dot(x, y, Rock[0]);
                        continue;
                    }
                    if ((right >= 0 && right < k) || (below >= 0 && below != k))
                    {
                        p.Dot(x, y, Rock[1]);
                        continue;
                    }
                    double l = lighting[j * columns + i];
                    uint ink = Rock[l > 0.9 ? 5 : l > 0.64 ? 4 : l > 0.3 ? 3 : l > -0.05 ? 2 : 1];
                    if (k == 5) ink = Rock[l > 0.7 ? 3 : l > 0.2 ? 2 : 1];
                    if (At(i, j - 1) < 0 && l > 0.25) ink = Rock[5];
                    if (Abs(x + 0.5) < w + 6 && y > -h - 9)
                    {
                        ink = Rock[l > 0.9 ? 4 : l > 0.64 ? 3 : l > 0.3 ? 2 : 1];
                        if (l > 0.3 && Noise(x * 0.9, y * 0.6 - phase * 8, seed + 71, periodY: 8) > 0.42)
                            ink = c[l > 0.6 ? 6 : 4];
                    }
                    p.Dot(x, y, ink);
                }
                for (int q = 0; q < 3; q++)
                {
                    var l = lumps[q % 2];
                    int cx = (int)Floor(l.X + (q == 2 ? -0.5 : 0.15) * l.Rx);
                    int cy = (int)Floor(l.Y + l.Ry * (q == 2 ? 0.1 : -0.25));
                    int length = 3 + (int)Floor(PixelFxRandom.At(q, seed + 74) * 4);
                    int dx = PixelFxRandom.At(q, seed + 75) < 0.5 ? 1 : -1;
                    for (int n = 0; n <= length; n++)
                    {
                        int x = cx + RoundPixel(n * 0.6) * dx, y = cy + n, i = x - left, j = y - top;
                        if (At(i, j) < 0 || At(i, j) > 1 || At(i, j + 1) < 0) break;
                        p.Dot(x, y, Rock[n == length ? 1 : 0]);
                        if (n == 0) p.Dot(x - dx, y - 1, Rock[4]);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                for (int y = -h - 2; y < -h + 7; y++)
                {
                    int x = side * (w + 3);
                    double f = ((y * 0.35 - phase * 6) % 1 + 1) % 1;
                    if (At(x - left, y - top) >= 0) p.Dot(x, y, c[f < 0.3 ? 6 : 3]);
                }
            }
        }
    }
}
