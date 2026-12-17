using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/storm-cloud.js. Bolt and flicker adapted
    // from Sprite Fusion lightning, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StormCloudEffect
    {
        internal const int Width = 168, Height = 176, OriginX = 84, OriginY = 164;
        internal const float Duration = 3;
        private const int Fps = 30, StrikeFrame = 52, StrikeBillow = 12;
        private static readonly double[] Power = { 1, 0.7, 0.3, 0.95, 0.5, 0.75, 0.2 };
        private static readonly (int Frame, int Billow, double Power)[] Flashes =
        {
            (7, 2, 0.8), (8, 9, 0.55), (29, 1, 0.75), (31, 10, 1), (33, 3, 0.5),
            (70, 0, 0.8), (71, 4, 0.55), (72, 5, 0.35)
        };
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly int seed;
        private readonly uint[] colors, cloud, rain, sparks;
        private readonly double sourceX, targetX;

        internal static Color[] DefaultCloudPalette() => new Color[]
        {
            new Color32(0x09, 0x07, 0x0f, 255), new Color32(0x12, 0x0f, 0x1e, 255),
            new Color32(0x1b, 0x18, 0x2e, 255), new Color32(0x25, 0x26, 0x40, 255),
            new Color32(0x32, 0x37, 0x58, 255), new Color32(0x46, 0x4d, 0x78, 255),
            new Color32(0x64, 0x6b, 0x9c, 255)
        };

        internal static Color[] DefaultRainPalette() => new Color[]
        {
            new Color32(0x2b, 0x32, 0x50, 255), new Color32(0x46, 0x52, 0x7a, 255),
            new Color32(0x6d, 0x7c, 0xab, 255), new Color32(0xa5, 0xb5, 0xe0, 255)
        };

        private StormCloudEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            cloud = Array.ConvertAll(settings.cloudPalette, c => Hex(PixelFxLibrary.Pack(c)));
            rain = Array.ConvertAll(settings.rainPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            var random = new PixelFxRandom(seed, 5, StrikeFrame);
            sourceX = Billows[StrikeBillow].X + random.Range(-4, 4);
            targetX = random.Range(-24, 24);
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new StormCloudEffect(timeline).Render;

        // Use the accumulated JS clock for particle ages, even on a backward seek.
        private static double[] BuildFrameTimes()
        {
            var times = new double[(int)Duration * Fps];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / Fps;
            return times;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            int frame = (int)Round(sample * Fps) % FrameTimes.Length;
            double phase = frame / (double)FrameTimes.Length, time = FrameTimes[frame];
            int strike = frame - StrikeFrame;
            bool striking = (uint)strike < Power.Length;
            int litIndex = striking ? StrikeBillow : -1;
            double power = striking ? Power[strike] : 0;
            // The eight internal flashes occupy distinct frames outside the ground strike.
            foreach (var flash in Flashes)
            {
                if (flash.Frame != frame) continue;
                litIndex = flash.Billow;
                power = flash.Power;
                break;
            }

            painter.Clear();
            DrawRain(time, power > 0.5);
            if (sparks != null) DrawWisps(phase);
            double lightX = DrawCloud(phase, litIndex, power);
            if (striking) DrawStrike(power, strike == 0);
            else if (power > 0.6) DrawDischarge(frame, lightX);
            if (sparks != null) DrawSparks(time);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawRain(double time, bool lit)
        {
            int stream = unchecked(seed + 11);
            // Simplified keeps one in three drops with the same trajectories.
            for (int i = 0; i < 150; i += sparks == null ? 3 : 1)
            {
                var timing = new PixelFxRandom(stream, i, 911);
                double age = ((time - timing.Range(0, Duration)) % Duration + Duration) % Duration;
                if (age >= timing.Range(0.5, 0.62)) continue;
                var random = new PixelFxRandom(stream, i);
                double x0 = random.Range(-62, 62), vy = random.Range(190, 240), vx = -vy * 0.18;
                double landing = -(CloudBase + 4) / vy;
                if (age < landing)
                {
                    double x = x0 + vx * age, y = CloudBase + 4 + vy * age, length = random.Range(4, 6.5);
                    var ink = lit ? (colors[3], colors[3], colors[5]) : (rain[1], rain[2], rain[3]);
                    painter.Line(x - vx * 0.018 * (length / 4), y - length, x, y, ink,
                        static (u, c) => (u > 0.7 ? c.Item3 : u > 0.35 ? c.Item2 : c.Item1, 1));
                }
                else if (sparks != null && age < landing + 0.12)
                {
                    double x = x0 + vx * landing, u = (age - landing) / 0.12;
                    double dx = 1 + u * 2.5, y = -1 - Sin(u * PI) * 2.5;
                    uint ink = rain[u < 0.5 ? 3 : 2];
                    painter.Dot(x - dx, y, ink);
                    painter.Dot(x + dx, y, ink);
                    if (u < 0.4) painter.Dot(x, 0, rain[3]);
                }
            }
        }

        private void DrawDischarge(int frame, double x)
        {
            var random = new PixelFxRandom(seed, 7, frame);
            double left = x - random.Range(12, 22), y0 = CloudBase - random.Range(2, 6);
            double right = x + random.Range(12, 22), y1 = CloudBase - random.Range(1, 5);
            bolt.Zigzag(ref random, left, y0, right, y1, 0.25, 0.5);
            bolt.Crackle(0.6, 0.4);
        }

        private void DrawStrike(double power, bool first)
        {
            var random = new PixelFxRandom(seed, 9, StrikeFrame);
            bolt.Zigzag(ref random, sourceX, CloudBase - 3, targetX, 0, 0.22, 0.7);
            bolt.Stroke(power, first ? 1.15 : 1, first);
            painter.Circle(targetX, -1, 3 * power + 1.5, colors[2]);
            painter.Circle(targetX, -1, 3 * power + 0.5, colors[5]);
            painter.Circle(targetX, -1, 2 * power, White);
            painter.Glow(targetX, -22, 78, colors[3], 0.5 * power);
            painter.Glow(targetX, -3, 18, colors[5], 0.45 * power);
            painter.Glow(sourceX, CloudBase, 84, colors[4], 0.3 * power);
        }

        private void DrawSparks(double time)
        {
            double age = ((time - StrikeFrame / (double)Fps) % Duration + Duration) % Duration;
            if (age >= 0.6) return;
            for (int i = 0; i < 16; i++)
            {
                var random = new PixelFxRandom(seed, 31, i);
                double life = random.Range(0.25, 0.6);
                if (age >= life) continue;
                double angle = -PI / 2 + random.Range(-1.3, 1.3), speed = random.Range(60, 200);
                bolt.DrawSpark(targetX, -1, Cos(angle) * speed, Sin(angle) * speed, age, life, sparks);
            }
        }
    }
}
