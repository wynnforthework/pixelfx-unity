using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518, nature/_lib.js. See the package license and NOTICE.txt.
    internal sealed partial class EarthStompEffect : ExplosionParticles
    {
        internal sealed class Look
        {
            internal (double U, int Side, double Depth)[] Notches;
            internal double[] Strata;
            internal double Slope;
            internal int Seed;
            internal (double U, double V)[][] Cracks;
        }

        internal Look MakeLook()
        {
            var look = new Look { Notches = new (double, int, double)[(int)random.Range(3, 6)] };
            for (int i = 0; i < look.Notches.Length; i++)
                look.Notches[i] = (random.Range(0.1, 0.8), Side(), random.Range(0.8, 1.8));
            look.Strata = new double[(int)random.Range(2, 5)];
            for (int i = 0; i < look.Strata.Length; i++)
                look.Strata[i] = random.Range(0.12, 0.8);
            look.Slope = random.Range(-0.25, 0.25);
            look.Seed = (int)random.Range(1, 10000);
            look.Cracks = new[]
            {
                SpikeCrack(random.Range(0.04, 0.16), random.Range(-0.6, -0.1), 1),
                SpikeCrack(random.Range(0.22, 0.4), random.Range(0.1, 0.6), -1),
                SpikeCrack(random.Range(0.42, 0.58), random.Range(-0.4, 0.4), Side()),
            };
            return look;
        }

        private (double U, double V)[] SpikeCrack(double u, double v, int direction)
        {
            var points = new (double, double)[10];
            points[0] = (u, v);
            int count = 1;
            while (count < points.Length)
            {
                u += random.Range(0.03, 0.08);
                v += direction * random.Range(0.05, 0.28) + random.Range(-0.12, 0.12);
                if (u > 0.95 || Abs(v) > 1) break;
                points[count++] = (u, v);
            }
            Array.Resize(ref points, count);
            return points;
        }

        private (double X, double Y)[] FloorCrack(int side, double length)
        {
            var points = new (double, double)[1 + (int)Ceiling(length / 2)];
            int count = 1;
            for (double x = 0; Abs(x) < length;)
            {
                x += side * random.Range(2, 5);
                points[count++] = (x, Floor(random.Range(0, 3)));
            }
            Array.Resize(ref points, count);
            return points;
        }

        // Match the original Float32Array rounding at each scanline edge.
        private readonly (float Left, float Right, float U)[] spikeRows = new (float, float, float)[400];

        private static double SpikeWidth(double w, Look look, double u, int side)
        {
            double width = w / 2 * Pow(Max(0, 1 - u), 0.85) + 0.3;
            foreach (var notch in look.Notches)
                if (notch.Side == side && u > notch.U && u < notch.U + 0.07)
                    width -= notch.Depth * (1 - u * 0.5);
            return Max(0, width);
        }

        private void DrawSpike(double x, double bottom, double h, double w, double lean, Look look,
            bool white = false, double glint = -1, int half = 0, double clip = 1,
            double floor = double.PositiveInfinity, double crack = 0, double heat = 0)
        {
            if (h < 1.5) return;
            int y0 = (int)Floor(bottom - h) - 2;
            int rows = Min(spikeRows.Length, (int)Ceiling(bottom) - y0 + 2);
            for (int row = 0; row < rows; row++)
            {
                double y = y0 + row + 0.5, u = (bottom - y) / h;
                if (u < 0 || u > 1 || y > floor)
                    spikeRows[row] = (float.PositiveInfinity, float.NegativeInfinity, (float)u);
                else
                    spikeRows[row] = ((float)(x + lean * u - SpikeWidth(w, look, u, -1)),
                        (float)(x + lean * u + SpikeWidth(w, look, u, 1)), (float)u);
            }

            bool Inside(int px, int py)
            {
                int row = py - y0;
                if ((uint)row >= rows) return false;
                double fx = px + 0.5, left = spikeRows[row].Left, right = spikeRows[row].Right;
                if (fx < left || fx > right) return false;
                if (clip < 1 && spikeRows[row].U > clip + (PixelFxRandom.At(px, 77) - 0.5) * 0.07) return false;
                if (half == 0) return true;
                double q = (fx - left) / Max(0.5, right - left) * 2 - 1;
                return half < 0 ? q < -0.18 : q >= -0.18;
            }

            int x0 = (int)Floor(x - w / 2 - Abs(lean) - 2), x1 = (int)Ceiling(x + w / 2 + Abs(lean) + 2);
            for (int py = y0 + 1; py < Ceiling(bottom); py++)
            for (int px = x0; px <= x1; px++)
            {
                if (!Inside(px, py))
                {
                    if (py + 0.5 <= floor && (Inside(px - 1, py) || Inside(px + 1, py) || Inside(px, py + 1)
                        || (Inside(px, py - 1) && py < bottom - 1)))
                        painter.Dot(px, py, colors[0]);
                    continue;
                }
                if (white)
                {
                    painter.Dot(px, py, White);
                    continue;
                }

                var row = spikeRows[py - y0];
                double u = row.U, left = row.Left, right = row.Right, fx = px + 0.5;
                int band = 0;
                bool seam = false;
                foreach (double stratum in look.Strata)
                {
                    double d = u * h - stratum * h - look.Slope * (fx - (x + lean * u));
                    if (d > 0) band++;
                    if (Abs(d) < 0.5) seam = true;
                }
                double jog = (PixelFxRandom.At(band, look.Seed) - 0.5) * 0.3;
                double q = (fx - left) / Max(0.5, right - left) * 2 - 1, ridge = -0.18 + jog;
                int shade;
                if (u > 0.93) shade = q < ridge + 0.3 ? 7 : 5;
                else if (Abs(q - ridge) < Max(0.09, 0.55 / Max(1, right - left))) shade = 7;
                else if (q < ridge) shade = fx - left < 1 ? 7 : q < -0.5 + jog ? 6 : 5;
                else shade = right - fx < 1 ? 3 : q < 0.38 + jog ? 4 : 2;
                if (seam && shade < 7) shade--;
                double fleck = PixelFxRandom.At(px * 7 + 3, py * 13 + 5);
                if (fleck < 0.035) shade = q < ridge ? 7 : shade - 1;
                else if (fleck > 0.965) shade--;
                if (glint >= 0 && q < ridge + 0.1)
                {
                    double g = Abs(u - glint);
                    if (g < 0.035) shade = 8;
                    else if (g < 0.07) shade = Max(shade, 7);
                }
                painter.Dot(px, py, shade >= 8 ? White : colors[Max(0, shade)]);
            }

            if (crack <= 0) return;
            foreach (var path in look.Cracks)
            {
                int count = (int)Floor(path.Length * crack);
                for (int k = 1; k < count; k++)
                {
                    var (u0, v0) = path[k - 1];
                    var (u1, v1) = path[k];
                    if (u1 > clip) break;
                    double ax = x + lean * u0 + v0 * SpikeWidth(w, look, u0, v0 < 0 ? -1 : 1), ay = bottom - u0 * h;
                    double bx = x + lean * u1 + v1 * SpikeWidth(w, look, u1, v1 < 0 ? -1 : 1), by = bottom - u1 * h;
                    if (!Inside((int)Floor(ax), (int)Floor(ay)) || !Inside((int)Floor(bx), (int)Floor(by))) continue;
                    if (heat > 0.05)
                    {
                        painter.Line(ax + 1, ay, bx + 1, by, colors[0]);
                        painter.Line(ax, ay, bx, by, glow[heat > 0.7 ? 4 : heat > 0.4 ? 3 : heat > 0.2 ? 2 : 1]);
                        if (k % 2 == 0) painter.Glow(bx, by, 7, glow[2], 0.35 * heat);
                    }
                    else
                    {
                        painter.Line(ax, ay, bx, by, colors[0]);
                        painter.Dot(bx + 1, by - 1, colors[6], 0.7);
                    }
                }
            }
        }

        private int StoneShape((double X, double Y)[] points)
        {
            int count = (int)random.Range(5, 8);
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
        private readonly (double X, double Y, double Angle, double Light)[] corners = new (double, double, double, double)[7];
        private readonly byte[] rockFaces = new byte[64 * 64];

        private void DrawRock(double x, double y, double size, double angle, (double X, double Y)[] points,
            int count, double alpha, bool white = false)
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
