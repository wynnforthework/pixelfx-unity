using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/jellyfish.js. See NOTICE.txt.
    internal sealed partial class JellyfishEffect
    {
        private readonly CritterGrid bell = new CritterGrid(-22, -28, 44, 36);
        private static readonly double[] Lights = { 0.14, 0.42, 0.78 };

        private readonly struct Bell
        {
            internal readonly double x, y, width, height, squeeze;

            internal Bell(double t)
            {
                t = Wrap(t, Period);
                double u = t % Beat / Beat;
                squeeze = u < 0.16 ? Cubic(u / 0.16) : u < 0.22 ? 1 :
                    u < 0.72 ? Lerp(1, -0.14, Ease((u - 0.22) / 0.5)) : Lerp(-0.14, 0, Ease((u - 0.72) / 0.28));
                x = 2 * Sin(t / Period * Tau);
                y = u < 0.42 ? -6 * Cubic(Unit((u - 0.04) / (0.42 - 0.04))) : -6 + 6 * Ease((u - 0.42) / 0.58);
                width = 32 * (1 - 0.3 * squeeze);
                height = 18 * (1 + 0.24 * squeeze);
            }

            internal double Half(double h)
            {
                if (h > height) return -1;
                double result = width / 2 * Sqrt(Max(0, 1 - Sq(Max(0, h) / height)));
                if (h < height * 0.3) result -= squeeze * 2.4 * (1 - h / (height * 0.3));
                return result;
            }
        }

        private static double Sq(double v) => v * v;
        private static double Cubic(double u) => 1 - Pow(1 - u, 3);
        private static double Ease(double u) => (1 - Cos(PI * u)) / 2;

        private void DrawBell(Bell b, double t)
        {
            int bx = RoundPixel(b.x), by = RoundPixel(b.y);
            bell.Clear();
            for (int y = -26; y <= 3; y++)
            for (int x = -20; x <= 20; x++)
            {
                double dx = x + 0.5 + bx - b.x, h = b.y - (y + 0.5 + by);
                double scallop = 1.1 * Max(0, Sin(dx / (b.width / 2) * PI * 4 + PI / 2));
                if (h >= -scallop && Abs(dx) <= b.Half(Max(0, h))) bell.Set(x, y, colors[3]);
            }
            bell.MeasureDepth();
            double lx = b.x - b.width * 0.22, ly = b.y - b.height * 0.78;
            for (int y = -26; y <= 3; y++)
            for (int x = -20; x <= 20; x++)
            {
                int depth = bell.Depth(x, y);
                if (depth == 0) continue;
                double px = x + bx + 0.5, py = y + by + 0.5, dx = px - b.x, h = b.y - py, v = h / b.height;
                double inner = Sq(dx / (b.width * 0.36)) + Sq(Max(0, h) / (b.height * 0.66));
                int tone = 3;
                double alpha = 0.26 + 0.2 * Unit(v);
                if (inner > 0.8 && inner < 1.12 && h > 0.5) (tone, alpha) = (4, 0.55);
                if (h < 1) (tone, alpha) = (5, 0.85);
                if (depth == 2) (tone, alpha) = (v > 0.5 && dx < 0 ? 5 : 4, 0.75);
                if (depth == 1) (tone, alpha) = (dx < 0 && v > 0.25 ? 6 : 5, 0.92);
                if (depth == 2 && dx < -1 && v > 0.45 && Sq(px - lx) + Sq(py - ly) < 26) (tone, alpha) = (7, 1);
                bell.Set(x, y, colors[tone], alpha);
            }
            for (int side = -1; side <= 1; side += 2)
            for (int h = 2; h < b.height - 2; h++)
            {
                double x = b.x + side * 0.62 * b.Half(h) * 0.9 - bx, y = b.y - h - by;
                if (bell.Depth(x, y) >= 3) bell.Set(x, y, colors[4], 0.5);
            }
            double pulse = 0.5 + 0.5 * b.squeeze, cy = b.y - b.height * 0.42, rx = b.width * 0.2, ry = b.height * 0.2;
            for (int y = (int)Floor(cy - ry); y <= cy + ry; y++)
            for (int x = (int)Floor(b.x - rx); x <= b.x + rx; x++)
            {
                double d = Sq((x + 0.5 - b.x) / rx) + Sq((y + 0.5 - cy) / ry);
                if (d > 1 || bell.Depth(x - bx, y - by) < 2) continue;
                bell.Set(x - bx, y - by, colors[d < 0.3 ? 6 : d < 0.65 ? 5 : 4], d < 0.3 ? 0.9 : 0.6);
            }
            bell.Outline(colors, static (_, _, _, ny, c) => ny > 0 ? 0u : c[1], 0.9);
            bell.Draw(painter, bx, by);
            painter.Glow(b.x, b.y - b.height * 0.45, 30 + 6 * b.squeeze, colors[4], 0.22 + 0.12 * pulse);
            painter.Glow(b.x, b.y - b.height * 0.45, 11, colors[6], 0.14 + 0.16 * pulse);
            for (int side = -1; side <= 1; side += 2)
            foreach (double q in Lights)
            {
                double x = b.x + side * b.Half(0.5) * q, tw = 0.6 + 0.4 * Sin(t / Period * Tau * 3 + q * 9 + side);
                painter.Dot(x, b.y + 1, colors[tw > 0.85 ? 11 : 10]);
                painter.Glow(x, b.y + 1, 4, colors[10], 0.4 * tw);
            }
        }
    }
}
