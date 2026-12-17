using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/spark-arc.js. Bowed arc, flicker and contacts
    // adapted from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class SparkArcEffect
    {
        internal const int Width = 124, Height = 120, OriginX = 62, OriginY = 108;
        internal const float Duration = 2;
        private const int Fps = 30;
        private const double Snap = 1.42, Rise = 58;
        private static readonly uint[] Steel =
        {
            Hex(0x151823), Hex(0x262c3b), Hex(0x3d4558), Hex(0x5f6a82), Hex(0x8f9bb2), Hex(0xd2daea)
        };
        private static readonly uint[] Ceramic = { Hex(0x4b4458), Hex(0x857d96), Hex(0xc9c1d6), Hex(0xefe9f6) };
        private static readonly uint[] Smoke = { Hex(0x7b6f72), Hex(0x5d5660), Hex(0x433d48), Hex(0x2b2630), Hex(0x1a171e) };
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private static readonly double[] ContactTimes = BuildContactTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly int seed;
        private readonly uint[] colors, sparks;

        private SparkArcEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new SparkArcEffect(timeline).Render;

        // Preserve the upstream clock even on a direct seek into a particle burst.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)Duration * Fps];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / Fps;
            return times;
        }

        // Invert the climb once for each half-pixel of both rods. Unreached points
        // still carry heat from the previous cycle.
        private static double[] BuildContactTimes()
        {
            var times = new double[121];
            for (int i = 0; i < times.Length; i++)
                times[i] = Snap * Pow(Clamp((i * 0.5 - 1.5) / Rise, 0, 1), 1 / 1.35);
            return times;
        }

        private static double RodX(double height) => 4.5 + height / 60 * 19.5;
        private static double ArcHeight(double t) => 1.5 + Rise * Pow(Clamp(t / Snap, 0, 1), 1.35);
        private static double Age(double time, double born) => ((time - born) % Duration + Duration) % Duration;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            int frame = (int)Round(sample * Fps) % FrameTimes.Length;
            double time = FrameTimes[frame], height = ArcHeight(time);
            bool climbing = time < Snap;
            painter.Clear();
            painter.Glow(0, -14, 50, colors[3], climbing ? 0.2 + 0.15 * (1 - time / Snap) : 0.06);
            DrawStand(time);
            DrawArc(frame, time, height);

            if (sparks != null)
            {
                DrawSmoke(time);
                Burst(time, 0, 12, 11, 1.5, -PI / 2, 1, 60, 170);
                Burst(time, Snap, 14, 12, Rise, -PI / 2, 1.3, 50, 160);
                for (int i = 0; i < 3; i++)
                {
                    double born = 0.45 + 0.35 * i;
                    Burst(time, born, 2, 20 + i, ArcHeight(born), PI / 2, 0.5, 5, 30);
                }
            }
            if (climbing || time - Snap < 0.25)
                painter.Glow(0, -12 - height, 26, colors[4], climbing ? 0.25 : 0.4 * (1 - (time - Snap) / 0.25));
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawStand(double time)
        {
            for (int y = -3; y < 0; y++)
                painter.Line(-18, y, 17, y, Steel[y == -3 ? 3 : 1]);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int y = -9; y < -3; y++)
                for (int x = 2; x <= 6; x++)
                {
                    int band = (y & 1) == 0 ? (x < 4 ? 3 : x < 6 ? 2 : 1) : (x < 5 ? 1 : 0);
                    painter.Dot(side < 0 ? -x - 1 : x, y, Ceramic[band]);
                }

                for (int i = 0; i < ContactTimes.Length; i++)
                {
                    double h = i * 0.5, x = side * RodX(h), y = -9 - h;
                    double age = time - ContactTimes[i];
                    double hot = Exp(-(age < 0 ? age + Duration : age) / 0.26);
                    double temperature = hot * 1.05 - 0.12;
                    uint ink = temperature > 0.06 ? LightningImpact.HeatColor(temperature) : Steel[side < 0 ? 4 : 3];
                    painter.Dot(x, y, ink);
                    painter.Dot(x + side, y, hot > 0.35 ? LightningImpact.HeatColor(hot * 0.6) : Steel[side < 0 ? 2 : 1]);
                    if (hot > 0.3 && (i & 3) == 0) painter.Glow(x, y, 5, ink, 0.25 * hot);
                }
                double tip = side * (RodX(60) + 0.5);
                painter.Circle(tip, -69, 1.6, Steel[4]);
                painter.Dot(tip - 0.5, -70, Steel[5]);
            }
        }

        private void DrawArc(int frame, double time, double height)
        {
            var random = new PixelFxRandom(seed, 1, frame);
            double x = RodX(height), y = -9 - height;
            if (time < Snap)
            {
                double u = time / Snap;
                double sputter = u > 0.88 && random.Range(0, 1) < 0.25 ? 0.4 : 1;
                double power = (frame == 0 ? 1 : 1 - 0.22 * u) * sputter * (0.82 + 0.18 * random.Range(0, 1));
                double bow = -(1.5 + 13 * u * u) * (0.8 + 0.4 * random.Range(0, 1));
                bolt.Bowed(ref random, -x, y, x, y, bow, 0.18 + 0.12 * u, 0.12 + 0.25 * u);
                bolt.Stroke(power, frame == 0 ? 0.95 : 0.8, frame == 0, light: 0.7);
                painter.GlowLine(-x, y + bow * 0.5, x, y + bow * 0.5, 12, colors[4], 0.22 * power);
                for (int side = -1; side <= 1; side += 2)
                {
                    painter.Circle(side * x, y, 1.8 + 0.6 * power, colors[5]);
                    painter.Dot(side * x, y, White);
                    painter.Glow(side * x, y, 12, colors[5], 0.55 * power);
                }
                if (time < 0.1) painter.Glow(0, -11, 26, colors[6], 0.45 * (1 - time / 0.1));
            }
            else if (time - Snap < 2.0 / Fps)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    double endX = side * (x - random.Range(5, 9)), endY = y - random.Range(2, 6);
                    bolt.Zigzag(ref random, side * x, y, endX, endY, 0.4, 0.3);
                    bolt.Crackle(0.7, 0.4);
                }
                painter.Glow(0, y - 8, 30, colors[4], 0.5);
            }
            else if (time > Duration - 0.16 && random.Range(0, 1) < 0.7)
            {
                double left = -10.5 - random.Range(0, 2), right = -10.5 - random.Range(0, 2);
                bolt.Zigzag(ref random, -4.5, left, 4.5, right, 0.5, 0);
                bolt.Crackle(0.4 + 0.3 * random.Range(0, 1), 0.35);
            }
        }

        private void DrawSmoke(double time)
        {
            uint tint = Mix(Hex(0x6a6478), colors[5], 0.3);
            for (int i = 0; i < 3; i++)
            {
                double born = (i + 1) / 3.2 * Snap, age = Age(time, born);
                if (age >= 1) continue;
                double alpha = Min(1, age * 12) * Min(1, (1 - age) * 2.4) * 0.58;
                if (alpha <= 0.01) continue;
                double x = (i == 1 ? 3 : -3) + Sin(age * 3 + i) * 2, y = -15 - ArcHeight(born) - age * 20;
                double r = (1.8 + i * 0.3) * (0.65 + Min(1, age * 2.5) * 0.45 + age * 0.4);
                uint ink = Mix(tint, Smoke[(int)(age * Smoke.Length)], age);
                painter.Disc(x, y, r, ink, alpha * 0.45);
                painter.Disc(x + r * 0.05, y + r * 0.06, r * 0.74, ink, alpha * 0.62);
                if (age < 0.5)
                    painter.Disc(x - r * 0.22, y - r * 0.3, r * 0.5, Mix(ink, White, 0.12), alpha * 0.4 * (1 - age * 2));
            }
        }

        private void Burst(double time, double born, int count, int stream, double height, double direction,
            double spread, double minSpeed, double maxSpeed)
        {
            double age = Age(time, born);
            if (age >= 0.6) return;
            for (int i = 0; i < count; i++)
            {
                var random = new PixelFxRandom(seed, stream, i);
                double life = random.Range(0.25, 0.6);
                if (age >= life) continue;
                int side = (i & 1) == 0 ? -1 : 1;
                double x = RodX(height) * (born == Snap ? random.Range(-0.8, 0.8) : side);
                double y = -9 - height - (born == Snap ? 6 : 0);
                double angle = direction + (born == 0 ? side * 0.6 : 0) + random.Range(-spread, spread);
                double speed = random.Range(minSpeed, maxSpeed);
                bolt.DrawSpark(x, y, Cos(angle) * speed, Sin(angle) * speed, age, life, sparks);
            }
        }
    }
}
