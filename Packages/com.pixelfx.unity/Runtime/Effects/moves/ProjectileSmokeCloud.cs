using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX projectiles/_lib.js cloud(). Share scratch buffers across launch and flight.
    // Quantize opacity only after their puffs have merged.
    internal sealed class ProjectileSmokeCloud
    {
        private readonly (double X, double Y, double Radius, double Alpha, double Brightness, double Warmth)[] puffs;
        private int count, left, top, right, bottom;
        private float[] densityField = new float[4096], brightnessField = new float[4096], warmthField = new float[4096];
        private float[] scratch = new float[4096], blurred = new float[4096];

        internal ProjectileSmokeCloud(int capacity = 132)
        {
            puffs = new (double, double, double, double, double, double)[capacity];
        }

        internal void Clear()
        {
            count = 0;
            left = top = int.MaxValue;
            right = bottom = int.MinValue;
        }

        internal void Add(double x, double y, double radius, double alpha, double brightness, double warmth)
        {
            puffs[count++] = (x, y, radius, alpha, brightness, warmth);
            left = Min(left, (int)Floor(x - radius) - 1);
            top = Min(top, (int)Floor(y - radius) - 1);
            right = Max(right, (int)Ceiling(x + radius) + 1);
            bottom = Max(bottom, (int)Ceiling(y + radius) + 1);
        }

        internal void Draw(PixelPainter painter, uint[] colors, uint[] warm, double density, double maxAlpha,
            double lit, double offsetX = 0, double offsetY = 0)
        {
            if (count == 0) return;
            int width = right - left + 1, height = bottom - top + 1, size = width * height;
            if (size > densityField.Length)
            {
                int capacity = Max(size, densityField.Length * 2);
                densityField = new float[capacity];
                brightnessField = new float[capacity];
                warmthField = new float[capacity];
                scratch = new float[capacity];
                blurred = new float[capacity];
            }
            else
            {
                Array.Clear(densityField, 0, size);
                Array.Clear(brightnessField, 0, size);
                Array.Clear(warmthField, 0, size);
            }
            for (int n = 0; n < count; n++)
            {
                var q = puffs[n];
                double r = q.Radius;
                for (int y = (int)Floor(q.Y - r); y <= Ceiling(q.Y + r); y++)
                for (int x = (int)Floor(q.X - r); x <= Ceiling(q.X + r); x++)
                {
                    double dx = x + 0.5 - q.X, dy = y + 0.5 - q.Y;
                    double d = (dx * dx + dy * dy) / (r * r);
                    if (d >= 1) continue;
                    int i = (y - top) * width + x - left;
                    double k = Sqrt(1 - d) * q.Alpha;
                    densityField[i] = (float)(densityField[i] + k);
                    brightnessField[i] = (float)(brightnessField[i] + k * q.Brightness);
                    warmthField[i] = (float)(warmthField[i] + k * q.Warmth * (0.5 + 0.5 * Clamp(0.5 + dx / r, 0, 1)));
                }
            }

            Blur(densityField, scratch, width, height, 1);
            Blur(scratch, blurred, height, width, width);
            // Each screen pixel samples the cell containing its center in tracer space.
            int dxScreen = (int)Ceiling(offsetX - 0.5), dyScreen = (int)Ceiling(offsetY - 0.5);
            for (int y = 1; y < height - 1; y++)
            for (int x = 1; x < width - 1; x++)
            {
                int i = y * width + x;
                double d = densityField[i];
                if (d < 0.05) continue;
                double alpha = Min(maxAlpha, Ceiling((1 - Exp(-d * density)) * 6) / 6);
                double gy = (double)blurred[i + width] - blurred[i - width];
                double gx = (double)blurred[i + 1] - blurred[i - 1];
                double up = Clamp(0.5 + Atan((gy * 0.9 + gx * 0.35) / (blurred[i] * 0.16 + 0.03)) * 0.42 * lit, 0, 1);
                double w = warmthField[i] / d;
                double value = brightnessField[i] / d * (0.3 + 0.7 * up) * (colors.Length - 1) + 0.25 + w * 1.5;
                int j = Clamp((int)Floor(value + 0.5), 0, colors.Length - 1);
                uint ink = w > 0.03 ? Mix(colors[j], warm[j], Min(0.9, Ceiling(w * 10) / 10)) : colors[j];
                painter.BlendPixel(x + left + dxScreen, y + top + dyScreen, ink, alpha);
            }
        }

        private static void Blur(float[] input, float[] output, int length, int lines, int stride)
        {
            for (int line = 0; line < lines; line++)
            {
                int start = stride == 1 ? line * length : line;
                double sum = 0;
                for (int j = 0; j <= 2; j++) sum += input[start + j * stride];
                for (int j = 0; j < length; j++)
                {
                    int i = start + j * stride;
                    output[i] = (float)(sum * 0.2);
                    if (j >= 2) sum -= input[i - 2 * stride];
                    if (j + 3 < length) sum += input[i + 3 * stride];
                }
            }
        }
    }
}
