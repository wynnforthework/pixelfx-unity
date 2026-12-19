using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/warp-in.js. See NOTICE.txt.
    internal sealed partial class WarpInEffect
    {
        internal const int Width = 192, Height = 168, OriginX = 96, OriginY = 128;
        internal const float Duration = 3, DefaultWidth = 15, MinWidth = 4, MaxWidth = 32;
        private const int Top = -OriginY;
        private const double Tau = PI * 2, Slam = 0.34, Open = 0.52, Scan0 = 0.62, Scan1 = 1.4,
            Cool = 0.42, Done = Scan1 + Cool, Close = 1.9, Snap = 2.16;

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors;
        private readonly int seed;
        private readonly double width;
        private readonly bool full;
        private readonly double[] rings = new double[(int)Ceiling((Close - Slam - 0.08) / 0.17)];
        private int ringCount;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WarpInEffect(timeline).Render;

        private WarpInEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            full = timeline.Quality == PixelFxQuality.Full;
            var settings = timeline.Settings;
            seed = settings.seed;
            width = settings.warpWidth;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = settings.glow;
            for (double birth = Slam + 0.08; birth < Close; birth += 0.17) rings[ringCount++] = birth;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double Lerp(double a, double b, double k) => a + (b - a) * k;

        private static double Smooth(double a, double b, double t)
        {
            double k = Clamp((t - a) / (b - a));
            return k * k * (3 - 2 * k);
        }

        // Four 120 Hz steps per displayed frame. Keep the upstream accumulator at scan boundaries.
        private static readonly double[] Times = FrameTimes();

        private static double[] FrameTimes()
        {
            var times = new double[(int)(Duration * 30) + 1];
            double t = 0;
            for (int i = 1; i < times.Length; i++)
            {
                for (int step = 0; step < 4; step++) t += 1.0 / 120;
                times[i] = t;
            }
            return times;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = Times[Min(Times.Length - 1, (int)Round(seconds * 30))];
            bool changed = RefreshBody();
            if (full)
            {
                if (changed || particleSystem == null) ResetParticles();
                particleSystem.Advance(t);
            }
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawGeometry(t, false);
                if (full) DrawParticles(true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                timeline.HasReplacement = bodyCount > 0 && t < Done;
                if (t < Done) DrawBody(t);
                else if (timeline.ActorMask == null && timeline.PreviewActor)
                {
                    // The library's standalone preview has no renderer to take over after the scan.
                    for (int i = 0; i < bodyCount; i++) painter.Dot(body[i].X, body[i].Y, body[i].Ink);
                }
                DrawScanline(t);
                DrawGeometry(t, true);
                if (t >= Done && t < Done + 0.3) DrawOutline(1 - (t - Done) / 0.3);
                if (t > Slam && t < Slam + 0.16)
                    ExplosionDrawing.Sparkle(painter, 0, -2, 12 * (1 - (t - Slam) / 0.16), colors[6], colors[5], 0.6);
                if (full) DrawParticles(false);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}
