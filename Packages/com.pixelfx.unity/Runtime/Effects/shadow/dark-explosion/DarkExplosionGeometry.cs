using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/dark-explosion.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class DarkExplosionEffect
    {
        // The maximum arm length is 60. Keep two cells of padding for the rim.
        private readonly bool[] star = new bool[125 * 125];
        private int starExtent;

        private void Sphere(double radius, double t, double heat)
        {
            if (radius < 0.6) return;
            double extent = radius + 12 * heat + 2;
            int limit = (int)Ceiling(extent);
            for (int row = -limit; row < limit; row++)
            for (int col = -limit; col < limit; col++)
            {
                double x = col + 0.5, y = row + 0.5;
                double d = Sqrt(x * x + y * y);
                if (d > extent) continue;
                if (d < radius - 0.5)
                {
                    bool crescent = radius - d < 1.4 && Cos(Atan2(y, x) - 0.8) > 0.55;
                    bool glint = radius > 8 && Square(x + radius * 0.45) + Square(y + radius * 0.45) < 1.6;
                    painter.Dot(col, CenterY + row, colors[crescent ? 2 : glint ? 3 : 0]);
                    continue;
                }

                double edge = d - (radius - 0.5);
                if (edge < 1)
                {
                    uint rim = Sin(Atan2(y, x) * 7 + t * 9) > -0.6 ? White : colors[7];
                    painter.Dot(col, CenterY + row, rim);
                    painter.Light(col, CenterY + row, rim, 0.4);
                    continue;
                }

                // Two waves travel in opposite directions along the rim. Bend the tips upward.
                double angle = Atan2(y + edge * 0.6, x), top = Max(0, -Sin(angle));
                double a = (angle - t * 0.9) * 9, b = (angle + t * 1.7) * 15;
                double first = Pow(0.5 + 0.5 * Cos(a), 3) *
                    (0.55 + 0.45 * FireDrawing.Noise(t * 7 + Floor(a / Tau + 0.5) * 3.7, 1));
                double second = Pow(0.5 + 0.5 * Cos(b), 4) *
                    (0.5 + 0.5 * FireDrawing.Noise(t * 11 + Floor(b / Tau + 0.5) * 5.1, 2));
                double height = heat * (0.3 + 0.95 * top) * (1.5 + 12 * Max(0, first) + 6 * Max(0, second));
                if (edge > height + 1) continue;
                double u = (edge - 1) / height;
                uint ink = u < 0.18 ? White : colors[u < 0.4 ? 7 : u < 0.62 ? 6 : u < 0.84 ? 5 : 4];
                painter.Dot(col, CenterY + row, ink, u < 0.8 ? 1 : (1 - u) * 5);
                if (u < 0.6 && ((col + row) & 1) == 0)
                    painter.Light(col, CenterY + row, ink, 0.25 * (1 - u));
            }
        }

        private static bool InStar(double x, double y, double length, double c, double s)
        {
            double u = Abs(x * c + y * s) / length, v = Abs(-x * s + y * c) / length;
            return u < 1 && v < 1 && Min(u, v) <= 0.176776695296637 &&
                Pow(u, 0.4) + Pow(v, 0.4) <= 1;
        }

        private void DrawStar(double length, double rotation, double cut, uint rim)
        {
            starExtent = (int)Ceiling(length) + 2;
            int size = 2 * starExtent + 1;
            double c = Cos(rotation), s = Sin(rotation);
            double c2 = Cos(rotation + PI / 4), s2 = Sin(rotation + PI / 4);
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                double x = i - starExtent + 0.5, y = j - starExtent + 0.5;
                star[j * size + i] = InStar(x, y, length, c, s) || InStar(x, y, length * 0.5, c2, s2);
            }

            // A one-pixel spine keeps the four long arms connected all the way to the tips.
            for (int arm = 0; arm < 4; arm++)
            {
                double angle = rotation + arm * PI / 2;
                c = Cos(angle);
                s = Sin(angle);
                for (double d = 0; d < length - 1; d += 0.5)
                {
                    int x = (int)Floor(c * d) + starExtent, y = (int)Floor(s * d) + starExtent;
                    star[y * size + x] = true;
                }
            }
            for (int j = 1; j < size - 1; j++)
            for (int i = 1; i < size - 1; i++)
            {
                int n = j * size + i, x = i - starExtent, y = j - starExtent;
                if (star[n]) painter.Dot(x, CenterY + y, colors[0]);
                else if (Square(x + 0.5) + Square(y + 0.5) >= cut * cut &&
                    (star[n - 1] || star[n + 1] || star[n - size] || star[n + size]))
                    painter.Dot(x, CenterY + y, rim);
            }
        }

        private void ClearStarLight()
        {
            int size = 2 * starExtent + 1;
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
                if (star[j * size + i]) painter.ClearLight(i - starExtent, (int)CenterY + j - starExtent);
        }
    }
}
