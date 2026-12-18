using System;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/holy-smite.js. The game drives the cast and target reaction.
    internal static class HolySmiteEffect
    {
        internal const int Width = 252, Height = 182, OriginX = 42, OriginY = 151, TargetX = 118;
        internal const float Duration = 2.8f;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var smite = SmiteEffect.CreateLayerRenderer(timeline, roundRgb: true);
            return (pixels, stage, time, strength, pass) =>
            {
                // chain.js creates even a time-zero child on the first update, at age zero.
                int step = (int)Math.Round(time * 120);
                if (step == 0)
                {
                    Array.Clear(pixels, 0, pixels.Length);
                    return;
                }
                smite(pixels, stage, (step - 1) / 120.0, strength, pass);
            };
        }
    }
}
