using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ui/confetti.js and ui/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ConfettiEffect : UiEffect
    {
        internal const int Width = 200, Height = 140, OriginX = 100, OriginY = 126;
        internal const double Period = 3.4;
        private static readonly (double X, double Angle, double Start)[] Cones =
        {
            (-74, -PI / 2 + 0.62, 0.1), (74, -PI / 2 - 0.62, 0.26),
        };
        private readonly Burst burst;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ConfettiEffect(timeline).RenderLayers;

        private ConfettiEffect(PixelFxTimeline timeline) : base(timeline)
        {
            burst = new Burst(this);
        }

        protected override void Draw(double seconds)
        {
            burst.Advance(seconds);
            burst.Draw(painter, true);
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
            burst.Advance(seconds);
            if (pass == PixelFxRenderPass.Back) burst.Draw(painter, true);
            else Foreground();
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Foreground()
        {
            double t = burst.Time, end = Period - 0.05, fade = 1 - Segment(t, end - 0.45, end - 0.05);
            foreach (var cone in Cones)
            {
                double u = t - cone.Start, ca = Cos(cone.Angle), sa = Sin(cone.Angle), recoil = u < 0 ? 0 : 3 * Exp(-u * 14);
                Popper(cone.X - ca * recoil, -1 - sa * recoil, ca, sa, 1 - Segment(t, 2.5, 2.9));
                if (u > 0 && u < 0.12)
                    ExplosionDrawing.Sparkle(painter, cone.X + ca * 13, -1 + sa * 13, 7 * (1 - u / 0.12), White, colors[2], 0.7);
            }
            for (int i = 0; i < burst.Strips; i++) DrawRibbon(i, t, fade);
            for (int i = 0; i < burst.Papers; i++) DrawPaper(in burst.Bits[i], fade);
            burst.Draw(painter, false);
            burst.Lights.Draw(painter);
        }

        private void Popper(double x, double y, double ca, double sa, double alpha)
        {
            painter.Shade(x - 12, y - 12, x + 12, y + 12, (x, y, ca, sa, alpha, c: colors[2]), static (px, py, s) =>
            {
                double dx = px - s.x, dy = py - s.y, u = dx * s.ca + dy * s.sa, v = -dx * s.sa + dy * s.ca;
                double hw = 0.8 + u * 0.32;
                if (u < 0 || u > 11 || Abs(v) > hw + 0.6) return default;
                if (Abs(v) > hw - 0.4 || u > 10.2 || u < 0.8) return (Hex(0x141019), s.alpha);
                bool stripe = Floor((u + v * 0.6) / 2.2) % 2 == 0;
                return (stripe ? (v < 0 ? s.c : Scale(s.c, 0.75)) : v < 0 ? White : Hex(0xc8c0d8), s.alpha);
            });
        }

        private void DrawRibbon(int index, double t, double fade)
        {
            var ribbon = burst.Ribbons[index];
            int start = index * Burst.Links;
            var (x, y) = burst.Points[start];
            uint c = ribbon.Color;
            for (int i = 1; i < Burst.Links; i++)
            {
                double bend = Sin(i * ribbon.Curl + t * 9 + ribbon.Phase);
                var (px, py) = burst.Points[start + i];
                px += bend * 1.6;
                painter.Line(x, y, px, py, bend > 0 ? c : Scale(c, 0.6), fade);
                painter.Line(x + 1, y, px + 1, py, bend > 0 ? Mix(c, White, 0.35) : Scale(c, 0.45), fade);
                x = px;
                y = py;
            }
        }

        private void DrawPaper(in Paper b, double fade)
        {
            if (b.Y > 1) return;
            if (b.Resting)
            {
                painter.Dot(b.X, b.Y, Scale(b.Color, 0.8), fade);
                painter.Dot(b.X + 1, b.Y, Scale(b.Color, 0.6), fade);
                return;
            }
            double flip = Cos(b.Flip), w = Max(0.5, Abs(flip) * b.W);
            uint c = flip >= 0 ? b.Color : Scale(b.Color, 0.62);
            painter.Shade(b.X - 4, b.Y - 4, b.X + 4, b.Y + 4,
                (b.X, b.Y, b.H, w, flip, c, fade, ca: Cos(b.Angle), sa: Sin(b.Angle)), static (x, y, s) =>
                {
                    double dx = x - s.X, dy = y - s.Y, u = dx * s.ca + dy * s.sa, v = -dx * s.sa + dy * s.ca;
                    if (Abs(u) > s.w / 2 + 0.2 || Abs(v) > s.H / 2) return default;
                    return (Abs(s.flip) > 0.92 && v < -s.H / 2 + 1 ? White : s.c, s.fade);
                });
            if (full && Abs(flip) > 0.97) painter.Glow(b.X, b.Y, 5, Mix(b.Color, White, 0.5), 0.35 * fade);
        }
    }
}
