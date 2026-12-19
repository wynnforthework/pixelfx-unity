using System;
using static System.Math;
using static PixelFx.PixelPainter;
using Beast = PixelFx.SummonRiseBeast;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/summon-rise.js. Rubble, dust, grit, embers and smoke
    // adapted from Sprite Fusion explosion, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class SummonRiseEffect : ExplosionParticles
    {
        internal const int Width = 176, Height = 116, OriginX = 88, OriginY = 94;
        internal const float Duration = 4.6f;
        // The variant palette packs the four upstream ramps in order.
        internal const int Body = 8, Horn = Body + 5, Stone = Horn + 5;
        private const double Ignite = 0.5, Runes = 0.78, Break = 1.05, Eyes = 2.3, Fade = 3.4;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, rubble;
        private readonly uint dust;
        private readonly bool full;
        private readonly PixelFxRandom emissionStart;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SummonRiseEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private SummonRiseEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, timeline.Quality == PixelFxQuality.Full ? 26 : 0,
                (colors[6], colors[5], colors[4], colors[3]))
        {
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            painter.LightStrength = timeline.Settings.glow;
            dust = Mix(colors[Stone + 2], Hex(0x7a6c78), 0.45);
            rubble = new[] { colors[Stone], colors[Stone + 1], Mix(colors[Stone + 2], colors[2], 0.3),
                Mix(colors[Stone + 3], colors[4], 0.3), Mix(colors[Stone + 4], colors[5], 0.35) };
            BuildCracks();
            // Rewinding reuses the same cracks and resumes the random stream immediately after them.
            emissionStart = random;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private double Smooth(double from, double to)
        {
            double k = Clamp((time - from) / (to - from));
            return k * k * (3 - 2 * k);
        }

        private static double Rise(double t)
        {
            if (t < Break) return 0;
            double first = (1 - Pow(1 - Clamp((t - Break) / 0.4), 3)) * 0.56;
            double sag = 0.04 * Sin(PI * Clamp((t - Break - 0.42) / 0.3));
            double k = Clamp((t - Break - 0.62) / 0.45);
            double second = k <= 0 || k >= 1 ? k : 1 + 2.4 * Pow(k - 1, 3) + 1.4 * Pow(k - 1, 2);
            return first - sag + second * 0.44;
        }

        private double Heat() => Smooth(0, Ignite) * (1 - Smooth(Fade, Fade + 0.8))
            * (1 - 0.25 * Smooth(Eyes + 0.2, Eyes + 0.9))
            * (0.85 + 0.15 * FireDrawing.Noise(time * 9, 3) + 0.5 * Exp(-Pow(time - Break, 2) / 0.02)
                + 0.3 * Exp(-Pow(time - Eyes, 2) / 0.01));

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            double heat = Heat();
            if (pass != PixelFxRenderPass.Front && heat > 0.01)
            {
                DrawFloor(heat);
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawBeast(heat);
                if (full)
                {
                    DrawRubble();
                    DrawParticles(painter, false, FireRamp);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawBeast(double heat)
        {
            double rise = Rise(time);
            if (rise <= 0) return;
            double offset = Beast.Size * (1 - rise), top = offset - Beast.Size;
            double k = Min(1, heat), fade = Smooth(Fade + 0.1, Fade + 0.8);
            foreach (var point in Beast.Outline)
                if (point.Y + top < 0 && fade <= point.Fade)
                    painter.Dot(point.X - Beast.Half, point.Y + top, colors[Body]);
            for (int y = 0; y < Beast.Size && y + top < 0; y++)
            {
                double localY = y + top, rim = Exp(localY / 17) * k, plane = Exp(localY / 19) * k;
                for (int x = 0; x < Beast.Size; x++)
                {
                    ref readonly var cell = ref Beast.Cells[y * Beast.Size + x];
                    if (cell.Shade == 0 || fade > cell.Fade) continue;
                    double edge = cell.Rim * rim, light = cell.Down * plane * 0.6;
                    uint c = colors[cell.Shade];
                    if (edge > 0.7) c = colors[5];
                    else if (edge > 0.48) c = colors[4];
                    else if (edge > 0.3 || light > 0.42) c = colors[3];
                    else if (edge > 0.17 || light > 0.26) c = Mix(colors[2], c, 0.3);
                    else if (edge > 0.08 || light > 0.12) c = Mix(c, colors[1], 0.6);
                    painter.Dot(x - Beast.Half, localY, c);
                }
            }
            void Detail((int X, int Y)[] points, uint ink)
            {
                foreach (var point in points)
                    if (point.Y + top < 0 && fade <= Beast.Cells[point.Y * Beast.Size + point.X].Fade)
                        painter.Dot(point.X - Beast.Half, point.Y + top, ink);
            }
            Detail(Beast.Tusks, Mix(colors[Horn + 4], colors[4], 0.35 * k));
            Detail(Beast.Eyes, time > Eyes - 0.05 ? (time < Eyes + 0.1 ? White : colors[6])
                : time > Break + 0.5 ? colors[2] : colors[Body]);
            if (time > Eyes - 0.05) DrawEyes(Beast.EyeY + offset, fade);
            painter.Glow(0, -6, 30, colors[4], 0.25 * heat * rise);
        }

        private void DrawEyes(double y, double fade)
        {
            double k = (1 - Smooth(Fade + 0.6, Fade + 1)) * (0.85 + 0.15 * Sin(time * 13));
            foreach (int x in Beast.Glints)
            {
                painter.Glow(x + 0.5, y, 6, colors[5], 0.5 * k);
                double g = (time - Eyes) / 0.3;
                if (g > 0 && g < 1)
                {
                    double length = 9 * Pow(1 - g, 1.5);
                    painter.Line(x - length, y, x + length, y, colors, static (u, c) =>
                        (Abs(u - 0.5) < 0.18 ? White : c[Abs(u - 0.5) < 0.35 ? 6 : 5], 1.0));
                    if (g < 0.4) painter.Line(x, y - 2 * (1 - g), x, y + 2 * (1 - g), colors[6]);
                }
                else if (fade > 0.6 && k > 0.05) painter.Dot(x, y, colors[6]);
            }
        }
    }
}
