using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/big-explosion.js and explosions/_lib.js.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BigExplosionParticles
    {
        private const int RockCount = 26;
        private const double TrailLife = 0.45;
        private const int Capacity = (int)(TrailLife / Step) + 2;

        private struct Trail
        {
            internal double Heat;
            internal int Head, Count;
        }

        private readonly Trail[] trails = new Trail[RockCount];
        private readonly (double X, double Y, double Time)[] points =
            new (double, double, double)[RockCount * Capacity];

        private void EmitDebris(double radius)
        {
            const double earth = 1.6;
            for (int i = 0; i < 18; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, side * random.Range(0, radius * 0.6), -random.Range(1, 6),
                    side * random.Range(3, 9) * radius, -random.Range(2, 15), random.Range(1.3, 2.2),
                    stone.Dust, random.Range(8, 12), random.Range(0, 0.06), Flags.Big);
            }
            for (int i = 0; i < Round(earth * 12); i++)
                Spawn(Kind.Smoke, random.Range(-0.3, 0.3) * radius, -random.Range(2, radius * 0.6),
                    random.Range(-15, 15), -random.Range(60, 190) * earth * 0.6, random.Range(1.6, 2.6),
                    stone.Dust, random.Range(8, 12), random.Range(0, 0.15), Flags.Big);
            for (int i = 0; i < Round(earth * radius * 4); i++)
            {
                double u = random.Range(-1, 1), a = -PI / 2 + u * 0.55;
                double speed = random.Range(5, 15) * radius * (1 - 0.45 * Abs(u)), life = random.Range(1.4, 2.4);
                int shade = (int)random.Range(0, 4);
                Spawn(Kind.Grit, u * 0.25 * radius, -1, Cos(a) * speed, Sin(a) * speed, life,
                    shade == 0 ? stone.Light : shade == 3 ? stone.Shade : stone.Body, Chance(0.45) ? 2 : 1);
            }
            for (int i = 0; i < rocks.Length; i++)
            {
                bool big = i < 10, hot = Chance(0.45);
                int side = Side();
                rocks[i] = new Rock
                {
                    X = random.Range(-0.4, 0.4) * radius, Y = -4,
                    Vx = side * random.Range(30, big ? 120 : 150),
                    Vy = -random.Range(big ? 280 : 320, big ? 480 : 560),
                    Life = random.Range(3.6, 5), Angle = random.Range(0, Tau), Spin = random.Range(-14, 14),
                    Size = big ? random.Range(2.6, 3.8) : random.Range(1.2, 2.4),
                };
                trails[i].Heat = hot ? random.Range(0.6, 1) : 0;
            }
        }

        protected override void AdvanceRocks()
        {
            // Upstream processes landing and trail emissions in reverse rock order.
            for (int i = rocks.Length - 1; i >= 0; i--)
            {
                ref var r = ref rocks[i];
                double previous = r.Vy;
                AdvanceRock(ref r, 0.3);
                if (r.Life <= 0) continue;
                if (r.X < -BigExplosionEffect.OriginX + 7 || r.X > BigExplosionEffect.Width - BigExplosionEffect.OriginX - 7)
                {
                    r.Life = 0;
                    continue;
                }
                ref var trail = ref trails[i];
                if (trail.Heat > 0)
                {
                    trail.Heat = Max(0, trail.Heat - Step * 0.3);
                    if (!r.Rest && trail.Heat > 0.25)
                    {
                        points[i * Capacity + trail.Head] = (r.X, r.Y, time);
                        trail.Head = (trail.Head + 1) % Capacity;
                        trail.Count = Min(Capacity, trail.Count + 1);
                        if (Chance(14 * Step))
                            Spawn(Kind.Fire, r.X, r.Y, r.Vx * 0.1, r.Vy * 0.1 - 8, random.Range(0.16, 0.3),
                                size: random.Range(1.2, 2.2));
                    }
                    else if (r.Rest && Chance(3 * trail.Heat * Step))
                        Spawn(Kind.Smoke, r.X, r.Y - 1, random.Range(-3, 3), -random.Range(5, 12),
                            random.Range(0.8, 1.4), size: random.Range(1.6, 2.6));
                }
                if (previous > 60 && r.Vy <= 0)
                {
                    for (int j = 0; j < 2 + Round(r.Size); j++)
                        Spawn(Kind.Dust, r.X + random.Range(-1.5, 1.5), -0.5, Side() * random.Range(10, 50),
                            -random.Range(2, 20), random.Range(0.3, 0.7), stone.Dust, random.Range(1.3, 1 + r.Size));
                    if (trail.Heat > 0.5 && !r.Dusted) AddBlaze(r.X, random.Range(1.2, 2.2), 0.45);
                }
                if (r.Rest) r.Dusted = true;
            }
        }

        private void DrawDebris(PixelPainter painter)
        {
            for (int i = 0; i < rocks.Length; i++)
            {
                var r = rocks[i];
                if (r.Life <= 0) continue;
                var trail = trails[i];
                double lastX = double.NaN, lastY = double.NaN;
                for (int j = 1; j <= trail.Count; j++)
                {
                    var q = points[i * Capacity + (trail.Head + Capacity - j) % Capacity];
                    double age = (time - q.Time) / TrailLife;
                    if (age >= 1) break;
                    double dx = q.X - lastX, dy = q.Y - lastY;
                    if (dx * dx + dy * dy < 1.6 * 1.6) continue;
                    lastX = q.X;
                    lastY = q.Y;
                    double radius = (0.6 + r.Size * 0.3) * (0.7 + age * 2.6);
                    if (age < 0.12 * trail.Heat)
                        painter.Circle(q.X, q.Y - age * 6, radius * 0.8, fire[age < 0.05 ? 3 : 5]);
                    else
                        painter.SoftDisc(q.X, q.Y - age * 6, radius, BigExplosionCloud.Smoke[1 + (int)Floor(age * 3)],
                            0.55 * (1 - age), 0);
                }
                DrawRock(painter, r, trail.Heat, fire);
            }
        }
    }
}
