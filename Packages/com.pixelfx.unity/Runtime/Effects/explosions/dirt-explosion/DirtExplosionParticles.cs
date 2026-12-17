using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.DirtExplosionEffect;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/dirt-explosion.js and explosions/_lib.js.
    // Adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class DirtExplosionParticles : ExplosionParticles
    {
        private readonly uint[] earth;
        private readonly uint soil, dark;
        private static readonly int[] GritShades = { 1, 2, 2, 3, 3, 4, 5 };

        internal DirtExplosionParticles(int seed, uint[] earth, uint[] fire)
            : base(seed, new SmallExplosionEffect.Stone(earth[3], earth[5], earth[2],
                Mix(earth[4], Rgb(150, 140, 150), 0.2)), 30, (fire[6], fire[5], fire[3], fire[2]))
        {
            this.earth = earth;
            soil = Mix(earth[3], Rgb(90, 80, 90), 0.2);
            dark = Mix(earth[2], Rgb(60, 52, 60), 0.3);
            particles.Capacity = 768;
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            // The buried charge emits before the first frame, including on a seek back to zero.
            for (int i = 0; i < 14; i++)
            {
                double angle = -PI / 2 + random.Range(-0.7, 0.7), speed = random.Range(160, 320);
                Spawn(Kind.Spark, 0, -2, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.15, 0.35));
            }
            for (int i = 0; i < 300; i++)
            {
                double angle = -PI / 2 + Side() * random.Range(0.05, 0.62);
                double speed = random.Range(150, 470) * (1 - 0.3 * Abs(angle + PI / 2));
                Spawn(Kind.Grit, random.Range(-4, 4), -1, Cos(angle) * speed, Sin(angle) * speed,
                    random.Range(1.2, 2.2), earth[GritShades[(int)random.Range(0, GritShades.Length)]],
                    Chance(0.45) ? 2 : 1, random.Range(0, 0.06));
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                double angle = -PI / 2 + Side() * random.Range(0.1, 0.6), speed = random.Range(200, 430);
                rocks[i] = new Rock
                {
                    X = random.Range(-5, 5), Y = -2, Vx = Cos(angle) * speed, Vy = Sin(angle) * speed,
                    Life = random.Range(2.2, 3), Angle = random.Range(0, Tau), Spin = random.Range(-12, 12),
                    Size = i < 12 ? random.Range(2.6, 3.8) : random.Range(1.4, 2.4),
                };
            }
            EmitDustCloud();
        }

        private void EmitDustCloud()
        {
            for (int i = 0; i < 22; i++)
                Spawn(Kind.Smoke, random.Range(-7, 7), -random.Range(2, 12), random.Range(-25, 25),
                    -random.Range(70, 180), random.Range(1.8, 2.6), Chance(0.6) ? soil : stone.Dust,
                    random.Range(9, 14), random.Range(0, 0.14), Flags.Big);
            for (int i = 0; i < 14; i++)
            {
                int side = Side();
                double angle = -PI / 2 + side * random.Range(0.35, 0.6), speed = random.Range(110, 210);
                Spawn(Kind.Smoke, side * random.Range(2, 8), -random.Range(2, 8), Cos(angle) * speed,
                    Sin(angle) * speed, random.Range(1.6, 2.4), Chance(0.5) ? soil : stone.Dust,
                    random.Range(8, 12), random.Range(0.02, 0.1), Flags.Big);
            }
            for (int i = 0; i < 16; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(4, 16), -random.Range(1, 5), side * random.Range(70, 200),
                    -random.Range(2, 12), random.Range(1.4, 2.2), stone.Dust,
                    random.Range(6, 9), random.Range(0.02, 0.1), Flags.Big);
            }
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Smoke, random.Range(-8, 8), -random.Range(2, 8), random.Range(-40, 40),
                    -random.Range(40, 110), random.Range(1.2, 1.8), dark, random.Range(6, 9), random.Range(0, 0.05));
        }

        protected override void AdvanceRocks()
        {
            // Upstream emits landing dust and crumbs in reverse clod order.
            for (int i = rocks.Length - 1; i >= 0; i--)
            {
                ref var clod = ref rocks[i];
                double speed = clod.Vy;
                AdvanceRock(ref clod, 0.35, 0.25);
                if (clod.Life <= 0) continue;
                if (clod.X < -OriginX + 7 || clod.X > Width - OriginX - 7)
                {
                    clod.Life = 0;
                    continue;
                }
                if (speed < 80 || clod.Vy > 0) continue;
                for (int j = 0; j < 2 + Round(clod.Size); j++)
                    Spawn(Kind.Dust, clod.X + random.Range(-2, 2), -0.5, Side() * random.Range(15, 55),
                        -random.Range(4, 22), random.Range(0.35, 0.7), stone.Dust, random.Range(1.6, 1.2 + clod.Size));
                for (int j = 0; j < Round(clod.Size * 3); j++)
                    Spawn(Kind.Grit, clod.X, -1, random.Range(-70, 70), -random.Range(40, 140),
                        random.Range(0.8, 1.4), earth[(int)random.Range(2, 5)]);
                if (clod.Size > 2.2 && speed > 200) clod.Size *= 0.6;
            }
        }

        protected override void AfterParticles() =>
            CullAndFade(-OriginX + 3, -OriginY + 3, Width - OriginX - 3, Height - OriginY - 3);

        internal void DrawBack(PixelPainter painter) => DrawParticles(painter, true);

        internal void DrawFront(PixelPainter painter)
        {
            DrawRocks(painter);
            DrawParticles(painter, false, skipGrit: true);
            foreach (var grain in particles)
            {
                if (grain.Kind != Kind.Grit || grain.Delay > 0 || grain.Life < grain.MaxLife * 0.125) continue;
                double speed = Sqrt(grain.Vx * grain.Vx + grain.Vy * grain.Vy);
                if (speed <= 140)
                {
                    DrawGrit(painter, grain);
                    continue;
                }
                double length = Min(5, speed * 0.012);
                painter.Line(grain.X - grain.Vx / speed * length, grain.Y - grain.Vy / speed * length,
                    grain.X, grain.Y, (tail: Scale(grain.Color, 0.7), head: grain.Color),
                    static (u, ink) => (u < 0.5 ? ink.tail : ink.head, 1));
            }
        }
    }
}
