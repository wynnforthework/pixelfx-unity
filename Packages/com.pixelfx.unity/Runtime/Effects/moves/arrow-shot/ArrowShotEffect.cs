using System;

namespace PixelFx
{
    // Patch PixelFX moves/arrow-shot. The parent canvas is anchored at the archer's feet.
    internal sealed class ArrowShotEffect
    {
        internal const int Width = 300, Height = 74, OriginX = 38, OriginY = 66;
        private readonly ArrowShotTimeline move;
        private readonly PixelPainter painter;
        private readonly ArrowShotProjectile arrow;
        private readonly HitSparkEffect spark;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new ArrowShotEffect(timeline).Render;

        private ArrowShotEffect(PixelFxTimeline timeline)
        {
            move = (ArrowShotTimeline)timeline.Projectile;
            bool full = timeline.Quality == PixelFxQuality.Full;
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY - ArrowShotTimeline.Height)
                { LightStrength = settings.glow };
            arrow = new ArrowShotProjectile(painter, settings, full);

            // The second cue uses seed + 1 and bursts ten pixels back from the arrow tip.
            var hit = settings.Copy();
            hit.seed = unchecked(settings.seed + 1);
            hit.palette = settings.sparkPalette;
            var canvas = new PixelPainter(Width, Height, OriginX + ArrowShotTimeline.EndX - 10, OriginY);
            spark = new HitSparkEffect(hit, full, canvas, height: 30);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            int step = (int)Math.Round(time * 120);
            if (stage == PixelFxStage.Flight)
            {
                painter.Clear();
                double x = ArrowShotTimeline.StartX + move.Progress(time) * (ArrowShotTimeline.EndX - ArrowShotTimeline.StartX);
                arrow.Draw(x, Math.Max(0, step - move.ReleaseStep) / 120.0);
                painter.FadeLightEdges();
                painter.Composite(pixels, true, false, roundRgb: true);
            }
            else if (stage == PixelFxStage.Impact)
            {
                spark.Render(pixels, Math.Max(0, step - move.ImpactStep) / 120.0);
                if (strength < 1)
                    for (int i = 3; i < pixels.Length; i += 4)
                        pixels[i] = (byte)(pixels[i] * strength + 0.5);
            }
            else Array.Clear(pixels, 0, pixels.Length);
        }
    }
}
