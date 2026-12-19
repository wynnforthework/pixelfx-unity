using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/dissolve-burn.js. Flames, embers and glow adapted
    // from Sprite Fusion fire, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class DissolveBurnEffect : ExplosionParticles
    {
        internal const int Width = 96, Height = 112, OriginX = 48, OriginY = 100;
        internal const float Duration = 3.6f;
        private const double Ignite = 0.15, Burn = 1.9;
        // core/sim.js uses a separate cooling ramp for the airborne fire particles.
        private static readonly uint[] FireRamp =
        {
            White, Hex(0xfff3a6), Hex(0xffe26b), Hex(0xffc23d), Hex(0xff8a2a),
            Hex(0xf2561d), Hex(0xc9281f), Hex(0x8a1f17), Hex(0x4a1712)
        };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors, ash;
        private readonly bool full;
        private Matrix4x4 transform;
        private int version = -1;
        private double flash;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DissolveBurnEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private DissolveBurnEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (colors[6], colors[5], colors[4], colors[3]))
        {
            this.timeline = timeline;
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            ash = Array.ConvertAll(timeline.Settings.stonePalette, c => Hex(PixelFxLibrary.Pack(c)));
        }

        private static double Clamp(double value) => Max(0, Min(1, value));

        private static double Smooth(double from, double to, double value)
        {
            double u = Clamp((value - from) / (to - from));
            return u * u * (3 - 2 * u);
        }

        private double Front => -0.04 + 1.1 * ((1 - Cos(PI * Clamp((time - Ignite) / Burn))) / 2);
        private double Row(double front) => top + (1 - Clamp(front)) * height;

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            var current = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            if (mask != null && (version != mask.Version || !transform.Equals(current)))
            {
                version = mask.Version;
                transform = current;
                if (time > 0) Advance(0);
                else ResetEmission();
            }
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double pool = Smooth(0, Ignite + 0.2, time) * (1 - Smooth(Ignite + Burn * 0.6, Ignite + Burn + 0.4, time));
                if (pool > 0) painter.Glow(0, -1, 30, colors[4], 0.3 * pool);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                // The effect owns the sprite from frame zero, including the smoke-only tail.
                timeline.HasReplacement = count > 0;
                if (count > 0)
                {
                    DrawBody(Front);
                    DrawSeam(Front);
                }
                if (full) DrawParticles(painter, false, inlineFire: FireRamp);
                if (flash > 0)
                {
                    double k = flash / 0.4;
                    painter.Glow(0, -4, 34 * (0.55 + 0.45 * k), colors[4], 0.8 * k * k);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}
