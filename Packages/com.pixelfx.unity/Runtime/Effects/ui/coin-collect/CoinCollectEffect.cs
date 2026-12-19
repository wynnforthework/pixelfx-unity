using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/coin-collect.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CoinCollectEffect : UiEffect
    {
        internal const int Width = 176, Height = 116, OriginX = 60, OriginY = 102;
        internal const double Period = 2.45;
        private const double Pop = 0.3;
        private const int CoinY = -16, IconX = 62, IconY = -77;
        internal const int MaxCoins = 12;
        private readonly Fountain fountain;
        private readonly UiWord[] totals;
        private readonly uint[] fill;
        private static readonly (uint Outline, uint Rim, uint Top, uint Body, uint Low) Plate =
            (Hex(0x0d0a14), Hex(0x4a4060), Hex(0x2a2338), Hex(0x1e1929), Hex(0x141019));
        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CoinCollectEffect(timeline).RenderLayers;

        private CoinCollectEffect(PixelFxTimeline timeline) : base(timeline)
        {
            var settings = timeline.Settings;
            fountain = new Fountain(seed, settings.collectCount, colors, full);
            totals = new UiWord[settings.collectCount + 1];
            for (int i = 0; i < totals.Length; i++)
                totals[i] = new UiWord("x" + ((long)settings.startCount + i).ToString(System.Globalization.CultureInfo.InvariantCulture), true);
            fill = new[] { colors[4], colors[5], colors[6], colors[7] };
        }

        private static double Ease(double u) => 1 - Pow(1 - u, 3);

        protected override void Draw(double seconds)
        {
            fountain.Advance(seconds);
            FloorRing(true);
            Foreground();
        }

        private void RenderLayers(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Combined)
            {
                Render(pixels, stage, seconds, strength, pass);
                return;
            }
            painter.Clear();
            fountain.Advance(seconds);
            if (pass == PixelFxRenderPass.Back) FloorRing(true);
            else Foreground();
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void FloorRing(bool back)
        {
            double k = (fountain.Time - Pop) / 0.45;
            if (k > 0 && k < 1)
            {
                double r = 4 + 34 * Ease(k), thickness = Max(1, 3 * (1 - k));
                int steps = (int)Ceiling(r * (2 * PI) * 1.2);
                for (int j = 0; j < steps; j++)
                {
                    double angle = j / (double)steps * (2 * PI), ca = Cos(angle), sa = Sin(angle);
                    if ((sa < 0) != back) continue;
                    for (double d = thickness; d >= 0; d -= 0.5)
                    {
                        double u = d / thickness;
                        uint c = colors[u < 0.15 ? 7 : u < 0.4 ? 6 : u < 0.7 ? 5 : 4];
                        painter.Dot(ca * (r - d), sa * (r - d) * 0.22, c, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                    }
                }
            }
            if (back) fountain.Draw(painter, true);
        }

        private void Foreground()
        {
            FloorRing(false);
            double t = fountain.Time;
            if (t < Pop + 0.02) DrawSource(t);
            double flash = (t - Pop) / 0.1;
            if (flash > 0 && flash < 1) painter.Circle(0, CoinY, 13 * (1 - flash) + 1, flash < 0.5 ? White : colors[6]);
            double flare = (t - Pop) / 0.2;
            if (flare > 0 && flare < 1)
                ExplosionDrawing.Flare(painter, 0, CoinY, 26 * Pow(1 - flare, 1.5), 1 - flare, colors[6], colors[5]);
            double ring = (t - Pop - 0.03) / 0.35;
            if (ring > 0 && ring < 1)
                Ring(0, CoinY, 6 + 22 * Ease(ring), Max(1, 2 * (1 - ring)), ring < 0.3 ? White : colors[6], 1.2 - ring);
            if (fountain.Popped) foreach (var coin in fountain.Coins)
            {
                if (coin.State == 3) continue;
                for (int i = 1; i < coin.Length; i++)
                {
                    var from = coin.Trail[i - 1];
                    var to = coin.Trail[i];
                    painter.Line(from.X, from.Y, to.X, to.Y, colors[i < 3 ? 6 : 4], 1.2 - i / 7.0);
                }
                double y = coin.Y + (coin.State == 1 ? Sin(t * 6 + coin.Bob) * 1.5 : 0), w = Abs(Cos(coin.Phase));
                DrawCoin(coin.X, y, 5, Max(0.15, w));
                painter.Glow(coin.X, y, 10, colors[5], coin.State == 2 ? 0.5 : 0.32);
                double glint = (t * 1.7 + coin.Bob) % 1;
                if (coin.State == 1 && glint < 0.12 && w > 0.5)
                    ExplosionDrawing.Sparkle(painter, coin.X - 1, y - 2, 3 * Sin(glint / 0.12 * PI), colors[7], colors[6], 0.4);
            }
            Counter(t);
            fountain.Draw(painter, false);
            fountain.Lights.Draw(painter);
        }

        private void DrawSource(double t)
        {
            double y = CoinY + Sin(t * 9) * 1.5, width = 6 - 0.5 * Sin(t * 9);
            painter.Shade(-width, -0.8, width, 1.8, width, static (px, py, w) =>
            {
                double u = px / w, v = (py - 0.5) / 1.3;
                return u * u + v * v <= 1 ? (Plate.Outline, 0.6) : default;
            });
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1) DrawCoin(0, y, 7, Max(0.12, Abs(Cos(t * 7))), t > Pop - 0.04);
                for (int i = 0; i < 2; i++)
                {
                    double a = t * 7 + i * PI, x = Cos(a) * 11, py = y + Sin(a) * 3;
                    if ((Sin(a) < 0) != (pass == 0)) continue;
                    painter.Dot(x, py, colors[pass == 0 ? 4 : 7]);
                    if (pass == 1) painter.Glow(x, py, 4, colors[5], 0.4);
                }
            }
            painter.Glow(0, y, 20, colors[5], 0.45 + 0.4 * Segment(t, Pop - 0.15, Pop));
            if (t > 0.06 && t < 0.2)
                ExplosionDrawing.Sparkle(painter, -3, y - 3, 3.5 * Sin((t - 0.06) / 0.14 * PI), colors[7], colors[6], 0.4);
        }

        private void Counter(double t)
        {
            double a = Segment(t, 0.06, 0.26), b = Segment(t, 2, 2.2);
            double open = (a <= 0 ? 0 : a >= 1 ? 1 : 1 + 3.2 * Pow(a - 1, 3) + 2.2 * Pow(a - 1, 2))
                * (1 - (3 * b * b * b - 2 * b * b));
            if (open <= 0.04) return;
            double h = 22 * open, sh = Segment(t, 1.5, 1.76);
            Panel(50, -88 + (22 - h) / 2, 60, h, Plate, Min(4, h / 2), shine: sh > 0 && sh < 1 ? 44 + 76 * sh : (double?)null);
            if (open <= 0.7) return;
            double bump = fountain.Bump;
            bool flash = fountain.Flash > 0.5;
            DrawCoin(IconX, IconY, 5.5 * (1 + 0.3 * bump), 1, flash);
            painter.Glow(IconX, IconY, 14, colors[5], 0.25 + 0.4 * bump);
            if (bump > 0) Ring(IconX, IconY, 7 + 8 * (1 - bump), 1, bump > 0.6 ? White : colors[6], bump * 1.3);
            double scale = 2 * (1 + 0.22 * bump);
            var word = totals[fountain.Arrived];
            word.Place(IconX + 9, IconY - 7 * scale / 2, scale, flash: flash ? 1 : 0);
            word.Draw(painter, fill, White, colors[3], Plate.Outline);
            if (bump > 0) painter.Glow(IconX + 9 + word.Width * scale / 2, IconY, 16, colors[5], 0.3 * bump);
        }

        private void DrawCoin(double x, double y, double r, double width, bool flash = false)
        {
            double rx = Max(0.7, r * width);
            painter.Shade(x - rx - 1, y - r - 1, x + rx + 1, y + r + 1, (x, y, rx, r, colors, flash),
                static (px, py, state) =>
                {
                    var c = state.colors;
                    double dx = px - state.x, u = dx / state.rx, v = (py - state.y) / state.r;
                    double d = Sqrt(u * u + v * v);
                    if (d > 1) return default;
                    double e = (1 - d) * Min(state.rx * 1.6, state.r);
                    if (state.flash) return (e < 1 ? c[6] : White, 1);
                    if (e < 1) return (c[1], 1);
                    if (state.rx < 2) return (c[v < -0.2 ? 6 : v < 0.4 ? 4 : 3], 1);
                    if (e < 2) return (c[u + v < -0.2 ? 6 : 3], 1);
                    if (Abs(dx) < 0.55 && Abs(v) < 0.5) return (c[3], 1);
                    if (dx >= 0.55 && dx < 1.55 && Abs(v) < 0.5) return (c[7], 1);
                    double l = -(u * 0.6 + v * 0.8);
                    return (c[l > 0.4 ? 7 : l > 0.05 ? 6 : l > -0.35 ? 5 : 4], 1);
                });
        }
    }
}
