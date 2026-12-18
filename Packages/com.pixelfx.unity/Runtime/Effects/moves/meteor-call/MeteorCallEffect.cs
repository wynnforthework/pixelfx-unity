using System;

namespace PixelFx
{
    // Patch PixelFX moves/meteor-call. Both cues use the parent's clock and pixel grid.
    internal sealed class MeteorCallEffect
    {
        internal const int Width = 380, Height = 240, OriginX = 92, OriginY = 212, TargetX = 170;
        internal const float DropTime = 1.43f, Duration = DropTime + MeteorEffect.Duration;
        // chain.js creates a cue on the first eligible update, then advances it on the next.
        private const int CircleStart = 1, MeteorStart = 172;

        private readonly PixelPainter painter;
        private readonly PixelFxSettings settings;
        private readonly bool full;
        private MagicCircleCastEffect circle;
        private MeteorEffect meteor;

        private MeteorCallEffect(PixelFxTimeline timeline)
        {
            settings = timeline.Settings;
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new MeteorCallEffect(timeline).Render;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (sample >= 0 && sample < Duration)
            {
                int tick = (int)Math.Round(sample * 120);
                // In a shared frame both back passes precede either front pass.
                if (pass != PixelFxRenderPass.Front) Draw(tick, stage, PixelFxRenderPass.Back);
                if (pass != PixelFxRenderPass.Back) Draw(tick, stage, PixelFxRenderPass.Front);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Draw(int tick, PixelFxStage stage, PixelFxRenderPass pass)
        {
            double circleTime = (tick - CircleStart) / 120.0;
            if (stage != PixelFxStage.Impact && circleTime >= 0 && circleTime <= MagicCircleCastEffect.Duration)
            {
                circle ??= new MagicCircleCastEffect(painter, settings, full);
                circle.Draw(circleTime, pass);
            }
            if (stage == PixelFxStage.Cast || tick < MeteorStart) return;
            if (meteor == null)
            {
                var impact = settings.Copy();
                impact.seed = unchecked(settings.seed + 1);
                impact.palette = settings.impactPalette;
                meteor = new MeteorEffect(painter.Offset(TargetX), impact, full);
            }
            meteor.Draw((tick - MeteorStart) / 120.0, pass);
        }
    }
}
