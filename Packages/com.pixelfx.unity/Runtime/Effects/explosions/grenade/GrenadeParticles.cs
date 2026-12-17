using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.GrenadeEffect;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/grenade.js and core/sim.js.
    // Adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class GrenadeParticles : ExplosionParticles
    {
        private static readonly uint Dust = Hex(0x7d7280), Vapour = Hex(0x8a8494);
        private static readonly uint[] Metal = { Hex(0x3a3c46), Hex(0x6a6e7c), Hex(0xa8acb8) };
        private static readonly uint[] Grit = { Hex(0x5a4f6b), Hex(0x3e3650), Hex(0x776c88) };
        private readonly uint[] fire;
        private readonly uint[] casing = new uint[12];
        private readonly GrenadeBody body;
        private bool blown;

        internal GrenadeParticles(int seed, uint[] fire, GrenadeBody body)
            : base(seed, default, 12, (fire[1], fire[2], fire[4], fire[5]))
        {
            this.fire = fire;
            this.body = body;
        }

        protected override void ResetEmission()
        {
            body.Reset();
            blown = false;
        }

        protected override void Emit()
        {
            if (blown) return;
            if (body.Advance())
            {
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Dust, body.X + random.Range(-2, 2), -0.5, Side() * random.Range(10, 40),
                        -random.Range(4, 16), random.Range(0.3, 0.6), Dust, random.Range(1.5, 2.6));
                for (int i = 0; i < 3; i++)
                    Spawn(Kind.Spark, body.X, -1, random.Range(-60, 60), -random.Range(40, 120), random.Range(0.08, 0.16));
            }

            var tip = body.Fuse;
            double hurry = Smooth(Blow - 0.5, Blow, time);
            if (Chance((24 + 50 * hurry) * Step))
                Spawn(Kind.Spark, tip.X, tip.Y, random.Range(-50, 50), -random.Range(30, 110), random.Range(0.08, 0.2));
            if (Chance(9 * Step))
                Spawn(Kind.Vapour, tip.X, tip.Y - 1, random.Range(-4, 4), -random.Range(10, 20),
                    random.Range(0.5, 0.9), Vapour, random.Range(1.2, 2));
            if (time < Blow) return;
            blown = true;
            Detonate(body.X);
        }

        private void Detonate(double x)
        {
            const double y = -5;
            for (int i = 0; i < 38; i++)
            {
                double a = random.Range(-PI + 0.04, -0.04), speed = random.Range(380, 640);
                Spawn(Kind.Mote, x, y, Cos(a) * speed, Sin(a) * speed, random.Range(0.12, 0.26),
                    fire[(int)random.Range(0, 3)], random.Range(0.6, 0.9));
            }
            for (int i = 0; i < 60; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(140, 360);
                Spawn(Kind.Spark, x, y, Cos(a) * speed, Sin(a) * speed - 60, random.Range(0.2, 0.55));
            }
            for (int i = 0; i < 4; i++)
                Spawn(Kind.Fire, x + random.Range(-2, 2), y + random.Range(-2, 2), random.Range(-15, 15),
                    random.Range(-30, -8), random.Range(0.16, 0.26), size: random.Range(6, 8));
            for (int i = 0; i < 16; i++)
            {
                double a = random.Range(-PI - 0.2, 0.2), distance = random.Range(0, 6), speed = random.Range(40, 150);
                Spawn(Kind.Fire, x + Cos(a) * distance, y + Sin(a) * distance, Cos(a) * speed, Sin(a) * speed * 0.8 - 30,
                    random.Range(0.45, 0.9), size: random.Range(3.5, 7), flags: Chance(0.5) ? Flags.Smokes : Flags.None);
            }
            for (int i = 0; i < 9; i++)
            {
                double a = random.Range(-PI, 0), distance = random.Range(2, 10);
                Spawn(Kind.Smoke, x + Cos(a) * distance, y + Sin(a) * distance, Cos(a) * 25, -random.Range(20, 60),
                    random.Range(1.4, 2.1), 0, random.Range(6, 10), random.Range(0.05, 0.3), Flags.Big);
            }
            for (int i = 0; i < 30; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 120);
                Spawn(Kind.Ember, x, y, Cos(a) * speed, Sin(a) * speed - 50, random.Range(0.8, 1.8), fire[4]);
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                double a = random.Range(-PI + 0.2, -0.2), speed = random.Range(150, 330);
                rocks[i] = new Rock
                {
                    X = x, Y = y, Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                    Life = random.Range(1.4, 2.1), Angle = random.Range(0, Tau),
                    Spin = random.Range(-24, 24), Size = random.Range(2, 3.5),
                };
                casing[i] = Metal[(int)random.Range(0, Metal.Length)];
            }
            for (int i = 0; i < 70; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.8;
                double speed = random.Range(100, 300) * (1 - 0.4 * Abs(u));
                Spawn(Kind.Grit, x + u * 4, -1, Cos(a) * speed, Sin(a) * speed, random.Range(1, 1.8),
                    Grit[(int)random.Range(0, Grit.Length)], Chance(0.35) ? 2 : 1);
            }
            for (int i = 0; i < 10; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, x + side * random.Range(0, 6), -random.Range(1, 4), side * random.Range(60, 180),
                    -random.Range(2, 10), random.Range(1, 1.7), Dust, random.Range(5, 8), random.Range(0, 0.05), Flags.Big);
            }
        }

        protected override void AdvanceRocks()
        {
            if (!blown) return;
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var shard = ref rocks[i];
                AdvanceRock(ref shard, 0.5);
                if (shard.X < -OriginX + 6 || shard.X > Width - OriginX - 6 || shard.Y < -OriginY + 6)
                    shard.Life = 0;
            }
        }

        protected override void AfterParticles() =>
            CullAndFade(-OriginX + 3, -OriginY + 3, Width - OriginX - 3, Height - OriginY - 3);

        internal void DrawBack(PixelPainter p) => DrawParticles(p, true);

        internal void DrawFront(PixelPainter p)
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                var shard = rocks[i];
                if (shard.Life <= 0) continue;
                double dx = Cos(shard.Angle), dy = Sin(shard.Angle), fade = Min(1, shard.Life / 0.4);
                for (double d = -shard.Size / 2; d <= shard.Size / 2; d += 0.5)
                    p.Dot(shard.X + dx * d, shard.Y + dy * d, d > shard.Size / 2 - 0.6 ? White : casing[i], fade);
            }
            DrawFire(p, false, fire);
            DrawParticles(p, false);
        }
    }
}
