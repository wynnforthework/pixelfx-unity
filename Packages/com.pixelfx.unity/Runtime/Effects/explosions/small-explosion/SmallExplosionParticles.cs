using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SmallExplosionParticles : ExplosionParticles
    {
        private readonly Particle[] initialParticles;
        private readonly Rock[] initialRocks;
        private readonly PixelFxRandom initialRandom;

        internal SmallExplosionParticles(int seed, uint[] colors, SmallExplosionEffect.Stone stone, double radius, double size, double power)
            : base(seed, stone, (int)Ceiling(26 * Min(1.5, size)), (colors[6], colors[5], colors[3], colors[2]))
        {
            initialRocks = new Rock[rocks.Length];
            Seed(radius, size, power, colors[3]);
            initialParticles = particles.ToArray();
            initialRocks.CopyTo(rocks, 0);
            initialRandom = random;
        }

        protected override void ResetEmission()
        {
            random = initialRandom;
            particles.AddRange(initialParticles);
            initialRocks.CopyTo(rocks, 0);
        }

        protected override void EmitDust(double x)
        {
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Dust, x + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(10, 55) * 0.6,
                    -random.Range(2, 22), random.Range(0.3, 0.65), stone.Dust, random.Range(1.3, 2.8));
        }

        protected override (double Life, double Power) BlazeOnLanding() =>
            (random.Range(0.9, 1.5), random.Range(0.55, 0.85));

        private void Seed(double rad, double size, double power, uint ember)
        {
            double y = -rad * 0.3;
            const double earth = 1.6;
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Fire, random.Range(-2.5, 2.5), y + random.Range(-2.5, 2.5),
                    random.Range(-20, 20), random.Range(-40, -10), random.Range(0.18, 0.3),
                    size: random.Range(rad * 0.4, rad * 0.55));
            for (int i = 0; i < Round(28 * power); i++)
            {
                double a = random.Range(0, Tau), d = random.Range(0, rad * 0.55), speed = random.Range(40, 210) * power;
                Spawn(Kind.Fire, Cos(a) * d, y + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.8 - 40,
                    random.Range(0.55, 1.15), size: random.Range(rad * 0.22, rad * 0.46),
                    flags: Chance(0.45) ? Flags.Smokes | Flags.Big : Flags.None);
            }
            for (int i = 0; i < 5; i++)
            {
                double a = random.Range(0, Tau), d = random.Range(rad * 0.1, rad * 0.5);
                Spawn(Kind.Smoke, Cos(a) * d, y + Sin(a) * d, Cos(a) * 30, Sin(a) * 20 - 30,
                    random.Range(0.9, 1.5), Rgb(34, 29, 38), random.Range(rad * 0.15, rad * 0.26),
                    random.Range(0.06, 0.2), Flags.Big);
            }
            for (int i = 0; i < 5; i++)
                Spawn(Kind.Fire, random.Range(-rad * 0.25, rad * 0.25), y, random.Range(-12, 12), random.Range(-180, -100),
                    random.Range(0.8, 1.3), size: random.Range(rad * 0.24, rad * 0.36), delay: random.Range(0, 0.1),
                    flags: Chance(0.6) ? Flags.Smokes | Flags.Big : Flags.None);
            for (int i = 0; i < Round(10 * power); i++)
            {
                double a = random.Range(0, Tau), d = random.Range(0, rad * 0.7), speed = random.Range(15, 100);
                Spawn(Kind.Smoke, Cos(a) * d, y + Sin(a) * d, Cos(a) * speed, Sin(a) * speed * 0.6 - 35,
                    random.Range(1.8, 2.8), size: random.Range(rad * 0.26, rad * 0.44), delay: random.Range(0.12, 0.45), flags: Flags.Big);
            }
            for (int i = 0; i < Round(80 * power); i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(140, 380) * power;
                Spawn(Kind.Spark, 0, y, Cos(a) * speed, Sin(a) * speed - 70, random.Range(0.18, 0.6));
            }
            for (int i = 0; i < Round(40 * power); i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(30, 150);
                Spawn(Kind.Ember, Cos(a) * rad * 0.4, y + Sin(a) * rad * 0.4, Cos(a) * speed,
                    Sin(a) * speed - 75, random.Range(1.2, 2.6), ember);
            }
            // Upstream evaluates the random bound each time it checks this loop.
            for (int i = 0; i < Round(random.Range(9, 14) * Max(0, power - 0.55)); i++)
            {
                double a = -PI / 2 + random.Range(-1.35, 1.35), speed = random.Range(170, 330);
                Spawn(Kind.Brand, 0, y, Cos(a) * speed, Sin(a) * speed, random.Range(0.7, 1.3));
            }
            for (int i = 0; i < Round(rad * 0.5); i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(0, rad * 0.6), -random.Range(1, 5 + rad * 0.04),
                    side * random.Range(3, 9.5) * rad, -random.Range(2, 15), random.Range(1.1, 2), stone.Dust,
                    random.Range(4, 7) + rad / 6, random.Range(0, 0.06), Flags.Big);
            }
            for (int i = 0; i < initialRocks.Length; i++)
            {
                initialRocks[i] = new Rock
                {
                    X = random.Range(-0.4, 0.4) * rad, Y = -3, Vx = random.Range(-9, 9) * rad * 0.25,
                    Vy = -random.Range(7, 16) * rad * 0.9, Life = random.Range(1.8, 2.6),
                    Angle = random.Range(0, Tau), Spin = random.Range(-16, 16), Size = Floor(random.Range(1, 4)),
                };
            }
            for (int i = 0; i < Round(earth * rad * 4); i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.5;
                double speed = random.Range(5, 15) * rad * (1 - 0.45 * Abs(u));
                double life = random.Range(1.2, 2.2);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, u * 0.25 * rad, -1, Cos(a) * speed, Sin(a) * speed, life,
                    shade == 0 ? stone.Light : shade == 3 ? stone.Shade : stone.Body, Chance(0.45) ? 2 : 1);
            }
            for (int i = 0; i < Round(earth * 12); i++)
                Spawn(Kind.Smoke, random.Range(-0.3, 0.3) * rad, -random.Range(2, rad * 0.6), random.Range(-15, 15),
                    -random.Range(60, 190) * earth * 0.6, random.Range(1.6, 2.6), stone.Dust,
                    random.Range(5, 9) * Sqrt(size) + rad / 7, random.Range(0, 0.15), Flags.Big);
        }
    }
}
