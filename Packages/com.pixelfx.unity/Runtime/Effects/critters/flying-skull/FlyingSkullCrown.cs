using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/flying-skull.js. See NOTICE.txt.
    internal sealed partial class FlyingSkullEffect
    {
        private static readonly (double width, double height, int color)[] Layers =
            { (1, 1, 6), (0.76, 0.86, 4), (0.54, 0.68, 2), (0.3, 0.42, 0) };
        private readonly (double x, double y, double h, double w, double n)[] flames =
            new (double, double, double, double, double)[18];

        // Keep the source's stable outside-in order separately for the two sides of the skull.
        private void BuildCrown()
        {
            int i = 0;
            for (int side = -1; side <= 1; side += 2)
                flames[i++] = (side * 11, -5, 10, 1.8, 61 + side * 13 + seed * 5.0);
            for (int d = 10; d >= 0; d -= 2)
            for (int x = -d; x <= d; x += Max(1, 2 * d))
                flames[i++] = (x, Top(x) + 3, 13 + 13 * (1 - Sq(x / 11.0)),
                    2.3 + PixelFxRandom.At(x + 20, seed, 3) * 0.8, 37 + x * 3 + seed * 11.0);
            for (double d = 5; d >= 0; d -= 2.5)
            for (double x = -d; x <= d; x += Max(1, 2 * d))
                flames[i++] = (x, Top(x) + 1.5, 5 + 3 * PixelFxRandom.At((int)(x * 4 + 20), seed, 5),
                    1.6, 91 + x * 5 + seed * 7.0);
        }

        private static double Noise(double t, int frequency, double offset, int key)
        {
            // Reduce large seed offsets before the noise helper converts cell indices to Int32.
            double x = t / Period * frequency + offset;
            if (x >= int.MaxValue || x <= int.MinValue) x %= frequency;
            return SciFiNoise.TileNoise(x, 0.5, frequency, 0, key);
        }

        private void Crown(double t, double x, double y, double k, double lean, double stretch, bool front)
        {
            foreach (var layer in Layers)
            for (int i = front ? 13 : 0; i < (front ? flames.Length : 13); i++)
            {
                var f = flames[i];
                double leap = Max(0, Noise(t, 6, f.n * 3.1, 70) - 0.55) * 1.6;
                double h = (f.h + 0.25 * f.h * Noise(t, 8, f.n * 1.7, 5) + f.h * leap) * (0.9 + 0.1 * k);
                double sway = Noise(t, 5, f.n, 40) * 2 + lean * h * 0.9 - Max(-2, Min(2, f.x * 0.25));
                if (front) sway *= 0.6;
                double width = front ? f.w : f.w * (1 - 0.25 * Abs(lean));
                double height = h * (1 + stretch) * layer.height;
                for (int row = 0; row <= height; row++)
                {
                    double u = row / Max(1, height);
                    double half = width * layer.width * Pow(1 - u, 0.85) * Min(1, (row + 1.5) / 3.5)
                        + Noise(t, 22, row * 0.45, unchecked((int)(long)f.n)) * 0.5;
                    if (half < 0.3) continue;
                    double cx = x + f.x + sway * u * u * layer.height
                        + Noise(t, 10, row * 0.2, unchecked((int)(long)(f.n + 7))) * u * 1.1;
                    int end = RoundPixel(cx + half), py = RoundPixel(y + f.y - row);
                    for (int px = RoundPixel(cx - half); px <= end; px++)
                        painter.Dot(px, py, heat[layer.color]);
                }
            }
        }
    }
}
