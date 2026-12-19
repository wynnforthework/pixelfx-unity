using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class ShatterDeathEffect
    {
        private struct Shard
        {
            internal double X, Y, Vx, Vy, GravityScale, Life, Angle, Spin, Size;
            internal uint Ink;
            internal bool Rest;
        }

        private readonly Shard[] shards = new Shard[5 + 64];
        private int shardCount;

        // Consume the same random draws before the burst so both qualities launch identical facets.
        private void Accent(Kind kind, double x, double y, double vx, double vy, double life, uint ink, double size)
        {
            if (full) Spawn(kind, x, y, vx, vy, life, ink, size);
            else random.Range(0, 1);
        }

        protected override void Emit()
        {
            if (time < Lock)
            {
                if (Chance(0.7))
                    Accent(Kind.Star, random.Range(-10, 10), top + Level, random.Range(-12, 12), -random.Range(0, 18),
                        random.Range(0.25, 0.5), Chance(0.5) ? White : colors[6], random.Range(0.8, 1.8));
                if (Chance(0.25))
                    Accent(Kind.Vapour, random.Range(-8, 8), -1, Side() * random.Range(15, 50), -random.Range(2, 10),
                        random.Range(0.6, 1), colors[6], random.Range(2, 3.5));
            }
            if (!locked && time >= Lock)
            {
                locked = true;
                lockLight = 0.3;
                for (int i = 0; i < 6; i++)
                    Accent(Kind.Star, random.Range(-12, 12), -random.Range(4, 36), 0, -4,
                        random.Range(0.35, 0.7), Chance(0.5) ? White : colors[6], random.Range(1.2, 2.4));
            }
            if (locked && time < Crack && Chance(0.08))
                Accent(Kind.Star, random.Range(-11, 11), -random.Range(2, 36), 0, -3,
                    random.Range(0.3, 0.6), Chance(0.5) ? White : colors[6], random.Range(0.8, 2));
            if (!cracked && time >= Crack)
            {
                cracked = true;
                EmitShards(false);
                crackLight = 0.1;
            }
            if (!burst && time >= Burst)
            {
                burst = true;
                LaunchPieces();
                if (full)
                {
                    EmitShards(true);
                    for (int i = 0; i < 14; i++)
                        Spawn(Kind.Vapour, random.Range(-10, 10), -random.Range(1, 20), Side() * random.Range(20, 80),
                            -random.Range(4, 20), random.Range(0.6, 1.1), Chance(0.5) ? colors[6] : colors[5], random.Range(2.5, 4.5));
                    for (int i = 0; i < 16; i++)
                        Spawn(Kind.Star, random.Range(-16, 16), -random.Range(4, 38), random.Range(-40, 40), -random.Range(10, 60),
                            random.Range(0.4, 1), Chance(0.5) ? White : colors[6], random.Range(1, 2.4));
                }
                flash = 0.14;
                afterglow = 0.5;
            }
            if (burst) AdvancePieces();
            if (full) AdvanceShards();
            lockLight -= Step;
            crackLight -= Step;
            flash -= Step;
            afterglow -= Step;
        }

        private void EmitShards(bool breaking)
        {
            int count = breaking ? 64 : 5;
            for (int i = 0; i < count; i++)
            {
                double angle = breaking ? -PI / 2 + random.Range(-1.45, 1.45) : random.Range(0, Tau);
                double speed = random.Range(60, breaking ? 180 : 150);
                var shard = new Shard
                {
                    X = HitX + (breaking ? random.Range(-6, 6) : 0),
                    Y = HitY + (breaking ? random.Range(-8, 8) : 0),
                    Vx = Cos(angle) * speed, Vy = Sin(angle) * speed - (breaking ? 0 : 60),
                    GravityScale = breaking ? 0.85 : 0.8,
                    Life = breaking ? random.Range(0.9, 1.6) : random.Range(0.5, 0.9),
                    Angle = random.Range(0, Tau), Spin = random.Range(-20, 20),
                    Size = breaking ? random.Range(1.5, 3.2) : random.Range(1, 2),
                    Ink = breaking ? colors[7 - (int)random.Range(0, 3)] : colors[6]
                };
                if (full) shards[shardCount++] = shard;
            }
        }

        private void AdvanceShards()
        {
            for (int i = 0; i < shardCount; i++)
            {
                ref var b = ref shards[i];
                if ((b.Life -= Step) <= 0 || b.Rest) continue;
                b.Vy += Gravity * b.GravityScale * Step;
                b.Vx -= b.Vx * 0.6 * Step;
                b.Vy -= b.Vy * 0.6 * Step;
                b.X += b.Vx * Step;
                b.Y += b.Vy * Step;
                b.Angle += b.Spin * Step;
                if (b.Y < 0 || b.Vy <= 0) continue;
                b.Y = -0.01;
                if (b.Vy <= 70) b.Rest = true;
                else
                {
                    b.Vy *= -0.3;
                    b.Vx *= 0.7;
                    b.Spin *= 0.6;
                }
            }
        }

        private void DrawShards()
        {
            for (int i = 0; i < shardCount; i++)
            {
                ref readonly var b = ref shards[i];
                if (b.Life <= 0) continue;
                double alpha = Min(1, b.Life / 0.4), c = Cos(b.Angle), s = Sin(b.Angle);
                for (double d = -b.Size / 2; d <= b.Size / 2; d += 0.5)
                    painter.Dot(b.X + c * d, b.Y + s * d, d > b.Size / 2 - 0.6 ? White : b.Ink, alpha);
            }
        }
    }
}
