using System;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/ground-pound.js. The game drives the jump and hit reactions.
    internal static class GroundPoundEffect
    {
        internal const int Width = 304, Height = 204, OriginX = 152, OriginY = 168, TargetX = 80;
        internal const float Duration = 3.82f;
        // chain.js creates Ground Slam at age zero on the first 120 Hz tick at or after 0.62 s.
        private const int LandingStep = 75;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            // Match Uint8ClampedArray rounding while keeping standalone Ground Slam's original output.
            var slam = GroundSlamEffect.CreateLayerRenderer(timeline, roundRgb: true);
            return (pixels, stage, time, strength, pass) =>
            {
                int age = (int)Math.Round(time * 120) - LandingStep;
                if (age < 0)
                {
                    Array.Clear(pixels, 0, pixels.Length);
                    return;
                }
                slam(pixels, stage, age / 120.0, strength, pass);
            };
        }
    }
}
