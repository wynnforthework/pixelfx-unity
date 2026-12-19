using System;
using static System.Math;
using static PixelFx.PixelFxRandom;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/burn-away.js and transitions/_lib.js.
    internal sealed partial class BurnAwayEffect
    {
        private const int Area = Width * Height;

        // Keep the most recently used immutable field pair for thumbnail, preview and playback.
        private static Fields recent;
        private sealed class Fields
        {
            internal readonly int Seed;
            internal readonly Field Closing, Opening;
            internal readonly double X, Y;
            internal readonly float[] Heat = new float[Area], Fleck = new float[Area],
                Jitter = new float[Area], Vein = new float[Area];
            internal readonly byte[] Phase = new byte[Area];

            internal Fields(int seed)
            {
                Seed = seed;
                Closing = new Field((x, y) =>
                {
                    double u = (x - 160) / 160, v = (y - 90) / 90;
                    return (1 - Pow(Pow(u, 4) + Pow(v, 4), 0.25)) * 90
                        + 14 * TransitionNoise.Fbm(x / 44, y / 44, seed, 3)
                        + 2.4 * TransitionNoise.Fbm(x / 7, y / 7, seed + 9, 2) + 7 * (0.5 - y / Height);
                });

                int openSeed = seed + 1;
                var rng = new PixelFxRandom(openSeed * 31 + 5);
                X = 160 + rng.Range(-26, 26);
                Y = 90 + rng.Range(-14, 6);
                var spots = new (double X, double Y, double Delay)[2];
                for (int j = 0; j < 2; j++)
                    spots[j] = (X + (2 * j - 1) * rng.Range(70, 110), Y + rng.Range(-40, 40), rng.Range(30, 44));
                Opening = new Field((x, y) =>
                {
                    double d = Distance(x - X, y - Y);
                    foreach (var spot in spots)
                        d = Min(d, spot.Delay + Distance(x - spot.X, y - spot.Y) * 1.15);
                    return d + 13 * TransitionNoise.Fbm(x / 40, y / 40, openSeed + 21, 3)
                        + 2.4 * TransitionNoise.Fbm(x / 7, y / 7, openSeed + 33, 2);
                });
                for (int i = 0; i < Area; i++)
                {
                    int x = i % Width, y = i / Width;
                    Heat[i] = (float)(0.5 + 0.5 * TransitionNoise.Noise(x / 13.0, y / 13.0, seed + 41));
                    Phase[i] = (byte)Min(63, Floor((0.5 + 0.5 * TransitionNoise.Noise(x / 23.0, y / 23.0, seed + 43)) * 64));
                    Fleck[i] = At(x, y, seed + 45) < 0.04 ? (float)(9 + 22 * At(x, y, seed + 47)) : 0;
                    Jitter[i] = (float)((At(x, y, seed + 49) - 0.5) * 1.5);
                    double rx = x * 0.8 + y * 0.6, ry = y * 0.8 - x * 0.6;
                    Vein[i] = (float)Min(Abs(TransitionNoise.Noise(rx / 11, ry / 9, seed + 61)),
                        Abs(TransitionNoise.Noise(ry / 5.5, rx / 5, seed + 63)) * 1.5);
                }
            }

            private static double Distance(double dx, double dy)
            {
                dx /= 160;
                dy /= 90;
                return Sqrt(dx * dx + dy * dy) * 90;
            }
        }

        private sealed class Field
        {
            internal readonly float[] Value = new float[Area], Scale = new float[Area], NormalY = new float[Area];
            internal readonly int[] Order = new int[Area];
            internal readonly double Low = double.PositiveInfinity, High = double.NegativeInfinity;

            internal Field(Func<double, double, double> sample)
            {
                for (int i = 0; i < Area; i++)
                {
                    double v = sample(i % Width + 0.5, i / Width + 0.5);
                    Value[i] = (float)v;
                    Low = Min(Low, v);
                    High = Max(High, v);
                    Order[i] = i;
                }
                for (int i = 0; i < Area; i++)
                {
                    int x = i % Width, y = i / Width;
                    int xa = Max(0, x - 1), xb = Min(Width - 1, x + 1);
                    int ya = Max(0, y - 1), yb = Min(Height - 1, y + 1);
                    double gx = ((double)Value[y * Width + xb] - Value[y * Width + xa]) / (xb - xa);
                    double gy = ((double)Value[yb * Width + x] - Value[ya * Width + x]) / (yb - ya);
                    double length = Sqrt(gx * gx + gy * gy);
                    Scale[i] = (float)(1 / Max(0.45, Min(3, length)));
                    NormalY[i] = length > 1e-6 ? (float)(gy / length) : 0;
                }
                // JS uses a stable sort. Equal float values must emit particles in raster order.
                Array.Sort(Order, (a, b) => Value[a] == Value[b] ? a.CompareTo(b) : Value[a].CompareTo(Value[b]));
            }

            internal int Below(double threshold)
            {
                int a = 0, b = Area;
                while (a < b)
                {
                    int m = (a + b) >> 1;
                    if (Value[Order[m]] < threshold) a = m + 1;
                    else b = m;
                }
                return a;
            }
        }
    }
}
