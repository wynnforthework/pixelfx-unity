using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 weather/storm.js and weather/_lib.js.
    // Sprite Fusion lightning and rain, MIT, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormEffect
    {
        private static readonly (int Base, int Count, int Min, int Span, double Aspect, int Speed, double Life)[] Rows =
        {
            (-161, 18, 16, 14, 0.8, 15, 4),
            (-150, 22, 10, 10, 0.85, 10, 3.5),
            (-140, 26, 7, 7, 0.9, 6, 3),
        };

        private readonly (double X, double Height, double Radius)[] rolls = new (double, double, double)[66];
        private readonly int[] starts = new int[4];
        private readonly float[] bottom = new float[3], bulge = new float[3];

        private void Rolls(double t)
        {
            int count = 0;
            for (int j = 0; j < Rows.Length; j++)
            {
                var row = Rows[j];
                starts[j] = count;
                for (int i = 0; i < row.Count; i++)
                {
                    double R(int n) => PixelFxRandom.At(seed, j, i, n);
                    double life = row.Life + R(1) * 3, age = ((t - R(2) * Period) % Period + Period) % Period;
                    if (age >= life) continue;
                    double g = Pow(Sin(PI * (age / life)), 0.6);
                    double rx = row.Min + R(3) * row.Span, ry = rx * row.Aspect;
                    double x = -200 + R(4) * 400 + row.Speed * (age - life / 2);
                    rolls[count++] = (x, ry * g * (0.6 + 0.4 * R(5)), rx * (0.8 + 0.2 * g));
                }
            }
            starts[Rows.Length] = count;
        }

        private static double Source(double x, double y, int sx, int sy, int radius, double power)
        {
            if (power <= 0) return 0;
            double d = Sqrt(Square(x - sx) + Square((y - sy) * 1.5)) / radius;
            return d < 1 ? power * (1 - d) * (1 - d) : 0;
        }

        private double CloudBottom(double x, double drift, double mix)
        {
            double low = -OriginY, sag = 9 * Exp(-Square((x - 40) / 95)) - 3;
            for (int j = 0; j < Rows.Length; j++)
            {
                double u = x * 0.55 + j * 91;
                double undulation = (cloud.Sample(u, 3) * mix + cloud.Sample(u, 60) * (1 - mix) - 0.5) * 2;
                double edge = Rows[j].Base + sag * (0.4 + j * 0.3) + 7 * undulation
                    + 6 * (cloud.Sample(x * 1.8 + j * 61 - drift * (0.5 - j * 0.1), 20 + j * 17) - 0.5);
                double bump = 0;
                for (int i = starts[j]; i < starts[j + 1]; i++)
                {
                    var roll = rolls[i];
                    double dx = (x - roll.X) / roll.Radius;
                    if (dx * dx < 1) bump = Max(bump, roll.Height * Sqrt(1 - dx * dx));
                }
                bottom[j] = (float)(edge + bump);
                bulge[j] = (float)bump;
                low = Max(low, edge + bump);
            }
            return low;
        }

        private void Clouds(double t, double flash, double sheet)
        {
            Rolls(t);
            double leader = t > Lead && t < First ? 0.25 + 0.2 * Sin(t * 70) : 0;
            double pre = t > Lead - 0.5 && t < Lead ? 0.12 * Max(0, Sin((t - Lead) * 41)) : 0;
            double root = flash + leader * 0.5 + pre;
            double far = Blink(t - 8.6, 0.45), early = Blink(t - 0.9, 0.3);
            double drift = 256 * t / Period, mix = Square(Cos(PI * t / Period));
            bool lit = root + sheet + far + early > 0;
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                double cx = x + 0.5, low = CloudBottom(cx, drift, mix), shadow = -999;
                int previous = -1;
                for (int y = -OriginY; y < low; y++)
                {
                    double cy = y + 0.5;
                    int j = 0;
                    while (j < Rows.Length && cy >= bottom[j]) j++;
                    if (j == Rows.Length) { previous = -1; continue; }
                    if (previous >= 0 && previous < j) shadow = cy;
                    previous = j;
                    double depth = bottom[j] - cy, bump = bulge[j], threshold = Bayer(x, y);
                    int level = j == 2 ? 2 : 1;
                    if (depth < 1) level = (j == 0 ? 4 : 5) - (bump > 3 ? 0 : 1);
                    else if (cy - shadow < 1.5 && j > 0) level--;
                    else if (depth < 2 + bump * 0.25 + threshold * 2) level = 3;
                    else if (depth < 6 + bump * 0.4 + threshold * 3) level = 2;
                    else if (j < 2 && cloud.Sample(cx * 0.9 + j * 77 - drift * (0.6 - j * 0.12), cy * 1.7 + j * 31) > 0.6)
                        level++;
                    double illumination = 0;
                    if (lit)
                    {
                        double v = Min(1, Source(cx, cy, RootX, RootY - 6, 150, root)
                            + Source(cx, cy, -96, -146, 120, sheet) + Source(cx, cy, 128, -156, 80, far)
                            + Source(cx, cy, -40, -160, 70, early));
                        if (v > 0.02)
                        {
                            illumination = v;
                            level = Min(8, level + RoundPixel(v * (depth < 1 ? 4.4 : depth < 4 ? 3.8 : 3.1)));
                        }
                    }
                    uint ink = level == 8 ? White : level == 7 ? bolt[4] : colors[level];
                    if (j == 2 && illumination == 0 && depth >= 1) painter.BlendPixel(x, y, ink, 0.75);
                    else painter.Dot(x, y, ink);
                    if (illumination > 0.03) painter.Light(x, y, bolt[3], illumination * (depth < 3 ? 0.4 : 0.22));
                }
            }
        }
    }
}
