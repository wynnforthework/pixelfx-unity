using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/_lib.js. Field adapted from Sprite Fusion fog,
    // copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class WeatherField
    {
        private readonly int width, height;
        private readonly float[] values;

        internal WeatherField(int seed, int width, int height, params int[] cells)
        {
            this.width = width;
            this.height = height;
            values = new float[width * height];
            double amplitude = 0.5, total = 0;
            foreach (int n in cells)
            {
                double size = (double)width / n;
                int rows = Max(1, (int)Floor(height / size + 0.5));
                for (int y = 0; y < height; y++)
                {
                    double gy = y / (double)height * rows;
                    int iy = (int)Floor(gy), nextY = (iy + 1) % rows;
                    double v = gy - iy, sy = v * v * (3 - 2 * v);
                    for (int x = 0; x < width; x++)
                    {
                        double gx = x / size;
                        int ix = (int)Floor(gx), nextX = (ix + 1) % n;
                        double u = gx - ix, sx = u * u * (3 - 2 * u);
                        double a = PixelFxRandom.At(ix, iy, seed, n), b = PixelFxRandom.At(nextX, iy, seed, n);
                        double c = PixelFxRandom.At(ix, nextY, seed, n), d = PixelFxRandom.At(nextX, nextY, seed, n);
                        double top = a + (b - a) * sx, bottom = c + (d - c) * sx;
                        int index = y * width + x;
                        values[index] = (float)(values[index] + (top + (bottom - top) * sy) * amplitude);
                    }
                }
                total += amplitude;
                amplitude *= 0.5;
            }
            for (int i = 0; i < values.Length; i++) values[i] = (float)(values[i] / total);
        }

        internal double Sample(double u, double v)
        {
            int x = (int)Floor(u), y = (int)Floor(v);
            double fx = u - x, fy = v - y;
            int x0 = x & (width - 1), x1 = (x + 1) & (width - 1);
            int y0 = (y & (height - 1)) * width, y1 = ((y + 1) & (height - 1)) * width;
            double a = values[y0 + x0], b = values[y0 + x1], c = values[y1 + x0], d = values[y1 + x1];
            return a + (b - a) * fx + (c - a + (a - b - c + d) * fx) * fy;
        }
    }
}
