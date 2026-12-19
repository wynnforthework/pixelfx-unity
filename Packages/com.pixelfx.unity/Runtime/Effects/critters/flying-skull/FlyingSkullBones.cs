using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/flying-skull.js. See NOTICE.txt.
    internal sealed partial class FlyingSkullEffect
    {
        private readonly CritterGrid skull = new CritterGrid(-14, -20, 28, 40);
        private static readonly (int x, int y)[] Nose =
            { (-1, 1), (0, 1), (-2, 2), (-1, 2), (0, 2), (1, 2), (-2, 3), (1, 3) };
        private static readonly (int x, int y)[] Crack =
            { (4, -16), (4, -15), (5, -14), (5, -13), (4, -12), (5, -11), (6, -10), (6, -9) };
        private static readonly uint Socket = Hex(0x120a0c);

        private static int Jaw(double t)
        {
            double Burst(double a, double b) => t <= a || t >= b ? 0 : Sqrt(Sin(PI * ((t - a) / (b - a))));
            double chatter = Max(0, Sin(t / Period * Tau * 22)) * 2.4 * Max(Burst(0.15, 0.75), Burst(1.3, 1.95));
            return RoundPixel(Max(chatter, Burst(1.95, 2.3) * 3.4));
        }

        private static double Sq(double v) => v * v;
        private static double Top(double x) => -6 - 10.5 * Sqrt(Max(0, 1 - Sq(x / 11)));
        private static double Brow(double x) => -6.6 + (8.5 - Abs(x)) * 0.3;
        private static bool Head(double x, double y) => Sq(x / 11) + Sq((y + 6) / 10.5) <= 1 ||
            y >= -3 && y <= 6.5 && Abs(x) <= Lerp(10.2, 7.2, (y + 3) / 9.5);
        private static bool Hollow(double x, double y) =>
            Sq((Abs(x) - 5.1) / 3.3) + Sq((y + 2.9) / 3.3) <= 1 && y > Brow(x);
        private static bool Chin(double x, double v) =>
            v >= 0 && v <= 5.5 && Abs(x) <= 7.4 - v * 0.45 - (v > 4 ? (v - 4) * 1.2 : 0);

        private void Bones(int open)
        {
            skull.Clear();
            uint warm = Mix(colors[15], colors[6], 0.45), rim = Mix(colors[14], colors[5], 0.3);
            for (int py = -17; py <= 8; py++)
            for (int px = -12; px <= 12; px++)
            {
                double x = px + 0.5, y = py + 0.5, ax = Abs(x);
                if (!Head(x, y)) continue;
                bool Lit(double k) => Head(-4 + (x + 4) / k, -15 + (y + 15) / k);
                uint c = colors[Lit(0.45) ? 14 : Lit(0.74) ? 13 : 12];
                if (ax > 8.2 && y > -7 && y < -1) c = colors[x < 0 ? 12 : 11];
                if (!Head(x + 2, y + 2.2) || x > 0 && !Head(x + 2.6, y)) c = colors[11];
                if (!Head(x + 1, y + 1.2) && y > 2) c = colors[10];
                if (!Head(x, y - 1.5)) c = ax < 7 ? warm : rim;
                else if (!Head(x, y - 2.5) && ax < 6) c = rim;
                if (y > Brow(x) - 1.2 && y < Brow(x) + 0.4 && ax > 1.6 && ax < 8.6)
                    c = colors[x < 0 ? 13 : 12];
                if (ax > 6.2 && ax < 9.2 && y > 0 && y < 2) c = colors[x < 0 ? 14 : 12];
                if (y > 6)
                {
                    if (ax > 6.4) continue;
                    bool gap = px == -6 || px == -3 || px == 2 || px == 5;
                    c = colors[gap ? 10 : x < 0 ? 14 : 13];
                }
                skull.Set(px, py, c);
            }
            for (int y = -7; y <= 1; y++)
            for (int x = -9; x <= 9; x++)
                if (Hollow(x + 0.5, y + 0.5))
                    skull.Set(x, y, Hollow(x + 0.5, y + 1.8) ? Socket : Mix(colors[11], colors[4], 0.55));
            foreach (var (x, y) in Nose) skull.Set(x, y, y == 3 ? colors[10] : Socket);
            skull.Set(-1, 3, colors[11]);
            skull.Set(0, 3, colors[11]);
            foreach (var (x, y) in Crack)
            {
                skull.Set(x, y, colors[10]);
                skull.Set(x - 1, y, colors[14]);
            }
            skull.Set(7, -7, colors[10]);
            skull.Set(8, -6, colors[10]);

            int jaw = 8 + open;
            for (int py = 4; py <= jaw + 6; py++)
            for (int px = -8; px <= 8; px++)
            {
                double x = px + 0.5, v = py + 0.5 - jaw, ax = Abs(x);
                int tone;
                if (ax > 6.6 && ax < 8.1 && v < 2) tone = x < 0 ? 12 : 11;
                else if (!Chin(x, v)) continue;
                else if (v < 1.5)
                {
                    bool gap = px == -5 || px == -2 || px == 1 || px == 4;
                    tone = ax > 6 ? (x < 0 ? 13 : 12) : gap ? 10 : v < 1 ? 14 : 13;
                }
                else tone = !Chin(x + 1.6, v + 1.6) ? 10 : v < 2.5 && x < 0 ? 13 : 12;
                skull.Set(px, py, colors[tone]);
            }
            for (int y = 8; y < jaw; y++)
            for (int x = -6; x <= 5; x++)
                skull.Set(x, y, y == jaw - 1 ? Mix(Socket, colors[3], 0.5) : Socket);
            skull.Outline(colors, static (_, _, _, ny, c) => ny < 0 ? Mix(c[9], c[1], 0.75) : c[9]);
        }
    }
}
