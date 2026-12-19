using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Shell fragments from Patch PixelFX 5294518 spawn/egg-hatch.js.
    internal sealed partial class EggHatchEffect
    {
        private struct Piece
        {
            internal double X, Y, Vx, Vy, Angle, Spin, Radius, Life, Born;
            internal bool Rest;
        }

        // Six upper seeds and four lower seeds. Local coordinates span at most
        // one shell width and height on either side of each fragment's centroid.
        private const int MapWidth = 2 * ShellWidth, MapSize = MapWidth * ShellHeight * 2;
        private readonly Piece[] pieces = new Piece[10];
        private readonly short[] map = new short[10 * MapSize];
        private readonly (double X, double Y)[] seeds = new (double, double)[6];
        private readonly int[] group = new int[ShellWidth * ShellHeight];
        private readonly int[] order = new int[6];
        private int pieceCount;

        private bool BrokenEdge(int x, int y, int id) => Has(x, y) && group[Index(x, y)] != id;

        private void BreakUp(bool upper)
        {
            int n = upper ? 6 : 4;
            for (int i = 0; i < n; i++) seeds[i] = (random.Range(-7, 7), random.Range(0, ShellHeight));
            int groups = 0;
            // First encounter order matters for the random velocity and the fade pattern.
            for (int i = 0; i < shell.Length; i++)
            {
                group[i] = -1;
                ref readonly var cell = ref shell[i];
                if (cell.Ink == 0 || (cell.Y >= Zig(cell.X)) != upper) continue;
                int best = 0;
                double nearest = double.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    double dx = cell.X - seeds[j].X, dy = cell.Y - seeds[j].Y;
                    double d = dx * dx + dy * dy;
                    if (d >= nearest) continue;
                    nearest = d;
                    best = j;
                }
                group[i] = best;
                int k = 0;
                while (k < groups && order[k] != best) k++;
                if (k == groups) order[groups++] = best;
            }
            for (int i = 0; i < groups; i++) MakePiece(order[i], upper);
        }

        private void MakePiece(int id, bool upper)
        {
            double cx = 0, cy = 0;
            int count = 0;
            for (int i = 0; i < shell.Length; i++)
            {
                if (group[i] != id) continue;
                cx += shell[i].X + 0.5;
                cy += shell[i].Y + 0.5;
                count++;
            }
            cx /= count;
            cy /= count;
            double radius = 0;
            for (int i = 0; i < shell.Length; i++)
            {
                if (group[i] != id) continue;
                int x = shell[i].X, y = shell[i].Y;
                bool edge = BrokenEdge(x - 1, y, id) || BrokenEdge(x + 1, y, id)
                    || BrokenEdge(x, y - 1, id) || BrokenEdge(x, y + 1, id);
                double dx = x + 0.5 - cx, dy = cy - (y + 0.5);
                radius = Max(radius, Sqrt(dx * dx + dy * dy));
                // Zero is empty. A negative index marks a freshly broken, glowing edge.
                int at = pieceCount * MapSize + (Round(dy) + ShellHeight) * MapWidth + Round(dx) + ShellWidth;
                map[at] = (short)(edge ? -i - 1 : i + 1);
            }
            pieces[pieceCount++] = new Piece
            {
                X = cx, Y = -cy, Radius = radius + 1, Born = time,
                Vx = upper ? cx * random.Range(8, 13) + random.Range(-14, 14) : cx * random.Range(4, 8),
                Vy = upper ? -random.Range(140, 210) : -random.Range(40, 80),
                Life = upper ? random.Range(0.95, 1.15) : random.Range(0.38, 0.48),
                Spin = random.Range(-10, 10)
            };
        }

        private void AdvancePieces()
        {
            for (int i = 0; i < pieceCount; i++)
            {
                ref var p = ref pieces[i];
                if ((p.Life -= Step) <= 0 || p.Rest) continue;
                p.Vy += 900 * Step;
                p.Vx -= p.Vx * 0.6 * Step;
                p.X += p.Vx * Step;
                p.Y += p.Vy * Step;
                p.Angle += p.Spin * Step;
                double floor = -p.Radius * 0.45;
                if (p.Y <= floor || p.Vy <= 0) continue;
                p.Y = floor;
                if (p.Vy > 80)
                {
                    p.Vy *= -0.35;
                    p.Vx *= 0.6;
                    p.Spin *= 0.5;
                }
                else p.Rest = true;
            }
        }

        private void DrawPieces()
        {
            for (int i = 0; i < pieceCount; i++)
            {
                ref readonly var p = ref pieces[i];
                if (p.Life <= 0) continue;
                double ca = Cos(p.Angle), sa = Sin(p.Angle), fade = Min(1, p.Life / 0.4);
                int radius = (int)Ceiling(p.Radius);
                bool hot = time - p.Born < 0.35;
                for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    int u = Round(x * ca + y * sa), v = Round(-x * sa + y * ca);
                    if ((uint)(u + ShellWidth) >= MapWidth || (uint)(v + ShellHeight) >= 2 * ShellHeight) continue;
                    int index = map[i * MapSize + (v + ShellHeight) * MapWidth + u + ShellWidth];
                    if (index == 0 || PixelFxRandom.At(u, v, i + 1) >= fade) continue;
                    uint ink = shell[Abs(index) - 1].Ink;
                    if (ink == colors[1] || ink == colors[2]) ink = colors[3];
                    if (index < 0) ink = hot ? glow[2] : colors[4];
                    painter.Dot(Floor(p.X) + x, Floor(p.Y) + y, ink);
                }
                if (hot) painter.Glow(p.X, p.Y, 6, glow[1], 0.3);
            }
        }
    }
}
