using static System.Math;
using Beast = PixelFx.SummonRiseBeast;

namespace PixelFx
{
    internal sealed partial class SummonRiseEffect
    {
        private void BreakFloor()
        {
            for (int i = 0; i < 18; i++)
                rocks[i] = new Rock
                {
                    X = random.Range(-14, 14), Y = -2, Vx = random.Range(-75, 75), Vy = -random.Range(170, 320),
                    Life = random.Range(1.6, 2.4), Angle = random.Range(0, Tau), Spin = random.Range(-14, 14),
                    Size = random.Range(1.3, 3)
                };
            for (int i = 0; i < 60; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.7;
                double speed = random.Range(80, 230) * (1 - 0.4 * Abs(u));
                double life = random.Range(1, 1.8);
                int index = (int)random.Range(0, 4);
                Spawn(Kind.Grit, u * 10, -1, Cos(a) * speed, Sin(a) * speed, life,
                    colors[Stone + (index == 0 ? 2 : index == 3 ? 4 : 3)], Chance(0.4) ? 2 : 1);
            }
            for (int i = 0; i < 12; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(2, 14), -random.Range(1, 5), side * random.Range(35, 100),
                    -random.Range(4, 24), random.Range(1.2, 2), dust, random.Range(3.5, 6), random.Range(0, 0.1), Flags.Big);
            }
            for (int i = 0; i < 4; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(10, 18), -random.Range(2, 8), side * random.Range(10, 30),
                    -random.Range(40, 90), random.Range(1.4, 2.2), dust, random.Range(4, 6.5), random.Range(0, 0.12), Flags.Big);
            }
            for (int i = 0; i < 24; i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1.1), speed = random.Range(150, 360);
                Spawn(Kind.Spark, random.Range(-6, 6), -2, Cos(a) * speed, Sin(a) * speed, random.Range(0.25, 0.65));
            }
        }

        private void Heave()
        {
            double rise = Rise(time), delta = rise - Rise(time - Step);
            if (delta <= 0) return;
            if (Chance(Min(0.9, delta * 140)))
            {
                // Only the columns that have cleared the floor can shed grit.
                double offset = Beast.Size * (1 - rise);
                int count = 0;
                for (int x = 0; x < Beast.Size; x++)
                    if (Beast.Top[x] < Beast.Size && Beast.Top[x] - Beast.Size + offset < 0) edgeColumns[count++] = x;
                if (count > 0)
                {
                    int x = edgeColumns[(int)random.Range(0, count)];
                    Spawn(Kind.Grit, x - Beast.Half, Beast.Top[x] - Beast.Size + offset, random.Range(-25, 25),
                        -random.Range(10, 60), random.Range(0.8, 1.4), GritColor(), Chance(0.3) ? 2 : 1);
                }
            }
            if (Chance(Min(0.8, delta * 70)))
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(10, 22), -random.Range(1, 4), side * random.Range(30, 80),
                    -random.Range(2, 12), random.Range(1, 1.8), dust, random.Range(3, 5.5), flags: Flags.Big);
            }
        }

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var rock = ref rocks[i];
                AdvanceRock(ref rock, 0.7, i < 18 ? 0.32 : 0.3);
                if (rock.Life <= 0 || !rock.Rest || rock.Dusted) continue;
                rock.Dusted = true;
                for (int j = 0; j < 2; j++)
                    Spawn(Kind.Dust, rock.X + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(6, 30),
                        -random.Range(2, 12), random.Range(0.3, 0.6), dust, random.Range(1.2, 2.4));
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
                    painter.Dot(x + px, y + py, rubble[index], alpha);
                }
            }
        }
    }
}
