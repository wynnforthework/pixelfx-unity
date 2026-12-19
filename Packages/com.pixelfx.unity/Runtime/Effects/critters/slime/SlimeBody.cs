using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/slime.js. See NOTICE.txt.
    internal sealed partial class SlimeEffect
    {
        private readonly CritterGrid body = new CritterGrid(-30, -64, 60, 66);

        private double Half(double v)
        {
            if (v < 0 || v > 1) return -1;
            const double middle = 0.4;
            if (v >= middle) return width / 2 * Sqrt(1 - Sq((v - middle) / (1 - middle)));
            double q = (middle - v) / middle, h = v * height;
            double half = width / 2 * Sqrt(Max(0, 1 - roundness * q * q));
            if (h < 3) half -= 3 - Sqrt(9 - Sq(3 - h));
            return half;
        }

        private bool Inside(double x, double y)
        {
            double v = (bottom - y) / height, half = Half(v);
            return half >= 0 && Abs(x - lean * v * height) <= half;
        }

        private void Body(double t)
        {
            double reach = width / 2 + 3, cx = lean * 0.45 * height, cy = bottom - height * 0.5;
            double lx = cx - width * 0.24, ly = cy - height * 0.36;
            bool Lit(double x, double y, double k) => Inside(lx + (x - lx) / k, ly + (y - ly) / k);
            body.Clear();
            for (int py = (int)Floor(bottom - height - 1); py <= bottom; py++)
            for (int px = (int)Floor(-reach); px <= reach; px++)
            {
                double x = px + 0.5, y = py + 0.5;
                if (!Inside(x, y)) continue;
                int tone = Lit(x, y, 0.42) ? 5 : Lit(x, y, 0.7) ? 4 : 3;
                double v = (bottom - y) / height, alpha = 0.92;
                if (v < 0.3 && Inside(x, y + 1.4)) tone = !Inside(x, y + 2.4) ? 5 : v < 0.2 ? 4 : tone;
                if (!Inside(x + 2, y + 2.4)) (tone, alpha) = (2, 1);
                double angle = Atan2(y - cy, (x - cx) * (height / width));
                if (!Inside(x - 1.6, y - 1.6) && Inside(x - 0.7, y - 0.7) && angle > -2.75 && angle < -1.55)
                    (tone, alpha) = (angle > -2.45 && angle < -1.8 ? 6 : 5, 1);
                if (tone == 2 && Inside(x + 1, y + 1.2) && angle > 0.3 && angle < 1.5) tone = 4;
                body.Set(px, py, colors[tone], alpha);
            }
            int hx = RoundPixel(cx - width * 0.27), hy = RoundPixel(cy - height * 0.14);
            if (Inside(hx - 1, hy) && Inside(hx + 1, hy + 1))
            {
                body.Set(hx, hy, colors[6]);
                body.Set(hx, hy + 1, colors[5]);
            }
            Face(t);
            if (t <= Pop)
            {
                double v = Lerp(0.18, 0.86, Sq(t / Pop)), x = lean * v * height - Half(v) * Lerp(0.35, 0.05, t / Pop);
                double y = bottom - v * height;
                body.Set(x, y, colors[6]);
                body.Set(x + 1, y, colors[5]);
                body.Set(x, y + 1, colors[5]);
                body.Set(x + 1, y + 1, colors[4]);
            }
            body.Outline((cy, colors), static (_, y, nx, ny, s) => s.colors[ny < 0 && nx <= 0 && y < s.cy ? 1 : 0]);
            body.Draw(painter);
        }

        private void Face(double t)
        {
            int ey = RoundPixel(bottom - height * 0.47), ex = Max(3, RoundPixel(width * 0.16));
            int center = RoundPixel(lean * 0.47 * height);
            bool air = flight >= 0, shut = age < 0.16 && !air;
            double wind = t >= Squat && t < Lift ? Unit((t - Squat) / (Up - Squat)) : 0;
            int look = air ? (flight < 0.45 ? -1 : flight > 0.7 ? 1 : 0) : 0;
            int size = Max(1, Min(5, RoundPixel(4 * (1 + stretch * 0.8) - wind * 2 + (air && flight < 0.6 ? 1 : 0))));
            for (int side = -1; side <= 1; side += 2)
            {
                int x = center + side * ex - (side > 0 ? 1 : 0);
                if (shut)
                {
                    int a = side < 0 ? 0 : 1;
                    body.Set(x + a, ey - 1, colors[0]);
                    body.Set(x + 1 - a, ey, colors[0]);
                    body.Set(x + a, ey + 1, colors[0]);
                }
                else if (t > 0.22 && t < 0.29)
                {
                    body.Set(x, ey + 1, colors[0]);
                    body.Set(x + 1, ey + 1, colors[0]);
                }
                else
                {
                    int top = ey + 2 - size + look, offset = look > 0 ? 1 : 0;
                    for (int j = 0; j < size; j++)
                    {
                        body.Set(x, top + j, colors[0]);
                        body.Set(x + 1, top + j, colors[0]);
                    }
                    body.Set(x + offset, top + offset, colors[6]);
                    if (size >= 4) body.Set(x + 1, top + size - 1, colors[2]);
                }
            }
            if (shut) return;
            int mouth = RoundPixel(bottom - height * 0.31);
            bool open = air && flight < 0.75;
            for (int x = center - 1; x <= center; x++)
            {
                body.Set(x, mouth, colors[open ? 0 : 1]);
                if (open) body.Set(x, mouth + 1, colors[1]);
            }
        }
    }
}
