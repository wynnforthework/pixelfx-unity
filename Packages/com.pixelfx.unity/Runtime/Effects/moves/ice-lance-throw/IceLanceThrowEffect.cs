using System;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/ice-lance-throw.js. Poses and hit reactions belong to the game.
    internal sealed class IceLanceThrowEffect
    {
        internal const int Width = 310, Height = 136, OriginX = 86, OriginY = 134;
        internal const int ChargeStep = 8; // First 120 Hz update at or after 0.06 s.
        private readonly IceLanceThrowTimeline move;
        private readonly PixelPainter painter;
        private readonly SpellChargeEffect charge;
        private readonly IceLanceEffect lance;
        private readonly SnowflakeBurstEffect burst;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new IceLanceThrowEffect(timeline).Render;

        private IceLanceThrowEffect(PixelFxTimeline timeline)
        {
            move = (IceLanceThrowTimeline)timeline.Projectile;
            full = timeline.Quality == PixelFxQuality.Full;
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            var cast = settings.Copy();
            cast.palette = settings.glowPalette;
            charge = new SpellChargeEffect(cast);
            // All three cues share one canvas, including its dither grid and edge fade.
            var flight = painter.Offset(-OriginX, -IceLanceThrowTimeline.Height);
            lance = new IceLanceEffect(settings, full, flight, unchecked(settings.seed + 1));
            burst = new SnowflakeBurstEffect(settings, full, painter.Offset(IceLanceThrowTimeline.EndX, -26),
                unchecked(settings.seed + 2));
        }

        // JS accumulates child ages independently from their creation ticks. Rounding
        // to frames moves the flicker and the subpixel wake at the release boundary.
        private static readonly double[] Times = BuildClock();

        private static double[] BuildClock()
        {
            var times = new double[4 * 120 + 1]; // Maximum cast duration.
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 120;
            return times;
        }

        private static double Clock(int ticks) => ticks < Times.Length ? Times[ticks] : ticks / 120.0;

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            int step = (int)Math.Round(time * 120);
            painter.Clear();
            switch (stage)
            {
                case PixelFxStage.Cast:
                    if (step >= ChargeStep) charge.Draw(painter, Clock(step - ChargeStep), full);
                    break;
                case PixelFxStage.Flight:
                    double progress = move.Progress(Clock(step));
                    double tip = IceLanceThrowTimeline.StartX + progress * (IceLanceThrowTimeline.EndX - IceLanceThrowTimeline.StartX);
                    lance.Draw(Clock(step - move.ReleaseStep), OriginX + tip);
                    break;
                case PixelFxStage.Impact:
                    burst.Draw((step - move.ImpactStep) / 120.0);
                    break;
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
            if (stage == PixelFxStage.Impact && strength < 1)
                for (int i = 3; i < pixels.Length; i += 4)
                    pixels[i] = (byte)(pixels[i] * strength + 0.5);
        }
    }
}
