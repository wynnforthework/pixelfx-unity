namespace PixelFx
{
    // Patch PixelFX 5294518 nature/earth-spike.js. See NOTICE.txt.
    // The move schedules this same simulation after the stomp. The standalone spike
    // starts on its own ground pivot at t = 0, without the move's target offset.
    internal static class EarthSpikeEffect
    {
        internal const int Width = 272, Height = 150, OriginX = 136, OriginY = 132;
        internal const double Period = 3.4;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) =>
                render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            EarthStompEffect.CreateSpikeRenderer(timeline, offsetX: 0, delaySteps: 0);
    }
}
