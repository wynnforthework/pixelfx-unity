using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/_lib.js stoneShape and drawRock. See NOTICE.txt.
    internal sealed class NatureStone
    {
        private const double Tau = 2 * PI;

        internal static int Shape(ref PixelFxRandom random, (double X, double Y)[] points, int count = 0)
        {
            if (count == 0) count = (int)random.Range(5, 8);
            double start = random.Range(0, Tau), squash = random.Range(0.7, 1);
            for (int i = 0; i < count; i++)
            {
                double angle = start + (i + random.Range(-0.28, 0.28)) * Tau / count;
                double radius = random.Range(0.72, 1.12);
                points[i] = (Cos(angle) * radius, Sin(angle) * radius * squash);
            }
            return count;
        }

        // Reuse the polygon and face grid for every tumbling stone. Zero marks the exterior.
        private readonly (double X, double Y, double Angle, double Light)[] corners = new (double, double, double, double)[8];
        private readonly byte[] rockFaces = new byte[64 * 64];

        internal void Draw(PixelPainter painter, uint[] colors, double x, double y, double size, double angle,
            (double X, double Y)[] points, int count, double alpha = 1, bool white = false)
        {
            if (size < 1.4)
            {
                painter.Dot(x, y, colors[5], alpha);
                painter.Dot(x + 1, y, colors[3], alpha);
                return;
            }

            double ca = Cos(angle), sa = Sin(angle);
            for (int i = 0; i < count; i++)
            {
                var (u, v) = points[i];
                double vx = (u * ca - v * sa) * size, vy = (u * sa + v * ca) * size;
                corners[i] = (vx, vy, Atan2(vy, vx), 0);
            }
            for (int i = 0; i < count; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % count];
                double ex = b.X - a.X, ey = b.Y - a.Y;
                double length = Sqrt(ex * ex + ey * ey);
                if (length == 0) length = 1;
                double nx = ey / length, ny = -ex / length;
                double light = nx * -0.6 + ny * -0.8;
                corners[i].Light = nx * (a.X + b.X) + ny * (a.Y + b.Y) < 0 ? -light : light;
            }

            int pad = (int)Ceiling(size * 1.25);
            int x0 = (int)Floor(x) - pad - 1, y0 = (int)Floor(y) - pad - 1, n = Min(62, 2 * pad + 3);
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                double dx = x0 + i + 0.5 - x, dy = y0 + j + 0.5 - y;
                bool inside = false;
                for (int k = 0, last = count - 1; k < count; last = k++)
                {
                    var a = corners[k];
                    var b = corners[last];
                    if ((a.Y > dy) != (b.Y > dy) && dx < (b.X - a.X) * (dy - a.Y) / (b.Y - a.Y) + a.X)
                        inside = !inside;
                }
                int index = j * 64 + i;
                rockFaces[index] = 0;
                if (!inside) continue;
                double theta = Atan2(dy, dx);
                rockFaces[index] = 1;
                for (int k = 0; k < count; k++)
                {
                    double start = corners[k].Angle, delta = (theta - start) % Tau;
                    double span = (corners[(k + 1) % count].Angle - start) % Tau;
                    if (delta < 0) delta += Tau;
                    if (span < 0) span += Tau;
                    if (delta > span) continue;
                    rockFaces[index] = (byte)(k + 1);
                    break;
                }
            }

            bool At(int i, int j) => (uint)i < n && (uint)j < n && rockFaces[j * 64 + i] != 0;
            for (int j = -1; j <= n; j++)
            for (int i = -1; i <= n; i++)
            {
                int px = x0 + i, py = y0 + j;
                if (!At(i, j))
                {
                    if (At(i - 1, j) || At(i + 1, j) || At(i, j - 1) || At(i, j + 1))
                        painter.Dot(px, py, colors[0], alpha);
                    continue;
                }
                if (white)
                {
                    painter.Dot(px, py, White, alpha);
                    continue;
                }
                double light = corners[rockFaces[j * 64 + i] - 1].Light;
                int shade = light > 0.55 ? 6 : light > 0.15 ? 5 : light > -0.3 ? 4 : 3;
                if (!At(i - 1, j) || !At(i + 1, j) || !At(i, j - 1) || !At(i, j + 1))
                    shade = light > 0.3 ? 7 : light < -0.2 ? 2 : shade;
                painter.Dot(px, py, colors[shade], alpha);
            }
        }
    }
}
