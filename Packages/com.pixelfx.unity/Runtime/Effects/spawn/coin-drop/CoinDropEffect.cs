using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/coin-drop.js. Spin, glints, burst and smoke
    // adapted from Sprite Fusion pickup (c) 2026 Hugo Duprez, MIT. See NOTICE.txt.
    internal sealed partial class CoinDropEffect
    {
        internal const int Width = 160, Height = 88, OriginX = 80, OriginY = 78;
        internal const float Duration = 3;
        // At ten coins the last 0.12 s exit ring still fits in the original three seconds.
        internal const int DefaultCount = 7, MaxCount = 10;
        private const double CenterY = -16, Tau = PI * 2, Step = 1.0 / 120;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] gold, smoke;
        private readonly int seed;
        private readonly Coin[] coins;
        private PixelFxRandom random;
        private int tick;
        private double time;

        private struct Coin
        {
            internal double X, Y, Vx, Vy, Phase, Spin, Born, Exit, Glint, RestAt;
            internal int Hits;
            internal bool Gone;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CoinDropEffect(timeline).Render;

        private CoinDropEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            gold = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            coins = new Coin[settings.coinCount];
            if (timeline.Quality == PixelFxQuality.Full)
            {
                smoke = Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c)));
                puffs = new Puff[10];
                // At most three landings per coin, each with one glint and two dust puffs.
                particles = new Particle[8 + coins.Length * (3 * 3 + 5)];
            }
            Reset();
        }

        private int Sign() => random.Range(0, 1) < 0.5 ? -1 : 1;

        private void Reset()
        {
            tick = particleCount = lightCount = 0;
            time = 0;
            random = new PixelFxRandom(seed);
            StartSmoke();
            for (int i = 0; i < coins.Length; i++)
            {
                double u = coins.Length > 1 ? (double)i / (coins.Length - 1) - 0.5 : 0;
                double angle = -PI / 2 + u * 1.6 + random.Range(-0.1, 0.1), speed = random.Range(230, 300);
                coins[i] = new Coin
                {
                    X = random.Range(-3, 3), Y = CenterY,
                    Vx = Cos(angle) * speed * 0.4, Vy = Sin(angle) * speed,
                    Phase = random.Range(0, Tau), Spin = random.Range(9, 15) * Sign(),
                    Exit = 2.15 + i * 0.07 + random.Range(0, 0.1), Glint = random.Range(1.2, 1.9),
                    Born = random.Range(0.04, 0.12)
                };
            }
            Burst(0, true);
            Flash(0, CenterY, 44, gold[4], 0.7, 0.4);
            Flash(0, CenterY, 20, White, 0.7, 0.1);
        }

        private void Advance(ref Coin coin)
        {
            if (coin.Gone || time < coin.Born) return;
            if (time >= coin.Exit)
            {
                coin.Gone = true;
                Burst(coin.X, false);
                Flash(coin.X, -3, 14, gold[5], 0.6, 0.2);
                return;
            }
            if (coin.RestAt > 0) return;
            coin.Vy += 820 * Step;
            coin.Vx -= coin.Vx * 0.4 * Step;
            coin.X += coin.Vx * Step;
            coin.Y += coin.Vy * Step;
            coin.Phase += coin.Spin * Step;
            if (coin.Y < -1.5 || coin.Vy <= 0) return;

            coin.Y = -1.5;
            coin.Hits++;
            Landing(coin.X, coin.Hits == 1);
            if (coin.Vy > 110)
            {
                coin.Vy *= -0.45;
                coin.Vx *= 0.7;
                coin.Spin = coin.Spin * 0.8 + random.Range(-2, 2);
            }
            else coin.RestAt = time;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            int target = (int)Round(Min(Duration, seconds) * 120);
            if (target < tick) Reset();
            while (tick < target)
            {
                tick++;
                time += Step;
                for (int i = 0; i < coins.Length; i++) Advance(ref coins[i]);
                UpdateParticles();
            }

            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                foreach (var coin in coins)
                    if (coin.RestAt > 0 && time < coin.Exit) painter.Glow(coin.X, -1, 7, gold[4], 0.18);
                DrawParticles(true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawPoof();
                foreach (var coin in coins) DrawCoin(coin);
                DrawParticles(false);
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}
