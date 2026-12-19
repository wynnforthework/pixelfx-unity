using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 status/petrified.js and core/sim.js. Sprite Fusion ice, MIT (c) 2026 Hugo Duprez.
    internal sealed partial class PetrifiedEffect
    {
        private struct Piece
        {
            internal double X, Y, Vx, Vy, Life, Angle, Spin, Size;
            internal uint Ink;
            internal bool Rest;
        }

        private readonly Piece[] pieces = new Piece[34];
        private int pieceCount;
        private double Range(double a, double b) => random.Range(a, b);
        private int Pick(int length) => (int)Range(0, length);

        protected override void Emit()
        {
            if (body.Count == 0) return;
            if (time < Creep && Chance(0.5))
            {
                var p = body[Pick(body.Count)];
                if (Abs(p.Up - (Level() + edge[p.X])) <= 0.04)
                {
                    double x = shape.Left + p.X + 0.5, y = shape.Top + p.Y;
                    int side = p.X < shape.Width * 0.5 ? -1 : 1;
                    Spawn(Kind.Grit, x, y, side * Range(15, 60), -Range(30, 90), Range(0.6, 1.1),
                        colors[4 + Pick(3)], Chance(0.3) ? 2 : 1);
                    if (Chance(0.3))
                        Spawn(Kind.Dust, x + side * 2, y, side * Range(10, 30), -Range(4, 14), Range(0.4, 0.7), colors[4], Range(1.5, 2.6));
                    if (Chance(0.25))
                        Spawn(Kind.Mote, x, y, side * Range(40, 90), -Range(20, 70), Range(0.15, 0.3), colors[7], 0.5);
                }
            }
            if (!settled && time >= Creep)
            {
                settled = true;
                lockLight = 0.3;
                for (int i = 0; i < 8; i++)
                    Spawn(Kind.Dust, Range(-8, 8), -Range(0, 2), Side() * Range(20, 50), -Range(2, 10),
                        Range(0.6, 1), colors[3], Range(2, 3.5));
            }
            if (time > Creep + 0.2 && time < Shatter && Chance(1.6 * Step))
            {
                var p = body[Pick(body.Count)];
                if (!shape.Covered(p.X, p.Y + 1))
                    Spawn(Kind.Grit, shape.Left + p.X + 0.5, shape.Top + p.Y + 1, Range(-8, 8), 0, Range(0.8, 1.2), colors[3]);
            }
            if (time >= Crack && time < Shatter && Chance(12 * Step))
            {
                int id = order[Pick(branches)];
                var p = paths[id, Pick(lengths[id])];
                Spawn(Kind.Grit, shape.Left + p.X, shape.Top + p.Y, Range(-40, 40), -Range(30, 80),
                    Range(0.5, 0.9), colors[5 + Pick(2)]);
            }
            if (!broken && time >= Shatter)
            {
                broken = true;
                burstLight = 0.5;
                flash = 0.12;
                Burst(shape.Left + centerX, shape.Top + centerY);
            }
            AdvancePieces();
            lockLight -= Step;
            burstLight -= Step;
            flash -= Step;
        }

        private void Burst(int cx, int cy)
        {
            // Keep the pre-break grit simulation in both qualities. Its bounces advance the shared RNG.
            for (int i = 0; i < 18; i++)
            {
                var p = body[Pick(body.Count)];
                double x = shape.Left + p.X + 0.5, y = shape.Top + p.Y + 0.5;
                double dx = x - cx, dy = y - cy, d = Sqrt(dx * dx + dy * dy), speed = Range(35, 110);
                pieces[pieceCount++] = new Piece
                {
                    X = x, Y = y, Vx = dx / d * speed, Vy = dy / d * speed * 0.6 - Range(60, 160),
                    Life = Range(1.1, 1.5), Angle = Range(0, Tau), Spin = Range(-14, 14), Size = Range(1.3, 2.8),
                };
            }
            if (!full)
            {
                particles.Clear();
                return;
            }
            foreach (var p in body)
            {
                if (PixelFxRandom.At(p.X, p.Y, 9) > 0.22) continue;
                double x = shape.Left + p.X + 0.5, y = shape.Top + p.Y + 0.5;
                double dx = x - cx, dy = y - cy, d = Sqrt(dx * dx + dy * dy), speed = Range(40, 130);
                Spawn(Kind.Grit, x, y, dx / d * speed, dy / d * speed * 0.6 - Range(40, 140),
                    Range(0.9, 1.4), p.Color, Chance(0.35) ? 2 : 1);
            }
            for (int i = 0; i < 16; i++)
            {
                double angle = -PI / 2 + Range(-1.4, 1.4), speed = Range(50, 120);
                pieces[pieceCount++] = new Piece
                {
                    X = cx + Range(-5, 5), Y = cy + Range(-8, 8), Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    Life = Range(0.9, 1.4), Angle = Range(0, Tau), Spin = Range(-18, 18), Size = Range(1.5, 3),
                    Ink = colors[5 + Pick(3)],
                };
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Star, cx + Range(-12, 12), cy + Range(-10, 14), Range(-10, 10), -Range(5, 20),
                    Range(0.4, 0.9), colors[6], Range(1, 2.2), Range(0.05, 0.4));
            for (int i = 0; i < 12; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * Range(0, 8), -Range(1, 6), side * Range(20, 60), -Range(4, 16),
                    Range(0.9, 1.4), colors[4], Range(2.4, 4), Range(0, 0.08));
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Smoke, Range(-6, 6), shape.Top + shape.Height * Range(0.3, 0.8),
                    Range(-20, 20), -Range(10, 30), Range(1, 1.5), colors[3], Range(3, 4.5), Range(0, 0.1));
        }

        private void AdvancePieces()
        {
            for (int i = 0; i < pieceCount; i++)
            {
                ref var p = ref pieces[i];
                if ((p.Life -= Step) <= 0 || p.Rest) continue;
                double drag = p.Ink == 0 ? 0.4 : 0.6;
                p.Vy += Gravity * (p.Ink == 0 ? 1 : 0.8) * Step;
                p.Vx -= p.Vx * drag * Step;
                p.Vy -= p.Vy * drag * Step;
                p.X += p.Vx * Step;
                p.Y += p.Vy * Step;
                p.Angle += p.Spin * Step;
                if (p.Y < 0 || p.Vy <= 0) continue;
                p.Y = -0.01;
                if (p.Vy > 70)
                {
                    p.Vy *= -0.3;
                    p.Vx *= 0.7;
                    p.Spin *= 0.6;
                    continue;
                }
                p.Rest = true;
                if (full) Spawn(Kind.Dust, p.X, -0.5, Range(-20, 20), -Range(2, 10), Range(0.3, 0.6), colors[3], Range(1.2, 2.2));
            }
        }

        private void DrawPieces()
        {
            for (int i = 0; i < pieceCount; i++)
            {
                var p = pieces[i];
                if (p.Life <= 0) continue;
                double a = Min(1, p.Life / 0.4), c = Cos(p.Angle), s = Sin(p.Angle);
                if (p.Ink != 0)
                {
                    for (double d = -p.Size / 2; d <= p.Size / 2; d += 0.5)
                        painter.Dot(p.X + c * d, p.Y + s * d, d > p.Size / 2 - 0.6 ? White : p.Ink, a);
                    continue;
                }
                int cx = Round(p.X), cy = Round(p.Y), r = (int)Ceiling(p.Size) + 1;
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    double u = (x + 0.5) * c + (y + 0.5) * s, v = -(x + 0.5) * s + (y + 0.5) * c;
                    double dist = Abs(u) / p.Size + Abs(v) / (p.Size * 0.62);
                    if (dist <= 1.3)
                        painter.Dot(cx + x, cy + y, colors[dist > 1 ? 0 : v < 0 ? (u < 0 ? 6 : 5) : u < 0 ? 3 : 2], a);
                }
            }
        }
    }
}
