using System;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/pistol-shots.js. Each shot contributes three
    // consecutive chain cues, with independent seeds and overlapping lifetimes.
    internal sealed class PistolShotsEffect
    {
        internal const int Width = 378, Height = 76, OriginX = 111, OriginY = 72, TargetX = 180;
        internal const float Duration = 2.6f;
        private const double Flight = 0.12;
        private static readonly (double Start, int Fire, int Hit)[] Shots =
            { (0.14, 17, 32), (0.42, 51, 65), (0.70, 84, 99) };
        private static readonly double[] Clock = BuildClock();
        private readonly PixelPainter canvas = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly (PistolShotEffect Muzzle, BulletTracerEffect Tracer, HitSparkEffect Spark)[] rounds =
            new (PistolShotEffect, BulletTracerEffect, HitSparkEffect)[Shots.Length];
        private readonly ProjectileSmokeCloud cloud;

        // Accumulate the parent and child clocks just like chain.js. Rounding a
        // fractional tracer position before shading can move a pixel at the rim.
        private static double[] BuildClock()
        {
            var times = new double[313];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 120;
            return times;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new PistolShotsEffect(timeline).Render;

        private PistolShotsEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            bool full = timeline.Quality == PixelFxQuality.Full;
            canvas.LightStrength = settings.glow;
            if (full) cloud = new ProjectileSmokeCloud();
            var fire = Array.ConvertAll(settings.palette, color => Hex(PixelFxLibrary.Pack(color)));
            var impact = settings.Copy();
            impact.palette = settings.impactPalette;
            var muzzleCanvas = canvas.Offset(28);
            var tracerCanvas = canvas.Offset(0, -32);
            var impactCanvas = canvas.Offset(TargetX - 10);
            for (int i = 0; i < rounds.Length; i++)
            {
                int seed = unchecked(settings.seed + i * 3);
                impact.seed = unchecked(seed + 2);
                rounds[i] = (new PistolShotEffect(muzzleCanvas, seed, fire, full, height: 32),
                    new BulletTracerEffect(tracerCanvas, unchecked(seed + 1), fire),
                    new HitSparkEffect(impact, full, impactCanvas, height: 28));
            }
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            int tick = (int)Math.Round(time * 120);
            if (tick < Shots[0].Fire || time >= Duration)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }

            canvas.Clear();
            for (int i = 0; i < rounds.Length; i++)
            {
                var shot = Shots[i];
                int age = tick - shot.Fire;
                if (age < 0) break;
                var round = rounds[i];
                round.Muzzle.Draw(age, cloud);
                if (tick < shot.Hit)
                {
                    double x = 32 + (Clock[tick] - shot.Start) * ((TargetX - 10 - 32) / Flight);
                    round.Tracer.Draw(x, Clock[age], cloud);
                }
                else if (Clock[tick - shot.Hit] < HitSparkEffect.Duration)
                    round.Spark.Draw(Clock[tick - shot.Hit]);
            }
            canvas.FadeLightEdges();
            canvas.Composite(pixels, true, false, roundRgb: true);
        }
    }
}
