using static System.Math;
using static PixelFx.PixelPainter;
using static PixelFx.BigExplosionEffect;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/big-explosion.js and explosions/_lib.js.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BigExplosionParticles : ExplosionParticles
    {
        private readonly uint[] fire;
        private readonly BigExplosionCloud cloud;
        private int nextBlast;

        internal BigExplosionParticles(int seed, SmallExplosionEffect.Stone stone, uint[] fire, BigExplosionCloud cloud)
            : base(seed, stone, RockCount, (fire[1], fire[2], fire[4], fire[5]))
        {
            this.fire = fire;
            this.cloud = cloud;
            particles.Capacity = 1024;
            ResetEmission();
        }

        protected override void ResetEmission()
        {
            nextBlast = 0;
            System.Array.Clear(trails, 0, trails.Length);
            cloud.Reset(ref random);
        }

        protected override void Emit()
        {
            while (nextBlast < Blasts.Length && time >= Blasts[nextBlast].Time)
            {
                var blast = Blasts[nextBlast];
                Detonate(blast.X, blast.Y, blast.Radius, blast.Power, nextBlast == 0);
                nextBlast++;
            }
            if (time > 0.08) cloud.AdvancePlume(Step);
            EmitColumn();
            cloud.AdvanceColumn(Step, time > 0.22 && time < 2.5, ref random);
            ApplyDraft();
        }

        private void Detonate(double x, double y, double radius, double power, bool main)
        {
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Fire, x + random.Range(-2.5, 2.5), y + random.Range(-2.5, 2.5),
                    random.Range(-20, 20), random.Range(-40, -10), random.Range(0.18, 0.3),
                    size: random.Range(radius * 0.4, radius * 0.55));
            for (int i = 0; i < Round(26 * power); i++)
            {
                double a = main ? random.Range(-PI - 0.25, 0.25) : random.Range(0, Tau);
                double d = random.Range(0, radius * 0.55), speed = random.Range(40, 200) * power;
                Spawn(Kind.Fire, x + Cos(a) * d, y + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.8 - 40,
                    random.Range(0.55, 1.15), size: random.Range(radius * 0.22, radius * 0.46),
                    flags: Chance(0.45) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            for (int i = 0; i < 5; i++)
            {
                double a = random.Range(-PI, 0), d = random.Range(radius * 0.1, radius * 0.5);
                Spawn(Kind.Smoke, x + Cos(a) * d, y + Sin(a) * d, Cos(a) * 30, Sin(a) * 20 - 30,
                    random.Range(0.9, 1.5), Hex(0x221d26), random.Range(radius * 0.15, radius * 0.26),
                    random.Range(0.06, 0.2), Flags.Big);
            }
            for (int i = 0; i < Round(8 * power); i++)
            {
                double a = random.Range(-PI, 0), d = random.Range(0, radius * 0.7), speed = random.Range(15, 90);
                Spawn(Kind.Smoke, x + Cos(a) * d, y + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.6 - 35,
                    random.Range(1.8, 2.8), 0, random.Range(radius * 0.26, radius * 0.4), random.Range(0.12, 0.45), Flags.Big);
            }
            for (int i = 0; i < Round(80 * power); i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(170, main ? 470 : 380);
                Spawn(Kind.Spark, x, y, Cos(a) * speed, Sin(a) * speed - 70, random.Range(0.2, 0.65));
            }
            for (int i = 0; i < Round(30 * power); i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 150);
                Spawn(Kind.Ember, x + Cos(a) * radius * 0.4, y + Sin(a) * radius * 0.4,
                    Cos(a) * speed, Sin(a) * speed - 75, random.Range(1.4, 3), fire[4]);
            }
            if (!main) return;
            for (int i = 0; i < 14; i++)
            {
                double a = -PI / 2 + random.Range(-1.3, 1.3), speed = random.Range(160, 340);
                Spawn(Kind.Brand, x, y, Cos(a) * speed, Sin(a) * speed, random.Range(0.8, 1.5));
            }
            EmitDebris(radius);
        }

        private void EmitColumn()
        {
            double k = 1 - Smooth(2.2, 3.1, time);
            if (time > 0.2 && time < 3.1)
            {
                if (Chance(8 * k * Step))
                    Spawn(Kind.Smoke, random.Range(-10, 10), -random.Range(1, 6), random.Range(-8, 8),
                        -random.Range(40, 80), random.Range(1.5, 2.3), stone.Dust, random.Range(5, 8), 0, Flags.Big);
                if (time < 1.5 && Chance(16 * Step))
                    Spawn(Kind.Fire, random.Range(-6, 6), -random.Range(4, 14), random.Range(-10, 10),
                        -random.Range(90, 150), random.Range(0.5, 0.8), size: random.Range(4, 7.5),
                        flags: Chance(0.5) ? Flags.Smokes | Flags.Big : Flags.None);
                if (time > 0.45 && Chance(12 * k * Step))
                {
                    int side = Side();
                    Spawn(Kind.Smoke, side * random.Range(40, 120), -random.Range(1, 4), -side * random.Range(10, 30),
                        -random.Range(0, 5), random.Range(1.3, 1.9), stone.Dust, random.Range(3.5, 5.5), 0, Flags.Big);
                }
            }
            if (time > 0.3 && time < 3 && Chance(10 * cloud.Hot * Step))
            {
                double a = random.Range(0, Tau);
                Spawn(Kind.Ember, cloud.X + Cos(a) * (cloud.Ring + cloud.Tube), cloud.Y + Sin(a) * cloud.Tube * 0.5,
                    Cos(a) * random.Range(40, 90), -random.Range(10, 60), random.Range(1.2, 2.4), fire[4]);
            }
            if (time > 1.4 && time < 4.6 && Chance(7 * Step))
            {
                double x = cloud.X + random.Range(-1, 1) * (cloud.Ring + cloud.Tube);
                double vx = random.Range(-6, 6), vy = random.Range(0, 10), life = random.Range(2, 3);
                int shade = (int)random.Range(0, 3);
                Spawn(Kind.Flake, x, cloud.Y + cloud.Tube * 0.6, vx, vy, life,
                    shade == 2 ? fire[5] : BigExplosionCloud.Smoke[shade + 1], random.Range(0.6, 1.2));
            }
        }

        private void ApplyDraft()
        {
            double k = 1 - Smooth(2.5, 3.8, time);
            if (k <= 0) return;
            double width = 9 + 7 * Min(1, time), top = cloud.Y + cloud.Tube * 0.4;
            for (int i = 0; i < particles.Count; i++)
            {
                var q = particles[i];
                if (q.Delay > 0 || q.Y < top) continue;
                if (q.Kind != Kind.Smoke && q.Kind != Kind.Dust && q.Kind != Kind.Fire && q.Kind != Kind.Ember) continue;
                double x = Abs(q.X), u = x / width;
                if (u < 1)
                {
                    double f = (1 - u * u) * k;
                    q.Vy -= 170 * f * Step;
                    q.Vx -= q.X * 4 * f * Step;
                }
                if (q.Y > -12 && x > width * 0.4 && x < 130)
                    q.Vx -= Sign(q.X) * 130 * k * (1 - x / 130) * Step;
                particles[i] = q;
            }
        }

        protected override void AfterParticles()
        {
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var q = particles[i];
                if (q.X < -OriginX + 3 || q.X > Width - OriginX - 3 || q.Y < -OriginY + 3 || q.Y > Height - OriginY - 3)
                    particles.RemoveAt(i);
            }
        }

        protected override (double Life, double Power) BlazeOnLanding() =>
            (random.Range(3, 4.4), random.Range(0.7, 1.25));

        internal void DrawSmoke(PixelPainter painter)
        {
            DrawParticles(painter, true);
            DrawFire(painter, true);
        }

        internal void DrawGroundFires(PixelPainter painter) => DrawBlazes(painter);

        internal void DrawFront(PixelPainter painter)
        {
            DrawDebris(painter);
            DrawFire(painter, false);
            DrawParticles(painter, false);
        }

        private void DrawFire(PixelPainter painter, bool back)
        {
            foreach (var q in particles)
            {
                if (q.Kind != Kind.Fire || q.Delay > 0 || ((q.Flags & Flags.Back) != 0) != back) continue;
                double k = q.Life / q.MaxLife, age = 1 - k;
                int index = Min(7, (int)Floor((Pow(age, 0.62) + q.Seed % 1 * 0.1) * 8));
                double r = q.Size * (0.55 + 0.45 * Min(1, age * 7)) * (1 - age * 0.55);
                uint c = fire[index];
                if (index == 7)
                {
                    painter.SoftDisc(q.X, q.Y, r, c, Min(1, k * 3) * 0.85, 0);
                    continue;
                }
                // Hot fireballs have a darker rim than ordinary fire puffs.
                painter.Circle(q.X, q.Y, r, fire[index + (index <= 2 ? 3 : 2)]);
                painter.Circle(q.X - r * 0.16, q.Y - r * 0.22, r * 0.78, c);
                if (r > 1.6) painter.Circle(q.X, q.Y - r * 0.9, r * 0.42, c);
                if (index <= 3 && r > 1.8)
                    painter.Circle(q.X - r * 0.28, q.Y - r * 0.34, r * 0.36, fire[Max(0, index - 1)]);
                if (index < 6) painter.Glow(q.X, q.Y, r * 2.4 + 2, c, 0.18 * k);
            }
        }

        private static double Smooth(double start, double end, double value)
        {
            double u = Max(0, Min(1, (value - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }
    }
}
