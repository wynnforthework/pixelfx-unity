using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/math.js. A zero period leaves that axis unwrapped.
    internal static class SciFiNoise
    {
        internal static double TileFbm(double x, double y, int width, int height, int seed, int octaves)
        {
            double sum = 0, weight = 0, amplitude = 0.5;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileNoise(x, y, width, height, unchecked(seed + i * 101)) * amplitude;
                weight += amplitude;
                amplitude *= 0.5;
                x *= 2;
                y *= 2;
                width *= 2;
                height *= 2;
            }
            return sum / weight;
        }

        private static int Wrap(int value, int period) => period == 0 ? value : (value % period + period) % period;

        internal static double TileNoise(double x, double y, int width, int height, int seed)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            int x0 = Wrap(ix, width), x1 = Wrap(ix + 1, width);
            int y0 = Wrap(iy, height), y1 = Wrap(iy + 1, height);
            double a = PixelFxRandom.At(x0, y0, seed), b = PixelFxRandom.At(x1, y0, seed);
            double c = PixelFxRandom.At(x0, y1, seed), d = PixelFxRandom.At(x1, y1, seed);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }
    }
}
