using System;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/rocket-launcher.js. All three children draw
    // in the parent grid so the exhaust, muzzle smoke and shockwave can overlap.
    internal sealed class RocketLauncherEffect
    {
        internal const int Width = 480, Height = 244, OriginX = 178, OriginY = 198, TargetX = 200;
        internal const float Duration = 6.56f;
        private const double Fire = 0.60, Flight = 0.56;
        // chain.js creates children at age zero on the first eligible 120 Hz tick.
        private const int FireTick = 72, HitTick = 140;
        private static readonly double[] Clock = BuildClock();

        private readonly PixelPainter canvas;
        private readonly PixelFxSettings settings;
        private readonly bool full;
        private ShotgunBlastEffect muzzle;
        private LauncherRocket rocket;
        private ProjectileSmokeCloud cloud;
        private SmallExplosionEffect blast;

        private static double[] BuildClock()
        {
            var clock = new double[(int)Math.Ceiling(Duration * 120) + 1];
            for (int i = 1; i < clock.Length; i++) clock[i] = clock[i - 1] + 1.0 / 120;
            return clock;
        }

        private RocketLauncherEffect(PixelFxTimeline timeline)
        {
            settings = timeline.Settings;
            full = timeline.Quality == PixelFxQuality.Full;
            canvas = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RocketLauncherEffect(timeline).Render;

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength, PixelFxRenderPass pass)
        {
            int tick = (int)Math.Round(time * 120);
            if (tick < FireTick || time >= Duration || (tick < HitTick && pass == PixelFxRenderPass.Back))
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }

            canvas.Clear();
            if (tick >= HitTick && blast == null)
            {
                var impact = settings.Copy();
                impact.seed = unchecked(settings.seed + 2);
                impact.palette = settings.impactPalette;
                blast = new SmallExplosionEffect(impact, full, canvas.Offset(TargetX));
            }

            // Draw the far wave before any foreground cue, including lingering launch smoke.
            if (tick >= HitTick && pass != PixelFxRenderPass.Front)
                blast.Draw(Clock[tick - HitTick], PixelFxRenderPass.Back);
            if (pass != PixelFxRenderPass.Back)
            {
                if (Clock[tick - FireTick] < 3.2) DrawLaunch(tick);
                if (tick >= HitTick) blast.Draw(Clock[tick - HitTick], PixelFxRenderPass.Front);
            }
            canvas.FadeLightEdges();
            canvas.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawLaunch(int tick)
        {
            if (muzzle == null)
            {
                var fire = Array.ConvertAll(settings.palette, color => Hex(PixelFxLibrary.Pack(color)));
                if (full) cloud = new ProjectileSmokeCloud();
                muzzle = new ShotgunBlastEffect(canvas.Offset(34), settings.seed, fire, full, height: 21);
                rocket = new LauncherRocket(canvas.Offset(0, -21), unchecked(settings.seed + 1), fire, full);
            }
            muzzle.Draw(tick - FireTick, cloud);
            if (tick >= HitTick) return;
            // Position follows the parent clock. The animated jet uses the rocket's own age.
            double x = 44 + Math.Pow(Clock[tick] - Fire, 1.5) * (150 / Math.Pow(Flight, 1.5));
            rocket.Draw(x, Clock[tick - FireTick], cloud);
        }
    }
}
