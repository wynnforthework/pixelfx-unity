using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/time-stop.js. See NOTICE.txt.
    internal sealed partial class TimeStopEffect
    {
        private sealed partial class Simulation
        {
            private void BreakFace()
            {
                for (int i = 0; i < shardInk.Length; i++)
                {
                    double a = random.Range(0, Tau), d = random.Range(0, Radius), x = Cos(a) * d, y = CenterY + Sin(a) * d;
                    double speed = random.Range(40, 140), dx = x - originX, dy = y - CenterY - originY;
                    double length = Sqrt(dx * dx + dy * dy);
                    if (length == 0) length = 1;
                    rocks[i] = new Rock
                    {
                        X = x, Y = y, Vx = dx / length * speed + random.Range(-25, 25),
                        Vy = dy / length * speed * 0.7 - random.Range(40, 120), Life = random.Range(0.8, 1.15),
                        Angle = random.Range(0, Tau), Spin = random.Range(-22, 22), Size = random.Range(1.5, 3.6)
                    };
                    int tone = (int)random.Range(0, 4);
                    shardInk[i] = cold[tone == 0 ? 7 : tone == 3 ? 5 : 6];
                }
                for (int i = shardInk.Length; i < rocks.Length; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(40, 110);
                    rocks[i] = new Rock
                    {
                        X = Cos(a) * Radius * 0.6, Y = CenterY + Sin(a) * Radius * 0.6,
                        Vx = Cos(a) * speed, Vy = Sin(a) * speed * 0.6 - random.Range(60, 130),
                        Life = random.Range(0.9, 1.15), Angle = random.Range(0, Tau),
                        Spin = random.Range(-14, 14), Size = random.Range(1.6, 3)
                    };
                }
            }

            protected override void AdvanceRocks()
            {
                if (!shattered) return;
                for (int i = 0; i < rocks.Length; i++)
                {
                    ref var piece = ref rocks[i];
                    if (i >= shardInk.Length)
                    {
                        AdvanceRock(ref piece, 0.4);
                        continue;
                    }
                    if ((piece.Life -= Step) <= 0 || piece.Rest) continue;
                    piece.Vy += Gravity * 0.9 * Step;
                    piece.Vx -= piece.Vx * 0.5 * Step;
                    piece.Vy -= piece.Vy * 0.5 * Step;
                    piece.X += piece.Vx * Step;
                    piece.Y += piece.Vy * Step;
                    piece.Angle += piece.Spin * Step;
                    if (piece.Y < 0 || piece.Vy <= 0) continue;
                    piece.Y = -0.01;
                    if (piece.Vy > 70)
                    {
                        piece.Vy *= -0.25;
                        piece.Vx *= 0.7;
                        piece.Spin *= 0.6;
                    }
                    else
                    {
                        piece.Rest = true;
                        piece.Vx = piece.Vy = 0;
                    }
                }
            }

            private void DrawGlass(PixelPainter p)
            {
                for (int i = 0; i < rocks.Length; i++)
                {
                    ref var b = ref rocks[i];
                    if (b.Life <= 0) continue;
                    double alpha = Min(1, b.Life / 0.4), ca = Cos(b.Angle), sa = Sin(b.Angle);
                    if (i < shardInk.Length)
                    {
                        for (double d = -b.Size / 2; d <= b.Size / 2; d += 0.5)
                            p.Dot(b.X + ca * d, b.Y + sa * d, d > b.Size / 2 - 0.6 ? White : shardInk[i], alpha);
                        continue;
                    }
                    int x = Round(b.X), y = Round(b.Y), r = (int)Ceiling(b.Size) + 1;
                    for (int py = -r; py <= r; py++)
                    for (int px = -r; px <= r; px++)
                    {
                        double u = (px + 0.5) * ca + (py + 0.5) * sa, v = -(px + 0.5) * sa + (py + 0.5) * ca;
                        double d = Abs(u) / b.Size + Abs(v) / (b.Size * 0.62);
                        if (d <= 1.3)
                            p.Dot(x + px, y + py, cold[d > 1 ? 1 : v < 0 ? (u < 0 ? 7 : 6) : u < 0 ? 4 : 3], alpha);
                    }
                }
            }
        }
    }
}
