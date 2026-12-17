using static System.Math;
using static PixelFx.MeteorEffect;

namespace PixelFx
{
    // Patch PixelFX 5294518 fire/meteor.js. Explosion adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class MeteorParticles : ExplosionParticles
    {
        private readonly uint[] heat;
        private (double X, double Y) last = Position(0);
        private bool hit;

        internal MeteorParticles(int seed, uint[] heat)
            : base(seed, Stone, 28, (heat[1], heat[2], heat[4], heat[5]))
        {
            this.heat = heat;
        }

        protected override void ResetEmission()
        {
            last = Position(0);
            hit = false;
        }

        protected override void Emit()
        {
            if (time < HitTime)
            {
                EmitTrail();
                return;
            }
            if (hit) return;
            hit = true;
            EmitFireAndSmoke();
            EmitSparks();
            EmitDebris();
        }

        private void EmitTrail()
        {
            var (x, y) = Position(time);
            double vx = (x - last.X) / Step, vy = (y - last.Y) / Step;
            last = (x, y);
            for (int i = 0; i < 3; i++)
            {
                if (!Chance(0.8 * Step * 60)) continue;
                Spawn(Kind.Fire, x - DirectionX * random.Range(2, 8) + random.Range(-3, 3),
                    y - DirectionY * random.Range(2, 8) + random.Range(-3, 3),
                    vx * 0.15 + random.Range(-20, 20), vy * 0.15 + random.Range(-30, 10),
                    random.Range(0.3, 0.6), size: random.Range(3, 6),
                    flags: Chance(0.65) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            if (Chance(0.6 * Step * 60))
                Spawn(Kind.Spark, x, y, vx * 0.35 + random.Range(-80, 80), vy * 0.35 + random.Range(-80, 40),
                    random.Range(0.2, 0.5));
            if (Chance(0.3 * Step * 60))
                Spawn(Kind.Ember, x, y, vx * 0.1 + random.Range(-30, 30), vy * 0.1 + random.Range(-40, 0),
                    random.Range(0.8, 1.6), heat[3], Chance(0.2) ? 2 : 1);
        }

        private void EmitFireAndSmoke()
        {
            for (int i = 0; i < 34; i++)
            {
                double angle = -PI / 2 + random.Range(-1.3, 1.3) + 0.25, speed = random.Range(50, 210);
                Spawn(Kind.Fire, random.Range(-6, 6), -random.Range(2, 10), Cos(angle) * speed,
                    Sin(angle) * speed * 0.75 - 30, random.Range(0.5, 1.1), size: random.Range(5, 9),
                    flags: Chance(0.5) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            for (int i = 0; i < 9; i++)
                Spawn(Kind.Fire, random.Range(-6, 6), -6, random.Range(-14, 14), -random.Range(130, 220),
                    random.Range(0.8, 1.2), 0, random.Range(6, 8.5), random.Range(0, 0.12), Flags.Smokes | Flags.Big);
            for (int i = 0; i < 20; i++)
            {
                double angle = random.Range(-PI, 0), distance = random.Range(4, 18);
                Spawn(Kind.Smoke, Cos(angle) * distance, -random.Range(6, 24), Cos(angle) * random.Range(10, 40),
                    -random.Range(30, 110), random.Range(1.8, 2.8), 0, random.Range(8, 12),
                    random.Range(0.15, 0.5), Flags.Big);
            }
            for (int i = 0; i < 16; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(4, 18), -random.Range(1, 5), side * random.Range(60, 130) + 10,
                    -random.Range(2, 12), random.Range(1.2, 2), stone.Dust, random.Range(5, 8),
                    random.Range(0, 0.06), Flags.Big);
            }
        }

        private void EmitSparks()
        {
            for (int i = 0; i < 90; i++)
            {
                double angle = -PI / 2 + random.Range(-1.3, 1.3) + 0.15, speed = random.Range(100, 300);
                Spawn(Kind.Spark, 0, -4, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.2, 0.7));
            }
            for (int i = 0; i < 36; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(40, 150);
                Spawn(Kind.Ember, Cos(angle) * 8, -8 + Sin(angle) * 6, Cos(angle) * speed, Sin(angle) * speed - 70,
                    random.Range(1.2, 2.6), heat[3]);
            }
            for (int i = 0; i < 10; i++)
            {
                double angle = -PI / 2 + random.Range(-1, 1.05), speed = random.Range(130, 240);
                Spawn(Kind.Brand, 0, -6, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.7, 1.3));
            }
        }

        private void EmitDebris()
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                rocks[i] = new Rock
                {
                    X = random.Range(-8, 8), Y = -3, Vx = random.Range(-80, 110), Vy = -random.Range(140, 340),
                    Life = random.Range(1.8, 2.8), Angle = random.Range(0, Tau), Spin = random.Range(-16, 16),
                    Size = Floor(random.Range(1, 4)),
                };
            }
            for (int i = 0; i < 80; i++)
            {
                double u = random.Range(-1, 1), angle = -PI / 2 + u * 0.7 + 0.15;
                double speed = random.Range(90, 270) * (1 - 0.4 * Abs(u));
                double life = random.Range(1.2, 2.2);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, u * 6, -1, Cos(angle) * speed, Sin(angle) * speed, life,
                    shade == 0 ? stone.Light : shade == 3 ? stone.Shade : stone.Body, Chance(0.45) ? 2 : 1);
            }
        }

        protected override void EmitDust(double x)
        {
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Dust, x + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(8, 35),
                    -random.Range(2, 18), random.Range(0.3, 0.6), stone.Dust, random.Range(1.3, 2.6));
        }

        protected override (double Life, double Power) BlazeOnLanding() =>
            (random.Range(0.9, 1.6), random.Range(0.5, 0.85));

        internal void DrawBack(PixelPainter painter)
        {
            DrawParticles(painter, true);
            DrawPuffs(painter, true);
            DrawBlazes(painter);
        }

        internal void DrawDebris(PixelPainter painter) => DrawRocks(painter);

        internal void DrawFront(PixelPainter painter)
        {
            DrawPuffs(painter, false);
            DrawParticles(painter, false);
        }

        private void DrawPuffs(PixelPainter painter, bool back)
        {
            foreach (var q in particles)
            {
                if (q.Kind != Kind.Fire || q.Delay > 0 || ((q.Flags & Flags.Back) != 0) != back) continue;
                FireDrawing.Puff(painter, q.X, q.Y, q.Life / q.MaxLife, q.Size, q.Seed, heat);
            }
        }
    }
}
