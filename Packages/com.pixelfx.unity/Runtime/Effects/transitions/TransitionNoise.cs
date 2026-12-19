using static System.Math;
using static PixelFx.PixelFxRandom;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/math.js.
    internal static class TransitionNoise
    {
        internal static double Noise(double x, double y, int seed)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            double a = At(ix, iy, seed), b = At(ix + 1, iy, seed);
            double c = At(ix, iy + 1, seed), d = At(ix + 1, iy + 1, seed);
            double low = a + (b - a) * u, high = c + (d - c) * u;
            return (low + (high - low) * v) * 2 - 1;
        }

        internal static double Fbm(double x, double y, int seed, int octaves)
        {
            double sum = 0, amp = 0.5, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise(x, y, seed + i * 101) * amp;
                norm += amp;
                x *= 2.03;
                y *= 2.03;
                amp *= 0.5;
            }
            return sum / norm;
        }
    }
}
