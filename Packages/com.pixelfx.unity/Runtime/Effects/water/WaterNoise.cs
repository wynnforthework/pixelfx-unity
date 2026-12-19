using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/math.js. A zero period leaves the respective axis unwrapped.
    internal abstract partial class WaterEffect
    {
        protected static double Noise(double x, double y, int pattern, int periodX = 0, int periodY = 0)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double u = x - ix, v = y - iy;
            u = u * u * (3 - 2 * u);
            v = v * v * (3 - 2 * v);
            int x0 = Wrap(ix, periodX), x1 = Wrap(ix + 1, periodX);
            int y0 = Wrap(iy, periodY), y1 = Wrap(iy + 1, periodY);
            double a = PixelFxRandom.At(x0, y0, pattern), b = PixelFxRandom.At(x1, y0, pattern);
            double c = PixelFxRandom.At(x0, y1, pattern), d = PixelFxRandom.At(x1, y1, pattern);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        private static int Wrap(int value, int period) =>
            period == 0 ? value : (value % period + period) % period;
    }
}
