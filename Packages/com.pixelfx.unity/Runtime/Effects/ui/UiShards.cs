using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/sim.js, Bits.SHARD with no floor. See NOTICE.txt.
    internal sealed class UiShards
    {
        private struct Piece
        {
            internal double X, Y, Vx, Vy, Gravity, Drag, Life, Angle, Spin, Length;
            internal uint Color;
        }

        private readonly Piece[] pieces;
        private int count;

        internal UiShards(int capacity) => pieces = new Piece[capacity];
        internal void Clear() => count = 0;

        internal void Add(double x, double y, double vx, double vy, double gravity, double drag, double life,
            double angle, double spin, double length, uint color)
        {
            pieces[count++] = new Piece
            {
                X = x, Y = y, Vx = vx, Vy = vy, Gravity = gravity, Drag = drag, Life = life,
                Angle = angle, Spin = spin, Length = length, Color = color,
            };
        }

        internal void Update(double dt)
        {
            int alive = 0;
            for (int i = 0; i < count; i++)
            {
                var p = pieces[i];
                if ((p.Life -= dt) <= 0) continue;
                p.Vy += 950 * p.Gravity * dt;
                p.Vx -= p.Vx * p.Drag * dt;
                p.Vy -= p.Vy * p.Drag * dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                p.Angle += p.Spin * dt;
                pieces[alive++] = p;
            }
            count = alive;
        }

        internal void Draw(PixelPainter painter)
        {
            for (int i = 0; i < count; i++)
            {
                var p = pieces[i];
                double ca = Cos(p.Angle), sa = Sin(p.Angle), alpha = Min(1, p.Life / 0.4);
                for (double d = -p.Length / 2; d <= p.Length / 2; d += 0.5)
                    painter.Dot(p.X + ca * d, p.Y + sa * d, d > p.Length / 2 - 0.6 ? White : p.Color, alpha);
            }
        }
    }
}
