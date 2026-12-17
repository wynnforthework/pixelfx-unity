using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/ice-crystal.js. Adapted from Sprite Fusion's pickup gem,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class IceCrystalEffect
    {
        internal const int Width = 96, Height = 100, OriginX = 48, OriginY = 92;
        internal const float Duration = 3;
        // Leave room for the lower tip and the orbit of the rising motes.
        internal const float DefaultHeight = 34, MinHeight = 24, MaxHeight = 48;
        private const double Tau = 2 * PI;
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double height;
        private readonly (double Born, double Life, double Angle, double Speed, double Radius, double Y, double Rise)[] motes;

        private IceCrystalEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            height = settings.height;
            if (timeline.Quality != PixelFxQuality.Full) return;

            // cycle() samples birth and motion from independent seeded streams.
            motes = new (double, double, double, double, double, double, double)[16];
            for (int i = 0; i < motes.Length; i++)
            {
                var timing = new PixelFxRandom(settings.seed, i, 911);
                var motion = new PixelFxRandom(settings.seed, i);
                motes[i] = (timing.Range(0, Duration), timing.Range(1.6, 2.6), motion.Range(0, Tau),
                    motion.Range(1.6, 2.6), motion.Range(14, 22), motion.Range(-14, 12), motion.Range(3, 7));
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new IceCrystalEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new IceCrystalEffect(timeline);
            return (pixels, _, time, _, pass) => effect.Render(pixels, time, pass);
        }

        private void Render(byte[] pixels, double time, PixelFxRenderPass pass)
        {
            time %= Duration;
            double phase = time / Duration, bob = Sin(Tau * phase) * 2.5, y = -height + bob;
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double radius = 11 * (1 - bob / 12);
                for (int x = (int)Floor(-radius); x <= radius; x++)
                {
                    double u = x / radius, f = 1 - u * u;
                    painter.BlendPixel(x + 0.5, 0, colors[0], 0.65 * f);
                    if (Abs(x) < radius * 0.6) painter.BlendPixel(x + 0.5, 1, colors[0], 0.4 * f);
                }
                painter.Glow(0, -1, 24, colors[4], 0.2 + 0.05 * Sin(Tau * phase * 2));
                if (motes != null) DrawMotes(time, y, false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                painter.Glow(0, y, 34, colors[3], 0.26);
                painter.Glow(0, y, 14, colors[5], 0.18 + 0.08 * Sin(Tau * phase * 3));
                DrawCrystal(phase, y);
                if (motes != null) DrawMotes(time, y, true);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawMotes(double time, double centerY, bool front)
        {
            for (int i = 0; i < motes.Length; i++)
            {
                var m = motes[i];
                double age = (time - m.Born + Duration) % Duration;
                if (age >= m.Life) continue;
                double angle = m.Angle + age * m.Speed, depth = Sin(angle);
                if ((depth >= 0) != front) continue;
                double x = Cos(angle) * m.Radius, y = centerY + m.Y - age * m.Rise + depth * m.Radius * 0.3;
                double alpha = Min(1, age / 0.2) * Min(1, (1 - age / m.Life) / 0.25);
                if (!front)
                {
                    painter.Dot(x, y, colors[4], alpha * 0.9);
                    continue;
                }
                bool star = i % 4 == 0;
                painter.Dot(x, y, star ? White : colors[6], alpha);
                if (star)
                {
                    painter.Dot(x + 1, y, colors[5], alpha);
                    painter.Dot(x - 1, y, colors[5], alpha);
                    painter.Dot(x, y + 1, colors[5], alpha);
                    painter.Dot(x, y - 1, colors[5], alpha);
                }
                painter.Glow(x, y, 4, colors[5], 0.3 * alpha);
            }
        }
    }
}
