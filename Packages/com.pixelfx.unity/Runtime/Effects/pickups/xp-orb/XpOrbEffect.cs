using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/xp-orb.js and pickups/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class XpOrbEffect : PixelFxSampledEffect
    {
        internal const int Width = 72, Height = 56, OriginX = 36, OriginY = 48;
        internal const double Period = 1.8;
        private const int Samples = 60;
        private const double TrailSeconds = 0.48;
        private readonly (double x, double y)[] trail = new (double, double)[Samples];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new XpOrbEffect(timeline).Render;

        private XpOrbEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static (double x, double y) Position(double t)
        {
            double angle = t / Period * Tau, sine = Sin(angle);
            return (16 * sine, -20 + 9 * sine * Cos(angle) - 1.2 * Cos(angle * 2));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            var orb = Position(t);
            if (pass != PixelFxRenderPass.Front)
            {
                PickupDrawing.Shadow(painter, orb.x, 3.5, 0.55);
                PickupDrawing.Pool(painter, orb.x, 0.5, 14, 3, colors[5], 0.3);
                if (full) Flecks(t);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Tail(t);
            int x = RoundPixel(orb.x), y = RoundPixel(orb.y);
            painter.Circle(x, y, 4.4, Hex(0x0a1406));
            painter.Shade(x - 3.6, y - 3.6, x + 3.6, y + 3.6, (x, y, colors), static (px, py, s) =>
            {
                double dx = px - s.x, dy = py - s.y, d2 = dx * dx + dy * dy;
                if (d2 > 3.6 * 3.6) return default;
                double d = Sqrt(d2) / 3.6, light = Cos(Atan2(dy, dx) + 2.4);
                uint ink = d > 0.72 ? s.colors[light > 0.3 ? 5 : 3] : d > 0.4 ? s.colors[light > -0.2 ? 6 : 5] : White;
                return (ink, 1.0);
            });
            painter.Dot(x - 2, y - 2, White);
            painter.Dot(x - 1, y - 2, colors[7]);
            double beat = 0.5 + 0.5 * Sin(t / Period * Tau * 3);
            painter.Glow(orb.x, orb.y, 16 + 3 * beat, colors[5], 0.36 + 0.14 * beat);
            double g = t / Period * 3 % 1;
            if (g < 0.12) PickupDrawing.Glint(painter, x - 2, y - 2, 2.4 * Sin(g / 0.12 * PI), White, 0.4);
        }

        private void Tail(double t)
        {
            // Sample into the previous lap as needed, including when seeking to frame zero.
            for (int i = Samples; i >= 1; i--)
            {
                double u = i / (double)Samples, r = 3.1 * Pow(1 - u, 1.1);
                var point = trail[i - 1] = Position(t - u * TrailSeconds);
                uint ink = colors[u < 0.25 ? 5 : u < 0.55 ? 4 : 3];
                if (r > 0.6) painter.Circle(point.x, point.y, r, ink, u < 0.7 ? 1 : (1 - u) * 3.3);
                else painter.Dot(point.x, point.y, ink, (1 - u) * 3);
                if (i % 6 == 0) painter.Glow(point.x, point.y, 7 * (1 - u) + 2, colors[5], 0.24 * (1 - u));
            }
            for (int i = Samples * 3 / 5; i >= 1; i--)
            {
                double u = i / (double)Samples;
                var point = trail[i - 1];
                painter.Dot(point.x, point.y, u < 0.2 ? White : colors[6], (0.6 - u) * 4);
            }
        }

        private void Flecks(double t)
        {
            for (int i = 0; i < 16; i++)
            {
                var timing = new PixelFxRandom(seed, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(0.35, 0.7);
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                var start = Position(t - age);
                double k = 1 - age / life, twinkle = Sin(age * rng.Range(20, 30) + rng.Range(0, Tau));
                double x = start.x + rng.Range(-2, 2) + age * rng.Range(-6, 6);
                double y = start.y + rng.Range(-2, 2) + age * rng.Range(4, 10);
                if (twinkle * k > -0.2) painter.Dot(x, y, twinkle > 0.6 && k > 0.5 ? White : colors[k > 0.5 ? 6 : 5]);
                painter.Glow(x + 0.5, y + 0.5, 3, colors[5], 0.3 * k);
            }
        }
    }
}
