using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/level-up.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class LevelUpEffect : UiEffect
    {
        internal const int Width = 176, Height = 138, OriginX = 88, OriginY = 114;
        internal const double Period = 3.2;
        private const double Release = 0.28, Retract = 1.02, Gone = 1.34;
        private const double Landed = 1.06, Shine = 1.24, Exit = 2.3, Baseline = -54;
        private readonly StatusShape shape;
        private readonly UiWord word;
        private readonly Rise rise;
        private readonly uint[] fill;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new LevelUpEffect(timeline).RenderLayers;

        private LevelUpEffect(PixelFxTimeline timeline) : base(timeline)
        {
            shape = new StatusShape(timeline);
            word = new UiWord(timeline.Settings.text ?? "LEVEL UP!", true);
            fill = new[] { colors[3], colors[4], colors[5], colors[6] };
            for (int i = 0; i < strands.Length; i++) strands[i] = new Strand(i);
            rise = new Rise(this);
        }

        private static double Smooth(double a, double b, double t)
        {
            double u = Segment(t, a, b);
            return u * u * (3 - 2 * u);
        }

        private static double Expo(double t) => t >= 1 ? 1 : 1 - Pow(2, -10 * t);

        protected override void Draw(double seconds) => Paint(seconds, PixelFxRenderPass.Combined);

        private void RenderLayers(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            Paint(seconds, pass);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Paint(double seconds, PixelFxRenderPass pass)
        {
            shape.Refresh();
            rise.Advance(seconds);
            double t = rise.Time;
            if (pass != PixelFxRenderPass.Front)
            {
                Rays(t);
                Bands(t, true);
                Column(t);
                Plate(t);
                rise.Draw(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            shape.DrawTint(painter, 0, 0);
            Bands(t, false);
            Illuminate(t);
            if (t < Release)
            {
                double k = Segment(t, 0.05, Release), beat = 1 + 0.4 * Exp(-Pow(t - Release * 0.6, 2) / 0.001);
                ExplosionDrawing.Sparkle(painter, 0, -2, (1 + 4 * k * k) * beat, colors[6], colors[5], 0.3 + 0.4 * k);
            }
            else if (t < Release + 0.22)
            {
                double k = 1 - (t - Release) / 0.22;
                ExplosionDrawing.Flare(painter, 0, -4, 28 * Pow(k, 1.5), k, colors[6], colors[5]);
                painter.Glow(0, -16, 48, White, 0.3 * k);
            }
            rise.Draw(painter, false);
            Title(t);
            rise.Lights.Draw(painter);
        }

        private void Illuminate(double t)
        {
            if (!shape.HasBody) return;
            double lit = Smooth(Release - 0.02, Release + 0.04, t) * (1 - Smooth(Retract, 2.5, t));
            double flash = t < Release ? 0 : t < Release + 0.06 ? 1 : Exp(-(t - Release - 0.06) / 0.07);
            double threshold = flash > 0.6 ? 0 : flash > 0.3 ? 0.22 : 0.5;
            double strength = 0.1 * Segment(t, 0.05, Release) * (1 - lit) + 0.06 * lit;
            double rim = 0.6 * lit, halo = 0.85 * lit * (1 - Smooth(Retract, Gone + 0.3, t)) + 0.3 * lit;
            for (int j = 0; j < shape.Height; j++)
            for (int i = 0; i < shape.Width; i++)
            {
                if (!shape.Covered(i, j)) continue;
                int x = shape.Left + i, y = shape.Top + j;
                if (flash > 0.12)
                {
                    double luma = shape.Luma(i, j);
                    if (luma >= threshold)
                        painter.Dot(x, y, luma > 0.5 && flash > 0.8 ? White : colors[luma > 0.5 ? 6 : luma > 0.22 ? 5 : 4]);
                }
                if (strength > 0.01) painter.Light(x, y, colors[5], strength * (1.1 - 0.5 * j / shape.Height));
                if (rim <= 0.01 || !shape.Covered(i - 1, j) || !shape.Covered(i + 1, j) || !shape.Covered(i, j - 1)) continue;
                if (shape.Covered(i - 2, j) && shape.Covered(i + 2, j) && shape.Covered(i, j - 2)) continue;
                double f = rim * (0.75 + 0.35 * FireDrawing.Noise(j * 0.6 - t * 8, i * 3));
                if (f > 0.25) painter.Dot(x, y, Mix(shape.ColorAt(i, j), colors[5], Min(0.85, f)));
            }
            if (halo <= 0.02) return;
            for (int j = -1; j <= shape.Height; j++)
            for (int i = -1; i <= shape.Width; i++)
            {
                if (shape.Covered(i, j)) continue;
                if (shape.Covered(i - 1, j) || shape.Covered(i + 1, j) || shape.Covered(i, j - 1) || shape.Covered(i, j + 1))
                    painter.Dot(shape.Left + i, shape.Top + j, colors[5], halo * (0.75 + 0.45 * FireDrawing.Noise(j * 0.45 - t * 7, i * 3)));
            }
        }
    }
}
