using System;
using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/storm-cloud.js. All cloud lobes contribute
    // to one density field so their contours and lighting merge at intersections.
    internal sealed partial class StormCloudEffect
    {
        private const int CloudBase = -100, Top = -156, FieldTop = Top - 6;
        private const int Rows = CloudBase + 8 - FieldTop;
        private const double Threshold = 0.35;
        private static readonly double VisibleRadius = Sqrt(1 - Sqrt(Threshold));
        private static readonly (int X, int Y, int Radius, double Squash)[] Billows =
        {
            (-6, -132, 17, 1), (18, -127, 14, 1), (-28, -122, 12, 1), (38, -118, 10, 1), (0, -142, 12, 1),
            (14, -149, 19, 0.38), (40, -148, 14, 0.34),
            (-48, -113, 10, 1), (55, -110, 9, 1), (-17, -115, 13, 1), (22, -113, 12, 1),
            (-42, -104, 11, 1), (-10, -104, 12, 1), (20, -104, 11, 1), (48, -103, 9, 1),
            (-63, -104, 7, 1), (66, -103, 6, 1)
        };

        // Match the Float32Array rounding in the original after each contribution.
        private struct Cell
        {
            internal float Density, SlopeX, SlopeY, Light;
        }

        private readonly Cell[] field = new Cell[Width * Rows];
        private readonly double[] lowerEdge = new double[Width];

        private static double Smooth(double t) => t * t * (3 - 2 * t);

        // Periodic along X for scrolling textures, unwrapped on both axes for circular paths.
        private static double Noise(double x, double y, int period, int stream)
        {
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double u = Smooth(x - ix), v = Smooth(y - iy);
            if (period > 0)
            {
                ix %= period;
                if (ix < 0) ix += period;
            }
            int right = period > 0 && ix + 1 == period ? 0 : ix + 1;
            double a = PixelFxRandom.At(ix, iy, stream), b = PixelFxRandom.At(right, iy, stream);
            double c = PixelFxRandom.At(ix, iy + 1, stream), d = PixelFxRandom.At(right, iy + 1, stream);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        private void DrawWisps(double phase)
        {
            var random = new PixelFxRandom(seed, 13);
            for (int i = 0; i < 6; i++)
            {
                double x0 = random.Range(-60, 60), y0 = CloudBase + random.Range(3, 9);
                double rx = random.Range(10, 20), ry = random.Range(1.3, 2.2);
                double age = (phase + random.Range(0, 1)) % 1, fade = Pow(Sin(PI * age), 0.8);
                double center = x0 + 16 * (age - 0.5);
                for (int y = (int)Floor(y0 - ry - 1); y <= y0 + ry + 1; y++)
                for (int x = (int)Floor(center - rx - 1); x <= center + rx + 1; x++)
                {
                    double dx = (x + 0.5 - center) / rx, dy = (y + 0.5 - y0) / ry;
                    double nz = Noise((x + 0.5) * 0.35 + 10 * phase + i * 7, (y + 0.5) * 0.5, 10, seed + 20 + i);
                    double value = (1 - dx * dx - dy * dy) * fade + 0.6 * nz - 0.25;
                    if (value > 0)
                        painter.BlendPixel(x, y, cloud[value > 0.4 ? 2 : 3], Min(0.6, 0.2 + value * 0.7));
                }
            }
        }

        private double DrawCloud(double phase, int litIndex, double power)
        {
            Array.Clear(field, 0, field.Length);
            double cos = Cos(phase * 2 * PI), sin = Sin(phase * 2 * PI);
            double Loop(double radius, int stream) => Noise(cos * radius + 50, sin * radius + 50, 0, stream);
            double lightX = 0, lightY = 0, lightRadius = 0;
            for (int i = 0; i < Billows.Length; i++)
            {
                var b = Billows[i];
                bool top = b.Y < -112 && b.Squash == 1;
                double wave = Sin(PI * ((phase + i * 0.37) % 1)), boil = 0.82 + 0.3 * (wave * wave);
                double x = b.X + 3.5 * Loop(0.7, seed + i) + (b.Squash < 1 ? 4 * Loop(0.5, seed + i + 90) : 0);
                double y = b.Y + 2 * Loop(0.7, seed + i + 30) - (top ? 4 * (boil - 0.97) : 0);
                double r = b.Radius * (top ? boil : 1 + 0.08 * Loop(0.6, seed + i + 60)) / VisibleRadius;
                AddBillow(x, y, r, b.Squash, i == litIndex ? power : 0);
                if (i != litIndex) continue;
                lightX = x;
                lightY = y;
                lightRadius = r * VisibleRadius * (b.Squash < 1 ? 1.6 : 2.2);
            }
            ShadeCloud(phase);
            if (power > 0) painter.Glow(lightX, lightY, lightRadius, colors[4], 0.4 * power);
            painter.Glow(0, -122, 80, colors[2], 0.05 + 0.22 * power);
            return lightX;
        }

        private void AddBillow(double cx, double cy, double radius, double squash, double power)
        {
            double r2 = radius * radius, ry = radius * squash;
            int left = Max(0, (int)Floor(cx - radius + OriginX)), right = Min(Width, (int)Ceiling(cx + radius + OriginX));
            int top = Max(0, (int)Floor(cy - ry - FieldTop)), bottom = Min(Rows, (int)Ceiling(cy + ry - FieldTop));
            for (int y = top; y < bottom; y++)
            {
                double dy = (y + FieldTop + 0.5 - cy) / squash;
                for (int x = left; x < right; x++)
                {
                    double dx = x - OriginX + 0.5 - cx, d2 = (dx * dx + dy * dy) / r2;
                    if (d2 >= 1) continue;
                    double u = 1 - d2, density = u * u;
                    ref Cell cell = ref field[y * Width + x];
                    cell.Density = (float)(cell.Density + density);
                    cell.SlopeX = (float)(cell.SlopeX + (-4 * u * dx) / r2);
                    cell.SlopeY = (float)(cell.SlopeY + (-4 * u * dy) / (r2 * squash));
                    if (power > 0) cell.Light = (float)(power * (0.25 + 0.75 * density));
                }
            }
        }

        private void ShadeCloud(double phase)
        {
            for (int x = 0; x < Width; x++)
                lowerEdge[x] = CloudBase + 1.5 * Noise((x - OriginX + 0.5) * 0.12 + 9 * phase, 3, 9, seed + 5);

            for (int y = 0; y < Rows; y++)
            {
                double cy = y + FieldTop + 0.5;
                double height = 1 - 2 * Clamp((cy - Top) / (CloudBase - Top), 0, 1);
                for (int x = 0; x < Width; x++)
                {
                    ref Cell cell = ref field[y * Width + x];
                    if (cell.Density < Threshold - 0.06) continue;
                    double cx = x - OriginX + 0.5, floor = lowerEdge[x];
                    double cut = Smooth(Clamp((cy - (floor - 3)) / 3, 0, 1));
                    double value = cell.Density * (1 - cut) + 0.05 * Noise(cx * 0.21 + 18 * phase, cy * 0.21, 18, seed);
                    if (value < Threshold) continue;

                    double gx = cell.SlopeX, gy = cell.SlopeY, length = Sqrt(gx * gx + gy * gy);
                    if (length == 0) length = 1;
                    double light = -(gx * 0.42 + gy * 0.9) / length;
                    double edge = Min(1, length * 5) * (value < Threshold + 0.08 ? 1 : 0.55);
                    double shade = 2.7 + 2.2 * height + 1.3 * light * edge +
                        0.4 * Noise(cx * 0.16 + 12 * phase, cy * 0.16, 12, seed + 9);
                    if (value < Threshold + 0.05 && light > 0.3 && height > -0.5) shade++;
                    if (cy > floor - 6) shade--;
                    int index = Clamp((int)Floor(shade + 0.5), 0, cloud.Length - 1);
                    if (cell.Light > 0)
                    {
                        double flash = cell.Light * (0.7 + 0.6 * Noise(cx * 0.2 - 14 * phase, cy * 0.2, 14, seed + 3));
                        if (flash > 0.12) index += (int)Floor(flash * 5.5 + 0.5);
                    }
                    uint ink = index < cloud.Length ? cloud[index] : colors[Min(6, 3 + index - cloud.Length)];
                    painter.Dot(cx, cy, ink);
                }
            }
        }
    }
}
