using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SpawnPortalEffect
    {
        private struct Wisp
        {
            internal double X, Y, Vx, Vy, Life, Phase, Accumulator;
            internal int Count, Head;
        }

        private const int TrailLength = 12, WispCount = 5;
        private static readonly uint[] StoneRamp =
            { Hex(0x1a1424), Hex(0x2b2639), Hex(0x4a4263), Hex(0x6c6488), Hex(0x9a91b4) };
        private readonly Wisp[] wisps = new Wisp[WispCount];
        private readonly (double X, double Y)[] trail = new (double, double)[WispCount * TrailLength];
        private int wispCount;

        private void Erupt()
        {
            Puff(18, true, 70);
            Sparks(34, 400, 0.8);
            for (int i = 0; i < wisps.Length; i++)
            {
                double angle = -PI / 2 + (i - 2) * 0.27 + random.Range(-0.08, 0.08), speed = random.Range(185, 235);
                wisps[wispCount++] = new Wisp
                {
                    X = random.Range(-4, 4), Y = -2, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    Life = random.Range(0.75, 1), Phase = random.Range(0, Tau)
                };
            }
            for (int i = 0; i < rocks.Length; i++)
                rocks[i] = new Rock
                {
                    X = Side() * random.Range(0.75, 1.05) * width, Y = -1,
                    Vx = random.Range(-100, 100), Vy = -random.Range(150, 280), Life = random.Range(1.3, 1.9),
                    Angle = random.Range(0, Tau), Spin = random.Range(-14, 14), Size = random.Range(1, 2.4)
                };
            for (int i = 0; i < 14; i++)
            {
                double x = random.Range(-0.8, 0.8) * width, y = -random.Range(4, 34);
                double vx = random.Range(-30, 30), vy = -random.Range(10, 60), life = random.Range(0.5, 1.1);
                int pick = (int)random.Range(0, 3);
                Spawn(Kind.Star, x, y, vx, vy, life, pick == 0 ? White : colors[7 - pick], random.Range(0.8, 2));
            }
        }

        protected override void EmitDust(double x)
        {
            for (int i = 0; i < 2; i++)
                Spawn(Kind.Dust, x + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(6, 30),
                    -random.Range(2, 12), random.Range(0.3, 0.6), Dust, random.Range(1.2, 2.4));
        }

        private void AdvanceWisps()
        {
            for (int i = wispCount - 1; i >= 0; i--)
            {
                ref var w = ref wisps[i];
                if (w.Life <= 0) continue;
                w.Head = (w.Head + TrailLength - 1) % TrailLength;
                trail[i * TrailLength + w.Head] = (w.X, w.Y);
                w.Count = Min(TrailLength, w.Count + 1);
                w.Life -= Step;
                if (w.Life <= 0 || (w.Vy > 0 && w.Y > -2))
                {
                    w.Life = 0;
                    for (int j = 0; j < 8; j++)
                    {
                        double angle = random.Range(0, Tau), speed = random.Range(30, 120);
                        Spawn(Kind.Spark, w.X, w.Y, Cos(angle) * speed + w.Vx * 0.2, Sin(angle) * speed + w.Vy * 0.2,
                            random.Range(0.2, 0.5));
                    }
                    Spawn(Kind.Star, w.X, w.Y, 0, -6, 0.45, White, 2.4);
                    AddLight(w.X, w.Y, 24, colors[5], 0.65, 0.25);
                    continue;
                }
                w.Vy += 360 * Step;
                w.Vx += Sin((1 - w.Life) * 16 + w.Phase) * 160 * Step;
                w.Vx -= w.Vx * 1.1 * Step;
                w.Vy -= w.Vy * 1.1 * Step;
                w.X += w.Vx * Step;
                w.Y += w.Vy * Step;
                for (w.Accumulator += Step; w.Accumulator > 0.03; w.Accumulator -= 0.03)
                    Spawn(Kind.Smoke, w.X, w.Y, w.Vx * 0.05, w.Vy * 0.05 - 4, random.Range(0.6, 1), smoke[0], random.Range(1.5, 2.4));
                if (Chance(0.3))
                    Spawn(Kind.Mote, w.X, w.Y, -w.Vx * 0.2 + random.Range(-15, 15), -w.Vy * 0.2 + random.Range(-15, 15),
                        random.Range(0.2, 0.4), colors[6], 0.6);
            }
        }

        private void DrawWisps()
        {
            for (int i = 0; i < wispCount; i++)
            {
                ref readonly var w = ref wisps[i];
                if (w.Life <= 0) continue;
                var previous = trail[i * TrailLength + w.Head];
                for (int j = 1; j < w.Count; j++)
                {
                    var point = trail[i * TrailLength + (w.Head + j) % TrailLength];
                    double u = j / (double)w.Count;
                    painter.Line(previous.X, previous.Y, point.X, point.Y, u < 0.25 ? White : colors[u < 0.55 ? 6 : 4], 1.15 - u);
                    if (u < 0.35) painter.Line(previous.X + 1, previous.Y, point.X + 1, point.Y, colors[5]);
                    previous = point;
                }
                painter.Circle(w.X, w.Y, 2, colors[5]);
                painter.Circle(w.X, w.Y, 1.2, colors[6]);
                painter.Dot(w.X, w.Y, White);
                painter.Glow(w.X, w.Y, 12, colors[5], 0.5 * w.Life + 0.2);
            }
        }

        private void DrawRubble()
        {
            foreach (var rock in rocks)
            {
                if (rock.Life <= 0) continue;
                double c = Cos(rock.Angle), s = Sin(rock.Angle), alpha = Min(1, rock.Life / 0.4);
                int x = Round(rock.X), y = Round(rock.Y), radius = (int)Ceiling(rock.Size) + 1;
                for (int py = -radius; py <= radius; py++)
                for (int px = -radius; px <= radius; px++)
                {
                    double u = (px + 0.5) * c + (py + 0.5) * s, v = -(px + 0.5) * s + (py + 0.5) * c;
                    double d = Abs(u) / rock.Size + Abs(v) / (rock.Size * 0.62);
                    if (d > 1.3) continue;
                    int index = d > 1 ? 0 : v < 0 ? (u < 0 ? 4 : 3) : u < 0 ? 2 : 1;
                    painter.Dot(x + px, y + py, StoneRamp[index], alpha);
                }
            }
        }
    }
}
