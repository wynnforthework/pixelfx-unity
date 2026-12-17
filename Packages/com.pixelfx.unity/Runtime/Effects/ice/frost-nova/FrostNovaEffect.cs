using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/frost-nova.js. See NOTICE.txt.
    internal sealed partial class FrostNovaEffect : ExplosionParticles
    {
        internal const int Width = 288, Height = 192, OriginX = 144, OriginY = 150;
        internal const float Duration = 3.4f;
        internal const float MinReach = 48, MaxReach = 120, DefaultReach = 104;
        private const double Charge = 0.42, Spread = 0.62, Hold = 1.95, Melt = 0.7, CoreY = -24;

        private readonly PixelPainter painter;
        private readonly uint[] colors, dim;
        private readonly double reach;
        private readonly List<Fragment> fragments;
        private double flashLife, blueLife;
        private bool released;

        private FrostNovaEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[7], palette[6], palette[5], palette[4]))
        {
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = palette;
            dim = new uint[palette.Length];
            for (int i = 0; i < dim.Length; i++) dim[i] = colors[Max(0, i - 1)];
            reach = timeline.Settings.reach;
            if (timeline.Quality == PixelFxQuality.Full) fragments = new List<Fragment>(128);
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new FrostNovaEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private static double Clamp(double x) => Min(1, Max(0, x));

        private static double Smooth(double start, double end, double t)
        {
            double k = Clamp((t - start) / (end - start));
            return k * k * (3 - 2 * k);
        }

        private double Front => reach * (1 - Pow(1 - Clamp((time - Charge) / Spread), 3));
        private double Sink => Smooth(Hold, Hold + Melt, time);

        protected override void ResetEmission()
        {
            released = false;
            flashLife = blueLife = 0;
            fragments?.Clear();
            LayoutCrystals();
        }

        protected override void Emit()
        {
            if (!released && time >= Charge)
            {
                released = true;
                blueLife = 0.55;
                flashLife = 0.12;
                if (fragments != null) Burst();
            }
            if (fragments != null) EmitParticles();
        }

        protected override void AfterParticles()
        {
            if (fragments != null) AdvanceFragments();
            if (flashLife > 0) flashLife -= Step;
            if (blueLife > 0) blueLife -= Step;
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double front = Front;
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFrost(front);
                DrawWave(front, true);
                DrawCrystals(true);
                if (fragments != null) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawWave(front, false);
                DrawCrystals(false);
                DrawCore();
                if (time > Charge)
                {
                    double k = (1 - Smooth(Hold, Hold + Melt + 0.3, time)) * (0.85 + 0.15 * Sin(time * 2.4));
                    for (int i = -3; i <= 3; i++)
                        painter.Glow(i / 3.5 * front, -4, 26, colors[4], 0.16 * k);
                }
                if (fragments != null)
                {
                    DrawFragments();
                    DrawParticles(painter, false);
                }
                if (blueLife > 0) DrawLight(84, colors[4], 0.8, blueLife / 0.55);
                if (flashLife > 0) DrawLight(45, White, 0.7, flashLife / 0.12);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawLight(double radius, uint ink, double strength, double k) =>
            painter.Glow(0, CoreY, radius * (0.55 + 0.45 * k), ink, strength * k * k);

        private void DrawCore()
        {
            if (time >= Charge)
            {
                double fade = 1 - (time - Charge) / 0.22;
                if (fade <= 0) return;
                ExplosionDrawing.Flare(painter, 0, CoreY, 36 * Pow(fade, 1.5), fade, colors[6], colors[5]);
                painter.Glow(0, CoreY, 46, White, 0.6 * fade);
                return;
            }

            double k = time / Charge;
            double beat = 1 + 0.25 * Exp(-Pow(time - Charge * 0.55, 2) / 0.002)
                + 0.3 * Exp(-Pow(time - Charge * 0.85, 2) / 0.002);
            double length = (2 + 5.5 * k * k) * beat;
            for (int i = 0; i < 6; i++)
            {
                double angle = time * 4 + i * Tau / 6, x = Cos(angle), y = Sin(angle);
                for (double d = 0; d <= length; d += 0.5)
                    painter.Dot(x * d, CoreY + y * d, d < length * 0.4 ? White : colors[6], k + 0.2);
                if (length <= 3) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    double dx = Cos(angle + side * 0.9), dy = Sin(angle + side * 0.9);
                    for (double d = 0; d <= length * 0.35; d += 0.5)
                        painter.Dot(x * length * 0.6 + dx * d, CoreY + y * length * 0.6 + dy * d, colors[5], k);
                }
            }
            painter.Dot(0, CoreY, White);
            painter.Glow(0, CoreY, 10 + length * 3, colors[5], 0.35 + 0.5 * k);
        }

        private void DrawWave(double front, bool back)
        {
            double u = (time - Charge) / (Spread + 0.15);
            if (u < 0 || u >= 1) return;
            double radius = front + 2, width = Max(2, 10 * Pow(1 - u, 0.7)), alpha = Min(1, (1 - u) / 0.25);
            uint crest = time - Charge < 0.1 ? White : colors[7];
            int count = (int)Ceiling(radius * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, x = Cos(angle), y = Sin(angle);
                if ((y < 0) != back) continue;
                for (double d = width; d >= 0; d -= 0.5)
                {
                    double v = d / width, r = radius - d;
                    uint ink = v < 0.15 ? crest : v < 0.4 ? colors[6] : v < 0.7 ? colors[5] : colors[4];
                    painter.Dot(x * r, y * r * 0.16, ink, alpha * (v < 0.4 ? 1.2 : 1.15 - v));
                }
            }
            if (back) return;
            painter.Glow(-radius, -2, 22, colors[5], 0.55 * (1 - u));
            painter.Glow(radius, -2, 22, colors[5], 0.55 * (1 - u));
        }

        private void DrawFrost(double front)
        {
            double alpha = 1 - Smooth(Hold + 0.2, Hold + Melt + 0.6, time);
            if (alpha <= 0 || time <= Charge) return;
            int extent = (int)Ceiling(Max(12, front + 1));
            for (int x = -extent; x <= extent; x++)
            {
                double distance = Abs(x + 0.5), q = distance / reach, k = Clamp((alpha * 1.15 - q) / 0.15);
                if (k <= 0) continue;
                double noise = PixelFxRandom.At(x, 17);
                bool fresh = distance > front - 3;
                int tuft = noise < 0.45 ? Round((1 + PixelFxRandom.At(x, 5) * 3) * (1 - q * 0.6)) : 0;
                painter.Dot(x, 0, fresh || noise < 0.25 ? White : colors[6], k);
                for (int j = 1; j <= tuft; j++) painter.Dot(x, -j, j == tuft ? White : colors[5], k);
                if (tuft > 1 && PixelFxRandom.At(x, 9) < 0.5)
                    painter.Dot(x + (PixelFxRandom.At(x, 3) < 0.5 ? -1 : 1), 1 - tuft, colors[6], k);
                double depth = (4 + PixelFxRandom.At(x, 11) * 4) * (1 - q * 0.5);
                for (int j = 1; j <= depth; j++)
                {
                    double v = j / depth;
                    uint ink = PixelFxRandom.At(x * 31 + j, 7) < 0.06 ? White : colors[v < 0.25 ? 6 : v < 0.55 ? 5 : 4];
                    painter.Dot(x, j, ink, k * (1.1 - v) * (fresh ? 1.3 : 1));
                }
            }
        }
    }
}
