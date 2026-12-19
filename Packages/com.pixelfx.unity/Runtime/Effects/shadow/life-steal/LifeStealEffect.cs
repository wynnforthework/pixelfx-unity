using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/life-steal.js. See NOTICE.txt.
    internal sealed partial class LifeStealEffect
    {
        internal const int Width = 184, Height = 100, OriginX = 36, OriginY = 92;
        internal const float Duration = 2.2f;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors;
        private readonly bool full;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new LifeStealEffect(timeline, Array.ConvertAll(timeline.Settings.palette,
                c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private LifeStealEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (White, palette[7], palette[6], palette[5]))
        {
            this.timeline = timeline;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            colors = palette;
            ResetEmission();
        }

        private double Fade(double start, double end)
        {
            double u = Max(0, Min(1, (time - start) / (end - start)));
            return 1 - u * u * (3 - 2 * u);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double wound = Fade(0.1, 0.9);
                if (wound > 0)
                {
                    painter.Disc(TargetX, TargetY, 6 + time * 10, colors[2], 0.5 * wound);
                    painter.Glow(TargetX, TargetY, 30, colors[4], 0.35 * wound);
                }
                foreach (var stain in stains)
                    if (time - stain.Time < 0.8) painter.Dot(stain.X, -0.5, colors[3], 1 - (time - stain.Time) / 0.8);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawCaster();
                DrawImpact();
                foreach (var orb in orbs) DrawOrb(orb);
                if (full) DrawParticles(painter);
                if (hit)
                {
                    Flash(TargetX, TargetY, 54, colors[5], 1, time, 0.35);
                    Flash(TargetX, TargetY, 18, White, 1, time, 0.08);
                }
                foreach (var orb in orbs)
                    if (orb.Arrived > 0) Flash(HeartX, HeartY, 30, colors[5], 0.8, time - orb.Arrived + Step, 0.25);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Flash(double x, double y, double radius, uint color, double power, double age, double life)
        {
            if (age >= life) return;
            double q = (life - age) / life;
            painter.Glow(x, y, radius * (0.6 + 0.4 * q), color, power * q * q);
        }

        private void DrawCaster()
        {
            bool dummy = timeline.ActorMask == null && timeline.PreviewActor;
            double k = Min(1, flush) * Fade(1.5, 2.05);
            if (mask == null || (!dummy && k <= 0.03)) return;
            var transform = dummy ? Matrix4x4.identity : timeline.ActorToSurface;
            if (!mask.TryProject(transform, out var projection)) return;
            var bounds = projection.Bounds();
            int left = Max(-OriginX, bounds.xMin - 1), right = Min(Width - OriginX - 1, bounds.xMax);
            int top = Max(-OriginY, bounds.yMin - 1), bottom = Min(Height - OriginY - 1, bounds.yMax);
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                var c = projection.Sample(x + 0.5, y + 0.5);
                if (c.a != 0)
                {
                    if (dummy) painter.Dot(x, y, Rgb(c.r, c.g, c.b));
                    if (k <= 0.03) continue;
                    double luma = (0.299 * c.r + 0.587 * c.g + 0.114 * c.b) / 255;
                    int index = luma > 0.6 ? 6 : luma > 0.4 ? 5 : luma > 0.2 ? 4 : 3;
                    painter.BlendPixel(x, y, colors[index], 0.45 * k);
                }
                else if (k > 0.12 && projection.IsOuterEdge(x + 0.5, y + 0.5))
                    painter.Dot(x, y, colors[k > 0.6 ? 6 : k > 0.3 ? 5 : 3]);
            }
            if (k > 0.03) painter.Glow(HeartX, HeartY, 28, colors[5], 0.45 * k);
        }

        private void DrawImpact()
        {
            if (time < 0.12)
                ExplosionDrawing.Sparkle(painter, TargetX, TargetY, 10 * (1 - time / 0.12), colors[7], colors[5], 0.6);
            double u = time / 0.28;
            if (u < 1)
            {
                double r = 4 + 16 * (1 - Pow(1 - u, 3)), inner = r - Max(1, 2 * (1 - u));
                painter.Shade(TargetX - r, TargetY - r, TargetX + r, TargetY + r, (inner, r, ink: colors[u < 0.4 ? 7 : 5]),
                    static (x, y, s) =>
                    {
                        double dx = x - TargetX, dy = y - TargetY, d2 = dx * dx + dy * dy;
                        return d2 < s.r * s.r && d2 >= s.inner * s.inner ? (s.ink, 1.0) : default;
                    });
            }
            foreach (var d in drops)
            {
                if (d.Large) painter.Dot(d.X, d.Y + (d.Vy < 0 ? 1 : 0), colors[3]);
                painter.Dot(d.X, d.Y - (d.Large && d.Vy >= 0 ? 1 : 0), colors[6]);
            }
        }

        private void DrawOrb(Orb orb)
        {
            int count = orb.Count;
            if (orb.Arrived > 0) count = (int)Floor(count * (1 - (time - orb.Arrived) / SwallowTime));
            for (int i = count - 1; i >= 1; i--)
            {
                double u = i / 25.0;
                var a = orb.Trail[i];
                var b = orb.Trail[i - 1];
                painter.Line(a.X, a.Y, b.X, b.Y, colors[u < 0.15 ? 7 : u < 0.35 ? 6 : u < 0.6 ? 5 : u < 0.8 ? 4 : 2]);
                if (i < 7)
                {
                    double radius = (orb.Size + 0.4) * (1 - i / 7.0);
                    uint ink = colors[u < 0.12 ? 6 : 5];
                    if (radius < 0.5) painter.BlendPixel((int)Floor(a.X), (int)Floor(a.Y), ink, 0.8);
                    else painter.Disc(a.X, a.Y, radius, ink, 0.8);
                }
                if (i % 6 == 3) painter.Glow(a.X, a.Y, 6, colors[5], 0.2 * (1 - u));
            }
            if (orb.Arrived > 0) return;
            double pulse = time < orb.Home ? 0.8 + 0.2 * Sin(time * 30 + orb.Size * 9) : 1;
            painter.Circle(orb.X, orb.Y, orb.Size + 0.9, colors[4]);
            painter.Circle(orb.X, orb.Y, orb.Size * pulse, colors[6]);
            painter.Dot(orb.X - 0.5, orb.Y - 0.5, White);
            painter.Glow(orb.X, orb.Y, 9, colors[5], 0.5);
        }
    }
}
