using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/coin-collect.js. Pickup burst and trails from Sprite Fusion, MIT.
    internal sealed partial class CoinCollectEffect
    {
        private sealed class Coin
        {
            internal double X, Y, Vx, Vy, Phase, Spin, Start, FromX, FromY, Bob;
            internal int State, Length;
            internal readonly (double X, double Y)[] Trail = new (double, double)[7];
        }

        private sealed class Fountain : ExplosionParticles
        {
            internal readonly Coin[] Coins;
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double Time => time;
            internal bool Popped { get; private set; }
            internal double Bump { get; private set; }
            internal double Flash { get; private set; }
            internal int Arrived { get; private set; }
            private readonly uint[] c;
            private readonly bool full;

            internal Fountain(int seed, int count, uint[] colors, bool full)
                : base(seed, default, 0, (colors[7], colors[6], colors[5], colors[3]))
            {
                c = colors;
                this.full = full;
                Coins = new Coin[count];
                for (int i = 0; i < count; i++) Coins[i] = new Coin();
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                Popped = false;
                Arrived = 0;
                Flash = Bump = 0;
                Lights.Reset();
                for (int i = 0; i < Coins.Length; i++)
                {
                    Coin coin = Coins[i];
                    double side = i / (double)Max(1, Coins.Length - 1) * 2 - 1;
                    coin.X = 0;
                    coin.Y = CoinY;
                    coin.Vx = side * random.Range(55, 90) + random.Range(-12, 12);
                    coin.Vy = -random.Range(170, 285);
                    coin.Phase = random.Range(0, Tau);
                    coin.Spin = random.Range(9, 14) * Side();
                    coin.State = coin.Length = 0;
                    coin.Start = 0.58 + i * 0.075;
                    coin.Bob = random.Range(0, Tau);
                }
            }

            protected override void Emit()
            {
                if (!Popped && time >= Pop)
                {
                    Popped = true;
                    Lights.Add(0, CoinY, 46, White, 0.8, 0.14);
                    Lights.Add(0, CoinY, 48, c[5], 0.6, 0.5);
                    if (full) Burst();
                }
                if (Popped) foreach (Coin coin in Coins)
                {
                    if (coin.State == 3) continue;
                    coin.Phase += coin.Spin * Step;
                    if (coin.State < 2)
                    {
                        if (coin.State == 0)
                        {
                            coin.Vy += 640 * Step;
                            coin.Vx -= coin.Vx * 2.2 * Step;
                            if (coin.Vy > 0) coin.State = 1;
                        }
                        else
                        {
                            coin.Vy -= coin.Vy * 7 * Step;
                            coin.Vx -= coin.Vx * 4 * Step;
                        }
                        coin.X += coin.Vx * Step;
                        coin.Y += coin.Vy * Step;
                        if (time >= coin.Start)
                        {
                            coin.State = 2;
                            coin.FromX = coin.X;
                            coin.FromY = coin.Y + Sin(time * 6 + coin.Bob) * 1.5;
                        }
                    }
                    if (coin.State == 2) Fly(coin);
                }
                Bump = Max(0, Bump - Step / 0.14);
                Flash = Max(0, Flash - Step / 0.07);
                Lights.Update(Step);
            }

            private void Burst()
            {
                for (int i = 0; i < 14; i++)
                {
                    double a = i / 14.0 * Tau + random.Range(-0.2, 0.2), v = random.Range(80, 170);
                    Spawn(Kind.Spark, Cos(a) * 3, CoinY + Sin(a) * 3, Cos(a) * v, Sin(a) * v - 30, random.Range(0.15, 0.35));
                }
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Dust, random.Range(-6, 6), -1, Side() * random.Range(15, 40), -random.Range(2, 8),
                        random.Range(0.3, 0.5), Hex(0x5a4f6e), random.Range(1.5, 2.5));
                for (int i = 0; i < 10; i++)
                {
                    double a = i / 10.0 * Tau + random.Range(-0.2, 0.2), v = random.Range(70, 130);
                    Spawn(Kind.Star, Cos(a) * 6, CoinY + Sin(a) * 6, Cos(a) * v, Sin(a) * v * (Sin(a) > 0 ? 0.25 : 1),
                        random.Range(0.35, 0.6), c[7 - (int)random.Range(0, 3)], i % 3 != 0 ? 0.6 : random.Range(1.2, 2));
                }
            }

            private void Fly(Coin coin)
            {
                double u = Unit((time - coin.Start) / 0.28), e = u * u, a = 1 - e;
                double mx = coin.FromX + (IconX - coin.FromX) * 0.35, my = Min(coin.FromY, IconY) - 26;
                coin.X = a * a * coin.FromX + 2 * a * e * mx + e * e * IconX;
                coin.Y = a * a * coin.FromY + 2 * a * e * my + e * e * IconY;
                coin.Length = Min(coin.Length + 1, coin.Trail.Length);
                for (int i = coin.Length - 1; i > 0; i--) coin.Trail[i] = coin.Trail[i - 1];
                coin.Trail[0] = (coin.X, coin.Y);
                if (full && Chance(0.25))
                    Spawn(Kind.Star, coin.X + random.Range(-2, 2), coin.Y + random.Range(-2, 2),
                        random.Range(-8, 8), random.Range(-4, 10), random.Range(0.2, 0.4), Chance(0.5) ? c[7] : c[6], 0.6);
                if (u < 1) return;
                coin.State = 3;
                Arrived++;
                Flash = Bump = 1;
                Lights.Add(IconX, IconY, 26, c[5], 0.6, 0.25);
                if (!full) return;
                for (int i = 0; i < 3; i++)
                {
                    double angle = random.Range(0, Tau), speed = random.Range(18, 40);
                    Spawn(Kind.Star, IconX + Cos(angle) * 5, IconY + Sin(angle) * 5, Cos(angle) * speed, Sin(angle) * speed,
                        Min(random.Range(0.25, 0.45), Period - 0.05 - time), Chance(0.5) ? c[7] : c[6], i != 0 ? 0.6 : random.Range(1.2, 1.8));
                }
            }

            internal void Draw(PixelPainter p, bool back) => DrawParticles(p, back);
        }
    }
}
