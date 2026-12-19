using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/acid-splash.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class AcidSplashEffect : NatureEffect
    {
        internal const int Width = 184, Height = 116, OriginX = 92, OriginY = 100;
        internal const double Period = 2.8;
        private const double Hit = 0.3, Gone = 2.2;
        private readonly uint scorch, burnt, vapor;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new AcidSplashEffect(timeline).Render;

        private AcidSplashEffect(PixelFxTimeline timeline) : base(timeline)
        {
            scorch = Mix(colors[0], Hex(0x140f0c), 0.6);
            burnt = Mix(colors[1], Hex(0x2a1a10), 0.6);
            vapor = Mix(colors[7], Hex(0xe8ece6), 0.75);
            for (int i = 0; i < roughness.Length; i++) roughness[i] = PixelFxRandom.At(i, effectSeed, 5) - 0.5;
            drops = new NatureDrops(OnLand);
            ResetEmission();
        }

        protected override void Draw(PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front) FloorPass();
            if (pass == PixelFxRenderPass.Back) return;
            if (time < Hit) FallingDrop();
            Crown(false);
            double elapsed = time - Hit;
            if (elapsed >= 0 && elapsed < 0.07)
            {
                double k = 1 - elapsed / 0.07, rx = 6 + 6 * (1 - k);
                uint c = k > 0.5 ? White : colors[7];
                painter.Shade(-rx, -4.5, rx, 0.5, (rx, c), static (x, y, s) =>
                    Sq(x / s.rx) + Sq((y + 2) / 2.5) <= 1 ? (s.c, 1.0) : default);
                ExplosionDrawing.Sparkle(painter, 0, -4, 8 * k, colors[7], colors[6], 0.6);
            }
            if (full)
            {
                foreach (var q in pops)
                {
                    double k = (time - q.start) / 0.1, arm = 1 + k * 2;
                    painter.Dot(q.x, q.y, White);
                    painter.Dot(q.x + arm, q.y, colors[7], 1 - k);
                    painter.Dot(q.x - arm, q.y, colors[7], 1 - k);
                    painter.Dot(q.x, q.y - arm, colors[7], 1 - k);
                    painter.Glow(q.x, q.y, 4, colors[6], 0.4 * (1 - k));
                }
                foreach (var wisp in steam) DrawSteam(wisp);
                drops.Draw(painter, colors);
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }

        private void FallingDrop()
        {
            double y = -62 + 60 * time + 0.5 * Gravity * time * time;
            double stretch = 1 + (60 + Gravity * time) * 0.0022;
            double rx = 2.6 / Sqrt(stretch), ry = 2.8 * stretch;
            painter.Shade(-rx - 1, y - ry - 4, rx + 1, y + ry + 1, (rx, ry, y, colors),
                static (px, py, s) =>
                {
                    double dx = px / s.rx, dy = (py - s.y) / s.ry, d = dx * dx + dy * dy;
                    bool tail = dy < 0 && Abs(px) < s.rx * (1 + dy * 0.9) + 0.4 && dy > -1.7;
                    if (d > 1.25 && !tail) return default;
                    int tone = d > 1 && !tail ? 2 : dx < -0.2 && dy < -0.1 ? 7 : dy > 0.45 ? 4 : 5;
                    return (s.colors[tone], 1.0);
                });
            painter.Dot(-1, y - ry * 0.3, White);
            if (full)
                for (int i = 1; i <= 3; i++) painter.Dot(0, y - ry - 2 - i * 4, colors[5], 1 - i * 0.25);
            painter.Glow(0, y, 10, colors[5], 0.45);
        }

        private void DrawSteam(Steam q)
        {
            double age = time - q.Start, u = age / q.Life;
            if (u < 0 || u >= 1) return;
            double head = q.Rise * age, tail = Max(0, head - q.Length);
            double fade = Smooth(0, 0.15, u) * (1 - Smooth(0.4, 1, u));
            for (double h = tail; h <= head; h += 0.5)
            {
                double s = (h - tail) / Max(1, head - tail);
                double x = q.X + q.Amplitude * Sin(h * q.Frequency + q.Phase) * (0.2 + s) + q.Drift * age;
                painter.BlendPixel(x, q.Y - h, vapor, fade * Sin(PI * s) * 0.42);
            }
        }
    }
}
