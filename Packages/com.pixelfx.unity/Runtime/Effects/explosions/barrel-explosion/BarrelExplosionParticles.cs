using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.BarrelExplosionEffect;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/barrel-explosion.js. Adapted from Sprite Fusion,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BarrelExplosionParticles : ExplosionParticles
    {
        private const double DrumHeight = BarrelExplosionDrum.Height;
        private static readonly uint Dust = Hex(0x7d7280), Soot = Hex(0x1f1a24);
        private static readonly uint[] Grit = { Hex(0x5a4f6b), Hex(0x3e3650), Hex(0x776c88) };
        private readonly uint[] fire;
        private readonly (double X, double Width)[] pools;
        private readonly double[] plateHeat = new double[9];
        private BarrelExplosionDrum.Lid lid;
        private bool blown;

        internal BarrelExplosionDrum.Lid Lid => lid;

        internal BarrelExplosionParticles(int seed, uint[] fire, (double X, double Width)[] pools)
            : base(seed, default, 9, (fire[1], fire[2], fire[4], fire[5]))
        {
            this.fire = fire;
            this.pools = pools;
        }

        protected override void ResetEmission()
        {
            blown = false;
            lid = default;
        }

        protected override void Emit()
        {
            if (!blown)
            {
                double k = time / Rupture;
                if (Chance((6 + 30 * k * k) * Step))
                {
                    int side = Side();
                    Spawn(Kind.Fire, side * random.Range(4, 7), -DrumHeight + 1, side * random.Range(20, 60),
                        -random.Range(20, 60), random.Range(0.15, 0.3), size: random.Range(1.5, 3));
                    Spawn(Kind.Spark, side * 6, -DrumHeight + 1, side * random.Range(40, 140),
                        -random.Range(20, 120), random.Range(0.1, 0.25));
                }
                if (Chance(10 * Step))
                    Spawn(Kind.Smoke, random.Range(-5, 5), -DrumHeight, random.Range(-8, 8),
                        -random.Range(15, 35), random.Range(0.8, 1.3), size: random.Range(2.5, 4));
                if (time < Rupture) return;
                blown = true;
                EmitFireball();
                EmitDebris();
            }
            if (!lid.Step()) return;
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Spark, lid.X, -1, random.Range(-90, 90), -random.Range(40, 140), random.Range(0.1, 0.25));
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Dust, lid.X + random.Range(-4, 4), -0.5, Side() * random.Range(15, 60),
                    -random.Range(4, 18), random.Range(0.35, 0.7), Dust, random.Range(1.8, 3));
        }

        private void EmitFireball()
        {
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Fire, random.Range(-3, 3), CenterY + random.Range(-3, 3), random.Range(-20, 20),
                    random.Range(-40, -10), random.Range(0.18, 0.28), size: random.Range(9, 12));
            for (int i = 0; i < 30; i++)
            {
                double a = random.Range(-PI - 0.15, 0.15), d = random.Range(0, 8), speed = random.Range(50, 190);
                Spawn(Kind.Fire, Cos(a) * d, CenterY + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.8 - 40,
                    random.Range(0.55, 1.05), size: random.Range(5, 10),
                    flags: Chance(0.5) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            for (int i = 0; i < 12; i++)
                Spawn(Kind.Fire, random.Range(-6, 6), CenterY - random.Range(0, 10), random.Range(-14, 14),
                    -random.Range(170, 300), random.Range(0.7, 1.15), 0, random.Range(6, 10),
                    random.Range(0, 0.12), Chance(0.7) ? Flags.Smokes | Flags.Big : Flags.None);
            for (int i = 0; i < 12; i++)
            {
                double a = random.Range(-PI, 0), d = random.Range(4, 16);
                Spawn(Kind.Smoke, Cos(a) * d, CenterY + Sin(a) * d, Cos(a) * 30, -random.Range(30, 90),
                    random.Range(1.6, 2.6), Soot, random.Range(8, 13), random.Range(0.1, 0.4), Flags.Big);
            }
            for (int i = 0; i < 90; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(160, 400);
                Spawn(Kind.Spark, 0, CenterY, Cos(a) * speed, Sin(a) * speed - 70, random.Range(0.2, 0.6));
            }
            for (int i = 0; i < 40; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 140);
                Spawn(Kind.Ember, Cos(a) * 8, CenterY + Sin(a) * 8, Cos(a) * speed, Sin(a) * speed - 70,
                    random.Range(1.2, 2.6), fire[4]);
            }
            for (int i = 0; i < 14; i++)
            {
                double a = -PI / 2 + random.Range(-1.2, 1.2), speed = random.Range(120, 300);
                Spawn(Kind.Brand, random.Range(-4, 4), CenterY, Cos(a) * speed, Sin(a) * speed, random.Range(0.8, 1.4));
            }
        }

        private void EmitDebris()
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                int side = (i & 1) == 0 ? -1 : 1;
                double a = -PI / 2 + side * random.Range(0.25, 1.15), speed = random.Range(170, 330);
                rocks[i] = new Rock
                {
                    X = side * random.Range(2, 6), Y = -random.Range(4, DrumHeight - 4),
                    Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                    Life = random.Range(3, 3.8), Angle = random.Range(0, Tau),
                    Spin = random.Range(-16, 16), Size = random.Range(9, 13),
                };
                plateHeat[i] = random.Range(0.4, 0.9);
            }
            lid = BarrelExplosionDrum.Lid.Launch(ref random);
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = (random.Range(-34, 34), random.Range(5, 10));
                AddBlaze(pools[i].X, random.Range(2.2, 3), random.Range(0.8, 1.3));
            }
            for (int i = 0; i < 12; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(0, 10), -random.Range(1, 4), side * random.Range(80, 220),
                    -random.Range(2, 12), random.Range(1.1, 1.8), Dust, random.Range(6, 9), random.Range(0, 0.05), Flags.Big);
            }
            for (int i = 0; i < 60; i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.7;
                double speed = random.Range(120, 330) * (1 - 0.4 * Abs(u));
                Spawn(Kind.Grit, u * 6, -1, Cos(a) * speed, Sin(a) * speed, random.Range(1.1, 1.9),
                    Grit[(int)random.Range(0, 3)], Chance(0.4) ? 2 : 1);
            }
        }

        protected override void AdvanceRocks()
        {
            if (!blown) return;
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var plate = ref rocks[i];
                AdvanceRock(ref plate, 0.5, 0.35);
                if (plate.X < -OriginX + 11 || plate.X > Width - OriginX - 11) plate.Life = 0;
                plateHeat[i] = Max(0, plateHeat[i] - Step * 0.35);
            }
        }

        protected override void AfterParticles()
        {
            const int left = -OriginX + 3, right = Width - OriginX - 3, bottom = Height - OriginY - 3;
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var q = particles[i];
                if (q.X < left || q.X > right || q.Y < -OriginY + 3 || q.Y > bottom)
                {
                    particles.RemoveAt(i);
                    continue;
                }
                if (q.Kind != Kind.Smoke && q.Kind != Kind.Dust) continue;
                double radius = q.Size * 1.65;
                double edge = Min((Min(q.X - left, right - q.X) - radius) / 24, (bottom - q.Y - radius) / 6);
                if (edge <= 0) particles.RemoveAt(i);
                else if (edge < 1)
                {
                    q.Life = Min(q.Life, q.MaxLife * 0.42 * edge);
                    particles[i] = q;
                }
            }
        }

        protected override (double Life, double Power) BlazeOnLanding() =>
            (random.Range(1.2, 2.2), random.Range(0.6, 1));

        internal void DrawBack(PixelPainter p)
        {
            DrawParticles(p, true);
            DrawFire(p, true, fire);
            DrawBlazes(p);
        }

        internal void DrawFront(PixelPainter p)
        {
            DrawFire(p, false, fire);
            DrawParticles(p, false);
            for (int i = 0; i < rocks.Length; i++)
            {
                var plate = rocks[i];
                if (plate.Life > 0)
                    BarrelExplosionDrum.DrawPlate(p, fire, plate.X, plate.Y, plate.Angle, plate.Size, plateHeat[i], plate.Life);
            }
        }
    }
}
