using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Shell coordinates run upward from the base. The painter uses positive Y downward.
    internal sealed partial class EggHatchEffect
    {
        private struct Cell
        {
            internal int X, Y, Crack;
            internal double Light;
            internal uint Ink;
        }

        private const int Half = ShellWidth / 2;
        private readonly Cell[] shell = new Cell[ShellWidth * ShellHeight];
        private readonly byte[] distance = new byte[ShellWidth * ShellHeight * 3];

        private static int Index(int x, int y) => y * ShellWidth + x + Half;
        private static int Zig(int x) => Split + 1 - Max(0, Min(ShellWidth - 1, x + Half)) % 3;
        private bool Has(int x, int y) => (uint)(x + Half) < ShellWidth && (uint)y < ShellHeight && shell[Index(x, y)].Ink != 0;
        private bool Inside(int x, int y) => Has(x, y) && (!popped || y < Zig(x));
        private bool Open(int x, int y, int stage) => Has(x, y) && shell[Index(x, y)].Crack < stage;

        private void BuildShell()
        {
            for (int y = 0; y < ShellHeight; y++)
            for (int x = -Half; x < Half; x++)
            {
                double v = (y + 0.5) / ShellHeight, u = (x + 0.5) / Half;
                double half = Sqrt(Max(0, 1 - (2 * v - 1) * (2 * v - 1))) * (1.08 - 0.22 * v);
                if (Abs(u) > half) continue;
                double nx = Max(-1, Min(1, u / Max(0.05, half))), ny = (2 * v - 1) * 0.9;
                double nz = Sqrt(Max(0, 1 - nx * nx - ny * ny));
                double d = nx * -0.72 + ny * 0.5 + nz * 0.48;
                shell[Index(x, y)] = new Cell
                {
                    X = x, Y = y, Light = d, Crack = 3,
                    Ink = d > 0.9 ? White : colors[d > 0.62 ? 5 : d > 0.32 ? 4 : d > 0.02 ? 3 : d > -0.3 ? 2 : 1]
                };
            }
            for (int i = 0; i < shell.Length; i++)
            {
                ref var e = ref shell[i];
                if (e.Ink == 0) continue;
                int x = e.X, y = e.Y;
                bool edge = !Has(x - 1, y) || !Has(x + 1, y) || !Has(x, y - 1) || !Has(x, y + 1);
                double v = (y + 0.5) / ShellHeight;
                double half = Sqrt(Max(0, 1 - (2 * v - 1) * (2 * v - 1))) * (1.08 - 0.22 * v);
                if (edge && (x + 0.5) / Half > 0.25 * half && (2 * v - 1) * 0.9 < 0.55)
                    e.Ink = colors[3];
                else if (!edge && v > 0.12 && PixelFxRandom.At(x, y, 3) < 0.08)
                    e.Ink = e.Light > 0.2 ? speckle : Mix(speckle, colors[1], 0.5);
            }

            Walk(2, 15, -2.2, 3, 0);
            Walk(2, 15, 0.3, 2, 0);
            Walk(-2, 13, -0.6, 3, 1);
            Walk(-2, 13, 2.7, 3, 1);
            Walk(3, 11, 1.9, 2, 1);
            Walk(2, 15, 1.5, 2, 1);
            for (int x = -Half; x < Half; x++)
                if (Has(x, Zig(x))) shell[Index(x, Zig(x))].Crack = 2;

            // Only two halo bands are visible. Cache the nearest squared distance per stage.
            CacheCrackDistances();
        }

        private void CacheCrackDistances()
        {
            for (int i = 0; i < distance.Length; i++) distance[i] = 9;
            foreach (var crack in shell)
            {
                if (crack.Ink == 0 || crack.Crack == 3) continue;
                for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    int d = x * x + y * y;
                    if (d > 7 || !Has(crack.X + x, crack.Y + y)) continue;
                    int i = Index(crack.X + x, crack.Y + y);
                    for (int s = crack.Crack; s < 3; s++)
                    {
                        int offset = s * shell.Length + i;
                        if (distance[offset] > d) distance[offset] = (byte)d;
                    }
                }
            }
        }

        private void Walk(double x, double y, double angle, int length, int stage)
        {
            int px = Round(x), py = Round(y);
            for (int i = 0; i < length; i++)
            {
                double side = (i % 2 == 1 ? 1 : -1) * random.Range(0.6, 1.3);
                angle += random.Range(-0.25, 0.25);
                x += Cos(angle) * 1.8 - Sin(angle) * side * 0.6;
                y += Sin(angle) * 1.8 + Cos(angle) * side * 0.6;
                int nx = Round(x), ny = Round(y), n = Max(Abs(nx - px), Abs(ny - py));
                for (int j = 1; j <= n; j++)
                {
                    int cx = Round(px + (nx - px) * j / (double)n), cy = Round(py + (ny - py) * j / (double)n);
                    if (!Has(cx, cy)) return;
                    ref var cell = ref shell[Index(cx, cy)];
                    if (cell.Crack == 3) cell.Crack = stage;
                }
                px = nx;
                py = ny;
            }
        }

        private void DrawShell(double angle, int stage, double light)
        {
            double ca = Cos(angle), sa = Sin(angle), warmth = Min(1, light * 1.5);
            // The third wobble tips the outline one row below the foot pivot.
            for (int py = -ShellHeight - 4; py <= 1; py++)
            for (int px = -12; px < 12; px++)
            {
                double x = px + 0.5, y = py + 0.5;
                int u = (int)Floor(x * ca + y * sa), v = (int)Floor(x * sa - y * ca);
                if (!Inside(u, v))
                {
                    if (popped && v >= Zig(u) && v <= Zig(u) + 1) continue;
                    if (Inside(u + 1, v) || Inside(u - 1, v) || Inside(u, v + 1) || Inside(u, v - 1))
                        painter.Dot(px, py, colors[0]);
                    continue;
                }
                int i = Index(u, v);
                ref readonly var cell = ref shell[i];
                uint ink = cell.Ink;
                if (popped)
                {
                    if (v >= Zig(u) - 1)
                    {
                        ink = light > 0.9 ? White : light > 0.4 ? glow[2] : light > 0.12 ? glow[1] : colors[4];
                        painter.Light(px, py, glow[1], 0.25 * light);
                    }
                }
                else if (cell.Crack < stage)
                {
                    bool fresh = time - Wobbles[cell.Crack].Start < 0.17;
                    ink = fresh ? White : glow[PixelFxRandom.At(u, v, (int)(time * 20)) < 0.25 + 0.1 * stage ? 1 : 0];
                    painter.Light(px, py, glow[1], 0.14 + 0.06 * stage);
                }
                else if (Open(u, v + 1, stage) || Open(u + 1, v, stage)) ink = colors[cell.Light > 0.3 ? 2 : 1];
                else if (stage > 0)
                {
                    if (ink != speckle) ink = Mix(ink, glow[0], 0.05 * stage * warmth);
                    int d = distance[(stage - 1) * shell.Length + i];
                    if (d <= 2) ink = Mix(ink, glow[1], (stage >= 2 ? 0.32 : 0.2) * warmth);
                    else if (d <= 7 && stage >= 2) ink = Mix(ink, glow[1], 0.14 * warmth);
                }
                painter.Dot(px, py, ink);
            }
        }
    }
}
