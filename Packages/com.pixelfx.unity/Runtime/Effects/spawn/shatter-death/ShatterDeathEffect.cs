using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/shatter-death.js and spawn/_lib.js.
    // Ice shell, cracks and debris adapted from Sprite Fusion ice, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ShatterDeathEffect : ExplosionParticles
    {
        internal const int Width = 172, Height = 96, OriginX = 84, OriginY = 84;
        internal const float Duration = 3.3f;
        private const double Lock = 0.5, Crack = 1.05, Burst = 1.4;

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly bool full;
        private readonly uint[] colors;
        private Matrix4x4 transform;
        private int version = -1;
        private Color32 tint;
        private PixelFxRandom afterLayout;
        private bool locked, cracked, burst;
        private double lockLight, crackLight, flash, afterglow;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ShatterDeathEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private ShatterDeathEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (White, colors[6], colors[5], colors[4]))
        {
            this.timeline = timeline;
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            painter.LightStrength = timeline.Settings.glow;
            afterLayout = random;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double a, double b, double t)
        {
            double k = Clamp((t - a) / (b - a));
            return k * k * (3 - 2 * k);
        }

        private void RefreshBody()
        {
            if (mask == null) return;
            var matrix = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
            Color32 color = actor != null ? actor.color : Color.white;
            if (version == mask.Version && matrix.Equals(transform) && color.r == tint.r &&
                color.g == tint.g && color.b == tint.b && color.a == tint.a) return;
            version = mask.Version;
            transform = matrix;
            tint = color;
            if (time > 0) Advance(0);
            random = new PixelFxRandom(timeline.Settings.seed);
            BuildShell();
            afterLayout = random;
        }

        protected override void ResetEmission()
        {
            // The shell is immutable during playback. Rewind to the draw after its last crack.
            random = afterLayout;
            locked = cracked = burst = false;
            lockLight = crackLight = flash = afterglow = 0;
            shardCount = 0;
            rime.Clear();
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            RefreshBody();
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor();
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                // actorAlpha uses the playback clock, independent of the 120 Hz physics accumulator.
                timeline.HasReplacement = facetCount > 0 && seconds >= Burst;
                if (timeline.ActorMask == null && timeline.PreviewActor && seconds < Burst)
                    DrawPreviewActor();
                if (!burst && facetCount > 0) DrawShell();
                if (burst && time < Burst + 0.08)
                    painter.Circle(HitX, HitY, 10 * (1 - (time - Burst) / 0.08) + 3, White);
                if (burst) DrawPieces();
                if (full)
                {
                    DrawShards();
                    DrawParticles(painter, false);
                }
                Light(-20, 54, colors[4], 0.6, lockLight / 0.3);
                Light(HitY, 24, White, 0.7, crackLight / 0.1);
                Light(HitY, 46, White, 0.75, flash / 0.14);
                Light(HitY, 70, colors[4], 0.6, afterglow / 0.5);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Light(double y, double radius, uint color, double power, double k)
        {
            if (k > 0) painter.Glow(0, y, radius * (0.55 + 0.45 * k), color, power * k * k);
        }

        private void DrawFloor()
        {
            double k = Smooth(0.1, Lock, time) * (1 - Smooth(Burst + 0.6, Burst + 1.6, time));
            double reach = 6 + 12 * Smooth(0, Lock + 0.3, time);
            if (k > 0)
            {
                for (int x = (int)Floor(-reach); x <= Ceiling(reach); x++)
                {
                    double h = PixelFxRandom.At(x, 17), edge = 1 - Abs(x) / (reach + 1);
                    painter.Dot(x, 0, h < 0.3 ? White : colors[6], k * Min(1, edge * 2));
                    if (h < 0.5) painter.Dot(x, 1, colors[5], k * edge);
                    if (h < 0.35 && edge > 0.3) painter.Dot(x, -1, colors[6], k * edge);
                }
                painter.Glow(0, -2, 26, colors[4], 0.25 * k);
            }
            foreach (var mark in rime)
            {
                double alpha = Clamp((time - mark.Time) / 0.08) * (1 - Smooth(2.3, 3.15, time));
                for (int x = (int)Floor(mark.X - mark.Width); x <= mark.X + mark.Width; x++)
                {
                    double h = PixelFxRandom.At(x, 23);
                    if (h < 0.7) painter.Dot(x, 0, h < 0.25 ? White : colors[6], alpha);
                    if (h < 0.3) painter.Dot(x, 1, colors[5], alpha * 0.7);
                }
            }
        }
    }
}
