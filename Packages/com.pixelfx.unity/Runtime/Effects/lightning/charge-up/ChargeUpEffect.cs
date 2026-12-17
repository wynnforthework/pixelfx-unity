using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/charge-up.js. Charge and release adapted
    // from Sprite Fusion energy, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ChargeUpEffect : ExplosionParticles
    {
        internal const int Width = 272, Height = 184, OriginX = 124, OriginY = 148;
        internal const float DefaultCharge = 1.6f, MinCharge = 0.1f, MaxCharge = 4f;
        internal const float ReleaseDuration = 1.1f, Duration = DefaultCharge + ReleaseDuration;
        private const double X = 15, Y = -21;
        private static readonly double[] Strike = { 1, 0.7, 0.95, 0.5, 0.8, 0.35 };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly LightningBolt bolt;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly double release;

        private ChargeUpEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            this.timeline = timeline;
            var settings = timeline.Settings;
            // Recover the authored decimal value before comparing with the 120 Hz clock.
            release = Math.Round(settings.castDuration, 6);
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ChargeUpEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double level = Min(1, time / release);
            if (pass != PixelFxRenderPass.Front)
            {
                if (time < release) painter.Glow(X * 0.5, -3, 40, colors[3], 0.3 * level * level);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                int frame = (int)Floor(time * 30 + 1e-4);
                if (time < release) DrawCharge(frame, level);
                else DrawRelease(frame, time - release);
                if (full) DrawParticles(painter, false);
                DrawLight(110, colors[4], 0.8, blueLife / 0.5);
                DrawLight(28, White, 0.6, whiteLife / 0.08);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawLight(double radius, uint color, double strength, double life)
        {
            if (life > 0) painter.Glow(X, Y, radius * (0.55 + 0.45 * life), color, strength * life * life);
        }

        private void DrawCharge(int frame, double level)
        {
            double energy = level * level;
            double jitter = level > 0.85 ? (frame % 2 == 0 ? -1 : 1) * ((level - 0.85) / 0.15) : 0;
            double x = X + jitter;
            if (energy > 0.08 && timeline.ActorMask != null
                && timeline.ActorMask.TryProject(timeline.ActorToSurface, out var projection))
            {
                double reach = 6 + 10 * level, bright = 4 + 6 * level;
                painter.Shade(x - reach, Y - reach, x + reach, Y + reach,
                    (projection, x, reach, bright, energy, colors), static (px, py, s) =>
                    {
                        double dx = px - s.x, dy = py - Y, d2 = dx * dx + dy * dy;
                        if (d2 >= s.reach * s.reach || !s.projection.IsInnerEdge(px, py)) return default;
                        return (s.colors[s.energy > 0.4 && d2 < s.bright * s.bright ? 6 : 4], 1.0);
                    });
            }
            foreach (double beat in beats)
            {
                double q = (time - beat) / 0.22;
                Ring(x, 4 + 20 * (1 - q * q) * (0.5 + level), 1, q > 0.6 ? colors[6] : colors[4], 0.4 + 0.6 * q);
            }
            foreach (var arc in arcs)
            {
                var r = new PixelFxRandom(arc.Seed, frame);
                bolt.Zigzag(ref r, arc.X, arc.Y, x, Y, 0.35, 0.4);
                bolt.Crackle(0.85, 0.4);
            }

            double pulse = 0.5 + 0.5 * Sin(phase * Tau);
            double radius = 1.2 + 6.5 * energy + pulse * (0.5 + 1.2 * level);
            painter.Circle(x, Y, radius + 1.3, colors[2]);
            painter.Circle(x, Y, radius, colors[4]);
            painter.Circle(x - radius * 0.12, Y - radius * 0.12, radius * 0.7, colors[5]);
            painter.Circle(x, Y, radius * 0.38, White);
            if (radius > 3)
            {
                for (int i = 0; i < 2; i++)
                for (double a = 0; a < 1.3; a += 0.12)
                {
                    double angle = time * 10 + i * PI + a, d = radius * (0.62 + 0.1 * Sin(a * 3));
                    painter.Dot(x + Cos(angle) * d, Y + Sin(angle) * d, a < 0.5 ? White : colors[6]);
                }
            }
            if (level > 0.35)
            {
                var r = new PixelFxRandom(timeline.Settings.seed, 5, frame);
                double angle = r.Range(0, Tau), end = radius + r.Range(3, 6) * (0.5 + level);
                bolt.Zigzag(ref r, x + Cos(angle) * radius, Y + Sin(angle) * radius,
                    x + Cos(angle) * end, Y + Sin(angle) * end, 0.4, 0.3);
                bolt.Crackle(0.7, 0.3);
            }
            painter.Glow(x, Y, 12 + 30 * level, colors[4], 0.35 + 0.45 * level);
            painter.Glow(x, Y, 6 + 6 * level, colors[6], 0.25 + 0.3 * level);
        }

        private void DrawRelease(int frame, double age)
        {
            if (age < 0.07 && timeline.ActorMask != null
                && timeline.ActorMask.TryProject(timeline.ActorToSurface, out var projection))
            {
                painter.Shade(-OriginX, -OriginY, Width - OriginX, Height - OriginY,
                    (projection, color: age < 0.035 ? White : colors[6]), static (x, y, s) =>
                        s.projection.Sample(x, y).a == 0 ? default : (s.color, 1.0));
            }
            if (age < 0.22)
            {
                double q = age / 0.22;
                ExplosionDrawing.Flare(painter, colors, Y, 46, 1 - q, X);
                if (q < 0.3) painter.Circle(X, Y, 12 * (1 - q * 2.5) + 1.5, White);
            }
            for (int i = 0; i < bolts.Length; i++)
            {
                var b = bolts[i];
                int index = (int)Floor((time - b.Start) * 30 + 1e-4);
                if (time < b.Start || index >= Strike.Length) continue;
                var r = new PixelFxRandom(timeline.Settings.seed, 3, i, index >> 1);
                bolt.Zigzag(ref r, X, Y, b.X, b.Y, 0.25, 0.75);
                bolt.Stroke(Strike[index], index == 0 ? 0.95 : 0.75, index == 0);
                if (b.Y > -1) painter.Glow(b.X, -3, 18, colors[5], 0.5 * Strike[index]);
            }
            if (age < 0.45)
            {
                double q = age / 0.45;
                double outer = 8 + 80 * (1 - Pow(1 - q, 3));
                double echo = 6 + 56 * (1 - Pow(1 - Min(1, q * 1.3), 3));
                Ring(X, outer, Max(1, 3 * (1 - q)), q < 0.25 ? White : colors[5], 1.1 - q, true);
                Ring(X, echo, 1, colors[4], 0.8 - q, true);
                painter.Glow(X, Y - 6, Min(outer * 0.9, 46), colors[3], 0.42 * (1 - q) * (1 - q));
            }
            if (age > 0.15 && age < 0.5)
            {
                var r = new PixelFxRandom(timeline.Settings.seed, 8, frame);
                double a = r.Range(0, Tau), length = r.Range(5, 10);
                bolt.Zigzag(ref r, X, Y, X + Cos(a) * length, Y + Sin(a) * length, 0.45, 0.3);
                bolt.Crackle(0.8 * (1 - (age - 0.15) / 0.35) + 0.15, 0.3);
            }
        }

        private void Ring(double x, double radius, double width, uint ink, double alpha, bool clipGround = false)
        {
            if (alpha <= 0) return;
            double inner = Max(0, radius - width);
            painter.Shade(x - radius, Y - radius, x + radius, Y + radius,
                (x, radius, inner, ink, alpha, clipGround), static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - Y, d2 = dx * dx + dy * dy;
                    if (d2 > s.radius * s.radius || d2 < s.inner * s.inner) return default;
                    // Clip the whole radial stroke where its outer edge meets the ground.
                    if (s.clipGround && Y + dy / Sqrt(d2) * s.radius > -1) return default;
                    return (s.ink, s.alpha);
                });
        }
    }
}
