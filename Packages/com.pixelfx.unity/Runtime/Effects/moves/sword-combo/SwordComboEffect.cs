using System;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/sword-combo.js and core/chain.js.
    internal static class SwordComboEffect
    {
        internal const int Width = 264, Height = 150, OriginX = 72, OriginY = 130, TargetX = 118;
        internal const float Duration = 2.975f;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var draw = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => draw(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            bool full = timeline.Quality == PixelFxQuality.Full;
            var canvas = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            var slash = new SwordSlashEffect(timeline, canvas);
            var cross = new DoubleSlashEffect(canvas.Offset(10), unchecked(settings.seed + 1),
                settings.glowPalette, settings.sparkPalette, full);
            var cleave = new HeavyCleaveEffect(canvas.Offset(20));
            var colors = Array.ConvertAll(settings.impactPalette, c => PixelFxLibrary.Pack(c));
            int previous = -1;

            return (pixels, _, sample, _, pass) =>
            {
                // The first eligible 120 Hz update creates each cue at age zero.
                // For starts at 0, 0.50 and 1.04 s these are ticks 1, 60 and 125.
                int tick = (int)Math.Round(sample * 120);
                bool finishing = tick >= 125 && tick < 354;
                canvas.Clear();
                if (finishing)
                {
                    if (previous < 0 || tick < previous)
                        cleave.Reset(unchecked(settings.seed + 2), colors, 0x4a3f69, settings.bladeWidth, settings.sparks, full);
                    cleave.Advance((tick - 125) / 120.0);
                    previous = tick;
                    if (pass != PixelFxRenderPass.Front) cleave.DrawBack();
                }
                if (pass != PixelFxRenderPass.Back)
                {
                    if (tick >= 1 && tick < 92) slash.Draw((tick - 1) / 120.0);
                    if (tick >= 60 && tick < 157) cross.Draw((tick - 60) / 120.0);
                    if (finishing) cleave.DrawFront();
                }
                canvas.FadeLightEdges();
                canvas.Composite(pixels, true, false, roundRgb: true);
            };
        }
    }
}
