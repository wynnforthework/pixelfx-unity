using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class HammerSmashEffect
    {
        private struct Chip
        {
            internal double X, Y, Vx, Vy, Life, MaxLife;
            internal bool Rest;
        }

        private readonly Chip[] chips;

        private void EmitDebris()
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                int side = Side();
                rocks[i] = new Rock
                {
                    X = impactX + side * random.Range(0, 5), Y = -2,
                    Vx = side * random.Range(20, 105), Vy = -random.Range(110, 300),
                    Life = random.Range(1.25, 1.65), Angle = random.Range(0, Tau),
                    Spin = random.Range(-16, 16), Size = 1 + (int)random.Range(0, 5) / 2
                };
            }
            for (int i = 0; i < chips.Length; i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(90, 230);
                ref var c = ref chips[i];
                c.X = impactX + random.Range(-4, 4);
                c.Y = -2;
                c.Vx = Cos(a) * speed;
                c.Vy = Sin(a) * speed;
                c.Life = c.MaxLife = random.Range(0.9, 1.5);
            }
            for (int i = 0; i < 40; i++)
            {
                double a = -PI / 2 + random.Range(-1.1, 1.1), speed = random.Range(50, 210);
                double x = impactX + random.Range(-4, 4), life = random.Range(0.9, 1.5);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, x, -1, Cos(a) * speed, Sin(a) * speed, life,
                    shade == 0 ? stone.Light : shade == 3 ? stone.Shade : stone.Body, Chance(0.4) ? 2 : 1);
            }
            for (int i = 0; i < 14; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                double speed = random.Range(120, 260);
                Spawn(Kind.Mote, impactX + side * 6, -random.Range(1, 4), side * speed, -random.Range(0, 30),
                    random.Range(0.18, 0.34), Chance(0.5) ? colors[6] : colors[5], 0.8, random.Range(0.02, 0.05));
            }
            for (int i = 0; i < 24; i++)
            {
                double a = -PI / 2 + random.Range(-1.4, 1.4), speed = random.Range(150, 380);
                Spawn(Kind.Spark, impactX + Cos(a) * 6, -2 + Sin(a) * 4, Cos(a) * speed, Sin(a) * speed - 30,
                    random.Range(0.12, 0.42), delay: random.Range(0.035, 0.08));
            }
            for (int i = 0; i < 20; i++)
            {
                int side = i % 2 == 0 ? 1 : -1;
                Spawn(Kind.Smoke, impactX + side * random.Range(2, 10), -random.Range(2, 7),
                    side * random.Range(40, 125), -random.Range(2, 14), random.Range(0.95, 1.5),
                    stone.Dust, random.Range(6, 9), random.Range(0.02, 0.08), Flags.Big);
            }
            for (int i = 0; i < 7; i++)
                Spawn(Kind.Smoke, impactX + random.Range(-6, 6), -random.Range(3, 9),
                    random.Range(-20, 20), -random.Range(30, 80), random.Range(1, 1.4),
                    stone.Dust, random.Range(5, 7.5), random.Range(0.04, 0.14), Flags.Big);
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Dust, impactX + random.Range(-6, 6), -random.Range(1, 4), random.Range(-70, 70),
                    -random.Range(8, 30), random.Range(0.35, 0.7), stone.Dust, random.Range(2, 3.5));
        }

        protected override void AdvanceRocks()
        {
            if (!hit || !full) return;
            for (int i = 0; i < rocks.Length; i++) AdvanceRock(ref rocks[i], 0.35, 0.38);
            for (int i = 0; i < chips.Length; i++)
            {
                ref var c = ref chips[i];
                if (c.Life <= 0 || (c.Life -= Step) <= 0 || c.Rest) continue;
                c.Vy += Gravity * 0.9 * Step;
                c.Vx -= c.Vx * 0.5 * Step;
                c.Vy -= c.Vy * 0.5 * Step;
                c.X += c.Vx * Step;
                c.Y += c.Vy * Step;
                if (c.Y < 0 || c.Vy <= 0) continue;
                c.Y = -0.01;
                if (c.Vy > 70)
                {
                    c.Vy *= -0.35;
                    c.Vx *= 0.7;
                }
                else c.Rest = true;
            }

            // Upstream samples glints before emitting the first puff at each resting rock.
            // No rock expires during this window (minimum lifetime 1.25 s).
            if (time > Drop + 0.4 && time < Drop + 1.2 && Chance(0.08))
            {
                var r = rocks[(int)random.Range(0, rocks.Length)];
                if (r.Rest)
                    Spawn(Kind.Star, r.X + random.Range(-1, 1), r.Y - 1.5 - r.Size, 0, -2,
                        random.Range(0.25, 0.45), Chance(0.5) ? Coals[0] : White, random.Range(0.6, 1.6));
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var r = ref rocks[i];
                if (!r.Rest || r.Dusted) continue;
                r.Dusted = true;
                for (int j = 0; j < 3; j++)
                    Spawn(Kind.Dust, r.X + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(8, 35),
                        -random.Range(2, 14), random.Range(0.3, 0.6), stone.Dust, random.Range(1.3, 2.6));
            }
        }

        private void DrawDebris()
        {
            DrawRocks(painter);
            foreach (var c in chips)
            {
                if (c.Life <= 0) continue;
                double k = c.Life / c.MaxLife, fade = Min(1, k * 4);
                uint ink = Coals[k > 0.7 ? 0 : k > 0.45 ? 1 : k > 0.25 ? 2 : 3];
                painter.Dot(c.X, c.Y, ink, fade);
                if (!c.Rest) painter.Dot(c.X - c.Vx * 0.012, c.Y - c.Vy * 0.012, Coals[3], fade);
                painter.Glow(c.X, c.Y, 4, ink, 0.35 * k);
            }
            DrawParticles(painter, false);
        }
    }
}
