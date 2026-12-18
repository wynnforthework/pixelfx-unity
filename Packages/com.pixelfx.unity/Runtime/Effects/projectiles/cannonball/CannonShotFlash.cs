using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class CannonShotEffect
    {
        // Patch PixelFX projectiles/_lib.js flash, with the cannon's two main
        // lobes and six shorter rays. Limit downward rays at the ground.
        private readonly (double Offset, double C, double S, double Length, double Width, double Core)[] lobes =
            new (double, double, double, double, double, double)[8];

        private void DrawFlash(int frame)
        {
            double k = (frame == 1 ? 1 : frame == 2 ? 1.15 : 0.8) * 1.3;
            lobes[0] = (0, 1, 0, 12 * k, 5 * k, 0.55);
            lobes[1] = (2, 1, 0, (24 + jitter[0] * 8) * k, 2.2 * k, 0.4);
            for (int i = 0; i < 6; i++)
            {
                double a = (i < 3 ? -1 : 1) * (0.4 + i % 3 * 0.45 + jitter[i + 1] * 0.2);
                double down = Sin(Angle + a);
                double length = (8 + jitter[i + 7] * 7) * k * (frame == 3 ? 0.7 : 1);
                if (down > 0.1) length = Min(length, (-muzzleY - 3) / down);
                lobes[i + 2] = (2, Cos(a), Sin(a), length, 1.6 * k, 0.25);
            }
            double extent = lobes[1].Length + 4;
            painter.Shade(4 - extent, muzzleY - extent, 4 + extent, muzzleY + extent, (Self: this, frame),
                static (px, py, state) => (state.Self.FlashPixel(px, py, state.frame), 1.0));
            if (frame == 1)
            {
                painter.Circle(7, muzzleY - 1, 7.5, fire[7]);
                painter.Circle(7, muzzleY - 1, 6.5, White);
            }
        }

        private uint FlashPixel(double px, double py, int frame)
        {
            double dx = px - 4, dy = py - muzzleY;
            double along = dx * Cosine + dy * Sine, across = -dx * Sine + dy * Cosine;
            double depth = 1.6 - Sqrt((along - 0.5) * (along - 0.5) + across * across);
            bool core = depth > 0.6, warm = false;
            foreach (var lobe in lobes)
            {
                double u = (along - lobe.Offset) * lobe.C + across * lobe.S;
                if (u < -1.5 || u > lobe.Length + 1) continue;
                double v = Abs(-(along - lobe.Offset) * lobe.S + across * lobe.C);
                double k = Max(0, u) / lobe.Length;
                double radius = lobe.Width * Pow(Max(0, 1 - k), 0.8) * Min(1, 0.45 + k * 3);
                depth = Max(depth, radius - v);
                if (u < lobe.Length * lobe.Core && v <= radius * 0.5) core = true;
                if (radius - v > radius * 0.4) warm = true;
            }
            int cell = (int)Floor(px) * 73 + (int)Floor(py) * 151;
            depth += (PixelFxRandom.At(cell, frame) - 0.5) * 0.5;
            if (depth < -0.85) return 0;
            if (depth < 0) return fire[4 - frame];
            if (core) return frame == 1 ? White : fire[frame == 2 ? 7 : 5];
            if (warm) return fire[frame == 1 ? 7 : frame == 2 ? 6 : 4];
            return fire[frame == 1 ? 6 : frame == 2 ? 4 : 3];
        }
    }
}
