using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/power-star.js. See NOTICE.txt.
    internal sealed partial class PowerStarEffect
    {
        private static readonly double LightAngle = Atan2(-0.8, -0.6);
        private readonly PickupLayer star = new PickupLayer(44, 44);

        // Split each point into two faces. Reject samples outside the segment joining
        // the tip to its adjacent valley, then light the face and central ridge separately.
        private void DrawStar(double cy, double rotation, double scale)
        {
            int top = (int)Floor(cy) - 21;
            star.Begin(-21, top);
            for (int y = top; y < top + 42; y++)
            for (int x = -21; x < 21; x++)
            {
                double dx = (x + 0.5) / scale, dy = (y + 0.5 - cy) / scale, radius = Sqrt(dx * dx + dy * dy);
                if (radius > Outer + 0.5) continue;
                double polar = Atan2(dy, dx), angle = ((polar - rotation + PI / 2) % Tau + Tau) % Tau;
                int sector = (int)Floor(angle / (PI / 5)), half = sector % 2;
                double tip = (sector / 2 + half) * (Tau / 5) - PI / 2 + rotation;
                int sign = half != 0 ? -1 : 1;
                double valley = tip + sign * (PI / 5);
                double tx = Cos(tip) * Outer, ty = Sin(tip) * Outer, ex = Cos(valley) * 5.2 - tx, ey = Sin(valley) * 5.2 - ty;
                if (((dx - tx) * ey - (dy - ty) * ex) * (-tx * ey + ty * ex) < 0) continue;
                double light = Cos(tip + sign * (PI / 2) - LightAngle), facing = Cos(tip - LightAngle);
                bool ridge = Abs(Sin(polar - tip)) * radius < 0.6;
                if (radius < 1.2) star[x, y] = White;
                else if (ridge) star[x, y] = facing > 0.3 ? White : colors[facing > -0.4 ? 6 : 5];
                else star[x, y] = colors[light > 0.6 ? 6 : light > 0.15 ? 5 : light > -0.35 ? 4 : light > -0.75 ? 3 : 2];
            }
            star.Outline(Hex(0x1a0e04));
            star.Draw(painter);
        }

        private void DrawRays(double phase, double y, double swell)
        {
            PickupDrawing.Shadow(painter, 0, 9 + 2 * swell, 0.7);
            double spin = phase * (Tau / 10 * 2);
            for (int i = 0; i < 10; i++)
            {
                bool shortRay = i % 2 != 0;
                double a = spin + i * Tau / 10, length = (shortRay ? 22 : 34) * (1 + 0.18 * swell);
                double ca = Cos(a), sa = Sin(a), width = shortRay ? 0.06 : 0.09;
                // Restrict the scan to the projected cone plus its soft edge.
                double pad = 2 + length * width;
                int left = (int)Floor(Min(0, ca * length) - pad), right = (int)Ceiling(Max(0, ca * length) + pad);
                int top = (int)Floor(y + Min(0, sa * length) - pad), bottom = (int)Ceiling(y + Max(0, sa * length) + pad);
                for (int row = top; row <= bottom; row++)
                for (int col = left; col <= right; col++)
                {
                    double x = col + 0.5, dy = row + 0.5 - y, d = x * ca + dy * sa;
                    if (d < 8 || d > length) continue;
                    double q = Abs(x * sa - dy * ca), half = 0.5 + d * width;
                    if (q > half + 1.5) continue;
                    double k = (0.32 + 0.22 * swell) * (q < half ? 1 : 1 - (q - half) / 1.5)
                        * Pow(1 - d / length, 1.2) * Min(1, (d - 8) / 4);
                    painter.Light(col, row, colors[q < half * 0.5 ? 6 : 5], k);
                }
                if (shortRay) continue;
                const double start = Outer + 3;
                double end = Min(length * 0.88, sa > 0.05 ? (-2 - y) / sa : double.PositiveInfinity);
                if (end > start)
                    painter.Line(ca * start, y + sa * start, ca * end, y + sa * end, (colors, swell),
                        static (u, s) => (s.colors[u < 0.35 ? 6 : 5], (u < 0.5 ? 1 : 1.6 - u * 1.4) * (0.75 + 0.35 * s.swell)));
            }
        }
    }
}
