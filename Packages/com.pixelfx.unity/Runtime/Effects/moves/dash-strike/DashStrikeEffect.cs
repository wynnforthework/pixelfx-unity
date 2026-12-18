using System;
using UnityEngine;

namespace PixelFx
{
    // Patch PixelFX 5294518 moves/dash-strike.js. Both cues share the move's foot pivot.
    internal sealed class DashStrikeEffect
    {
        internal const int Width = 372, Height = 156, OriginX = 66, OriginY = 136;
        internal const int CutX = 116, TargetX = 176;
        internal const float Duration = 2.3f;
        // chain.js creates a child at age zero on the first 120 Hz tick at or after its cue.
        private const int CutStep = 20, HitStep = 27; // 0.16 s and 0.22 s
        private readonly PixelPainter canvas = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly SwordSlashEffect slash;
        private readonly CriticalHitEffect critical;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new DashStrikeEffect(timeline).Render;

        private DashStrikeEffect(PixelFxTimeline timeline)
        {
            slash = new SwordSlashEffect(timeline, canvas.Offset(CutX));
            var hit = PixelFxLibrary.Get(PixelFxLibrary.CriticalHit).Defaults();
            hit.seed = unchecked(timeline.Settings.seed + 1);
            hit.glow = timeline.Settings.glow;
            hit.palette = timeline.Settings.impactPalette;
            critical = new CriticalHitEffect(hit, timeline.Quality == PixelFxQuality.Full,
                canvas.Offset(TargetX - 10), height: 28);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double time, double strength)
        {
            int step = (int)Math.Round(time * 120);
            if (step < CutStep || step >= HitStep + CriticalHitEffect.Duration * 120)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }

            canvas.Clear();
            if (step - CutStep < SwordSlashEffect.Duration * 120)
                slash.Draw((step - CutStep) / 120.0);
            if (step >= HitStep)
                critical.Draw((step - HitStep) / 120.0);
            canvas.FadeLightEdges();
            canvas.Composite(pixels, true, false, roundRgb: true);
        }

        // Keep the two foreground cues in source order, above both actors. The sorting
        // reference can change without moving the snapshot of the start of the dash.
        internal static PixelFxActorBinding Foreground(PixelFxActorBinding attacker, PixelFxActorBinding target)
        {
            var a = attacker.SortingRenderer;
            var b = target.SortingRenderer;
            if (a == null && b == null) return default;
            var front = a == null || (b != null && SortKey(b).CompareTo(SortKey(a)) > 0) ? b : a;
            return new PixelFxActorBinding(front, PixelFxLayer.Upper);
        }

        private static (int Layer, int Order) SortKey(Renderer renderer)
        {
            var group = PixelFxActorBinding.SortingGroupFor(renderer.transform);
            int layer = group == null ? renderer.sortingLayerID : group.sortingLayerID;
            return (SortingLayer.GetLayerValueFromID(layer), group == null ? renderer.sortingOrder : group.sortingOrder);
        }
    }
}
