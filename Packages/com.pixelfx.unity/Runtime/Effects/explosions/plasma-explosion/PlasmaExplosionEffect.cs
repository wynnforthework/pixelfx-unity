using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/plasma-explosion.js. Energy release and arcs adapted
    // from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class PlasmaExplosionEffect : ExplosionParticles
    {
        internal const int Width = 224, Height = 200, OriginX = 112, OriginY = 100;
        internal const float Duration = 1.7f;
        private const double Ball = 0.55;
        private static readonly uint Violet = Hex(0x4a1a8c), Purple = Hex(0x8a3ce0),
            Lilac = Hex(0xc48cff), Pale = Hex(0xf0d8ff);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly int effectSeed;
        private readonly bool full;
        private double blueLife, whiteLife, purpleLife;

        private PlasmaExplosionEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, default)
        {
            var settings = timeline.Settings;
            effectSeed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new PlasmaExplosionEffect(timeline);
            return (pixels, _, sample, _) => effect.Render(pixels, sample, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new PlasmaExplosionEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            blueLife = 0.6;
            whiteLife = 0.1;
            purpleLife = 1.1;
            if (!full) return;
            for (int i = 0; i < 46; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(140, 360), life = random.Range(0.2, 0.42);
                int index = (int)random.Range(0, 4);
                Spawn(Kind.Mote, Cos(a) * 4, Sin(a) * 4, Cos(a) * speed, Sin(a) * speed,
                    life, index == 3 ? Lilac : colors[6 - index], random.Range(0.7, 1.1));
            }
            for (int i = 0; i < 26; i++)
            {
                double a = random.Range(0, Tau), speed = random.Range(40, 140), life = random.Range(0.8, 1.5);
                int index = (int)random.Range(0, 3);
                Spawn(Kind.Flake, Cos(a) * 10, Sin(a) * 10, Cos(a) * speed, Sin(a) * speed,
                    life, index == 0 ? colors[5] : index == 1 ? Lilac : Pale, random.Range(0.6, 1.6));
            }
        }

        protected override void Emit()
        {
            blueLife -= Step;
            whiteLife -= Step;
            purpleLife -= Step;
            if (!full || time <= 0.12 || time >= 0.9 || !Chance(30 * Step)) return;
            double a = random.Range(0, Tau), radius = ShellRadius();
            Spawn(Kind.Star, Cos(a) * radius, Sin(a) * radius,
                Cos(a) * random.Range(10, 40), Sin(a) * random.Range(10, 40), random.Range(0.3, 0.6),
                Chance(0.5) ? colors[5] : Pale, random.Range(0.5, 1.8));
        }

        protected override void AfterParticles()
        {
            if (full) Cull(-OriginX + 3, -OriginY + 3, Width - OriginX - 3, Height - OriginY - 3);
        }

        private static double OutCubic(double u) => 1 - Pow(1 - u, 3);
        private double ShellRadius() => 5 + 30 * OutCubic(Min(1, time / Ball));

        private static double Smooth(double from, double to, double value)
        {
            double u = Max(0, Min(1, (value - from) / (to - from)));
            return u * u * (3 - 2 * u);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front) DrawTiltedRing(true);
            if (pass != PixelFxRenderPass.Back)
            {
                if (time < Ball) DrawShell();
                DrawRelease();
                DrawArcs();
                DrawTiltedRing(false);
                if (full) DrawParticles(painter);
                LightPulse(blueLife / 0.6, 96, colors[4], 1);
                LightPulse(whiteLife / 0.1, 40, White, 0.9);
                LightPulse(purpleLife / 1.1, 70, Purple, 0.5);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void LightPulse(double k, double radius, uint ink, double power)
        {
            if (k > 0) painter.Glow(0, 0, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private void DrawShell()
        {
            double u = time / Ball, r = ShellRadius(), hollow = Smooth(0.35, 1, u);
            double boil = Floor(time * 20), extent = r + 3;
            painter.Shade(-extent, -extent, extent, extent, (fx: this, r, hollow, boil, u), static (x, y, s) =>
            {
                double d = Sqrt(x * x + y * y), a = Atan2(y, x);
                double edge = s.r * (1 + 0.1 * FireDrawing.Noise(a * 3 + s.boil * 0.7, 3));
                if (d > edge) return default;
                double v = d / edge;
                if (v < s.hollow * 0.92) return default;
                double n = FireDrawing.Noise(a * 4 + d * 0.25 + s.boil * 0.5, 5), w = v + n * 0.14;
                bool filament = Abs(Sin(a * 5 + d * 0.32 - s.fx.time * 14 + n * 2.5)) < 0.1;
                var c = s.fx.colors;
                uint ink;
                if (v > 0.9) ink = Purple;
                else if (filament && v > 0.3) ink = s.u < 0.5 ? White : c[5];
                else ink = w < 0.32 - s.u * 0.25 ? White : w < 0.52 ? c[5] : w < 0.72 ? c[4]
                    : w < 0.86 ? (s.u < 0.5 ? c[3] : Lilac) : Purple;
                s.fx.painter.Light(x, y, ink, 0.25 * (1 - s.u));
                return (ink, 1);
            });
            painter.Glow(0, 0, r * 1.6 + 6, colors[4], 0.6 * (1 - u));
        }

        private void DrawRelease()
        {
            if (time < 0.07) painter.Circle(0, 0, 9 - time * 60, White);
            if (time < 0.25)
            {
                double k = 1 - time / 0.25;
                ExplosionDrawing.Flare(painter, 0, 0, 52 * Pow(k, 1.3), k, colors[5], colors[4]);
            }
            double fast = time / 0.42, slow = (time - 0.06) / 0.6;
            if (fast < 1)
            {
                double radius = 8 + 84 * OutCubic(fast);
                ExplosionDrawing.Ring(painter, radius, Max(1, 3 * (1 - fast)), fast < 0.25 ? White : colors[5], 1.15 - fast);
                painter.GlowRing(0, 0, radius, 5, colors[4], 0.35 * (1 - fast));
            }
            if (slow > 0 && slow < 1)
                ExplosionDrawing.Ring(painter, 6 + 60 * OutCubic(slow), Max(1, 2 * (1 - slow)), Lilac, 1.1 - slow);
        }

        private void DrawTiltedRing(bool back)
        {
            double u = (time - 0.03) / 0.5;
            if (u <= 0 || u >= 1) return;
            double r = 12 + 86 * OutCubic(u), width = Max(1, 4 * (1 - u));
            int count = (int)Ceiling(r * Tau * 1.2);
            for (int j = 0; j < count; j++)
            {
                double angle = (double)j / count * Tau, sy = Sin(angle);
                if ((sy < 0) != back) continue;
                double cx = Cos(angle);
                for (double offset = width; offset >= 0; offset -= 0.5)
                {
                    double t = offset / width;
                    uint ink = t < 0.15 ? (u < 0.15 ? White : colors[5]) : t < 0.4 ? colors[4] : t < 0.7 ? Purple : Violet;
                    painter.Dot(cx * (r - offset), 4 + sy * (r - offset) * 0.28, ink,
                        (1.15 - u) * (t < 0.4 ? 1.2 : 1.15 - t));
                }
            }
        }
    }
}
