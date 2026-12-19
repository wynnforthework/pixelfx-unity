using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/star-fall.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class StarFallEffect : ArcaneEffect
    {
        internal const int Width = 232, Height = 172, OriginX = 124, OriginY = 150;
        internal const double Period = 2.5;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new StarFallEffect(timeline).Render;

        private StarFallEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
            simulation = new Simulation(seed, colors, full);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            simulation.Advance(seconds);
            double t = simulation.Time;
            var stars = simulation.Stars;
            var hits = simulation.Hits;
            if (pass != PixelFxRenderPass.Front)
            {
                double k = Unit(t / 0.3) * (1 - Unit((t - 1.7) / 0.7));
                if (k > 0)
                    for (int x = -36; x <= 36; x += 36) painter.Glow(x, -1, 40, colors[4], 0.14 * k);
                for (int i = 0; i < simulation.Count; i++) ImpactRing(stars[hits[i]], t, true);
                for (int i = 0; i < simulation.Count; i++)
                {
                    ref var hit = ref stars[hits[i]];
                    double fade = 1 - (t - hit.Hit) / 0.7;
                    if (fade <= 0) continue;
                    painter.Dot(hit.X, hit.Y, fade > 0.6 ? White : colors[6], fade * 1.5);
                    painter.Dot(hit.X - 1, hit.Y, colors[5], fade * 1.2);
                    painter.Dot(hit.X + 1, hit.Y, colors[5], fade * 1.2);
                    painter.Glow(hit.X, hit.Y - 1, 10, colors[5], 0.35 * fade);
                }
            }
            if (pass == PixelFxRenderPass.Back) return;
            foreach (var star in stars)
                if (t >= star.Start && star.Hit == 0) FallingStar(star, t);
            for (int i = 0; i < simulation.Count; i++)
            {
                ref var hit = ref stars[hits[i]];
                ImpactRing(hit, t, false);
                double k = (t - hit.Hit) / 0.22;
                if (k >= 1) continue;
                if (k < 0.35) painter.Circle(hit.X, hit.Y - 2, 5 * (1 - k / 0.35) + 1, White);
                ExplosionDrawing.Flare(painter, hit.X, hit.Y - 2, (hit.Big ? 16 : 12) * Pow(1 - k, 1.5) + 2,
                    1 - k, colors[6], colors[5]);
            }
            simulation.Draw(painter);
        }

        private void FallingStar(in Star star, double t)
        {
            const int segments = 20;
            const double trail = 0.17;
            for (int i = segments; i >= 1; i--)
            {
                double start = t - i * trail / segments;
                if (start < star.Start) continue;
                var a = star.Position(start);
                var b = star.Position(t - (i - 1) * trail / segments);
                double u = (double)i / segments;
                if (u < (star.Big ? 0.55 : 0.35))
                    painter.Line(a.x + 1, a.y, b.x + 1, b.y, u < 0.2 ? colors[6] : colors[5], 1.1 - u * 1.4);
                uint ink = u < 0.15 ? White : u < 0.4 ? colors[6] : u < 0.7 ? colors[5] : colors[4];
                painter.Line(a.x, a.y, b.x, b.y, ink, 1.3 - u);
                if (i % 3 == 0) painter.Glow(a.x, a.y, 7 * (1 - u) + 2, colors[5], 0.3 * (1 - u));
            }
            var (x, y, _) = star.Position(t);
            double pulse = Sin(t * 40 + star.Phase);
            if (star.Big) ExplosionDrawing.Flare(painter, x, y, 7 + 1.5 * pulse, 0.8, colors[6], colors[5]);
            else ExplosionDrawing.Sparkle(painter, x, y, 3.5 + pulse, colors[6], colors[5], 0.6);
            painter.Circle(x, y, star.Big ? 1.6 : 1.1, White);
            painter.Glow(x, y, star.Big ? 18 : 13, colors[5], 0.6);
            painter.Glow(x, y, 5, White, 0.35);
        }

        private void ImpactRing(in Star hit, double t, bool far)
        {
            double k = (t - hit.Hit) / 0.45;
            if (k < 0 || k >= 1) return;
            double radius = 3 + (hit.Big ? 22 : 16) * (1 - Pow(1 - k, 3)), width = Max(1, 2.5 * (1 - k));
            int count = (int)Ceiling(radius * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = (double)i / count * Tau, dx = Cos(angle), dy = Sin(angle);
                if ((dy < 0) != far) continue;
                for (double d = width; d >= 0; d -= 0.5)
                {
                    double u = d / width;
                    uint ink = u < 0.15 ? White : u < 0.4 ? colors[6] : u < 0.7 ? colors[5] : colors[3];
                    painter.Dot(hit.X + dx * (radius - d), hit.Y + dy * (radius - d) * 0.26,
                        ink, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
