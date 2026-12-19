using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/boulder.js and nature/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BoulderEffect : NatureEffect
    {
        internal const int Width = 264, Height = 120, OriginX = 40, OriginY = 104;
        internal const double Period = 2.3;
        internal const float DefaultRadius = 11, MinRadius = 5, MaxRadius = 18;
        private const double StartX = 6, StartY = -26, SpeedX = 220, SpeedY = -170, Acceleration = 860;
        private readonly double radius, hitTime, hitX;
        private readonly NatureStone stonePainter = new NatureStone();
        private readonly (double X, double Y)[] outline = new (double, double)[8];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BoulderEffect(timeline).Render;

        private BoulderEffect(PixelFxTimeline timeline) : base(timeline, 8, timeline.Quality == PixelFxQuality.Full ? 23 : 0)
        {
            radius = timeline.Settings.boulderRadius;
            hitTime = (-SpeedY + Sqrt(SpeedY * SpeedY - 2 * Acceleration * (StartY + radius * 0.8))) / Acceleration;
            hitX = StartX + SpeedX * hitTime;
            dust = Mix(colors[6], Hex(0x9a8f86), 0.4);
            smoke = Mix(colors[5], Hex(0x7a7068), 0.35);
            fragments = new (double, double)[rocks.Length][];
            corners = new int[rocks.Length];
            for (int i = 0; i < fragments.Length; i++) fragments[i] = new (double, double)[7];
            ResetEmission();
        }

        private (double x, double y) Position() =>
            (StartX + SpeedX * time, StartY + SpeedY * time + 0.5 * Acceleration * time * time);

        protected override void Draw(PixelFxRenderPass pass)
        {
            double elapsed = time - hitTime;
            if (pass != PixelFxRenderPass.Front)
            {
                if (elapsed > 0)
                {
                    double fade = 1 - Smooth(Period - 0.6, Period - 0.15, time), width = 10 * Min(1, elapsed / 0.05);
                    for (int x = (int)Floor(-width); x <= width; x++)
                    {
                        double d = Abs(x) / width;
                        painter.Dot(hitX + x, 0, colors[d < 0.6 ? 0 : 1], fade);
                        if (d < 0.5) painter.Dot(hitX + x, 1, colors[1], fade * 0.8);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    for (int k = 0; k < 4; k++)
                        painter.Dot(hitX + side * (width + 2 + k * 3), k & 1, colors[1], fade * (1 - k / 4.0));
                    Ring(elapsed / 0.45, true);
                }
                if (full) DrawParticles(painter, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (elapsed < 0) Flight();
            else
            {
                if (elapsed < 0.07)
                {
                    stonePainter.Draw(painter, colors, hitX, -radius * 0.8, radius, hitTime * 13, outline, 8, 1, true);
                    ExplosionDrawing.Sparkle(painter, hitX, -radius * 0.6, 12 * (1 - elapsed / 0.07), White, Hex(0xffd27a), 0.6);
                }
                if (elapsed < 0.14)
                {
                    double k = elapsed / 0.14, r0 = radius + 4 + 16 * k, r1 = r0 + 8 * (1 - k);
                    for (int i = 0; i < 9; i++)
                    {
                        double a = -PI + i / 8.0 * PI;
                        painter.Line(hitX + Cos(a) * r0, -radius * 0.6 + Sin(a) * r0,
                            hitX + Cos(a) * r1, -radius * 0.6 + Sin(a) * r1, k < 0.5 ? White : colors[6]);
                    }
                }
                Ring(elapsed / 0.45, false);
            }
            if (full)
            {
                for (int i = 0; i < rocks.Length; i++)
                {
                    ref var r = ref rocks[i];
                    if (r.Life > 0) stonePainter.Draw(painter, colors, r.X, r.Y, r.Size, r.Angle,
                        fragments[i], corners[i], Min(1, r.Life / 0.4));
                }
                DrawParticles(painter, false);
            }
            lights.Draw(painter);
        }

        private void Flight()
        {
            var (x, y) = Position();
            double vy = SpeedY + Acceleration * time, speed = Sqrt(Sq(SpeedX) + Sq(vy));
            double ux = SpeedX / speed, uy = vy / speed;
            for (int i = 0; i < 4; i++)
            {
                double offset = (i - 1.5) * radius * 0.55, nx = -uy * offset, ny = ux * offset;
                double length = 10 + i % 2 * 6;
                painter.Line(x - ux * (radius + 2) + nx, y - uy * (radius + 2) + ny,
                    x - ux * (radius + 2 + length) + nx, y - uy * (radius + 2 + length) + ny,
                    colors[i % 2 == 1 ? 5 : 6], 0.8);
            }
            double a = time * 13, cs = Cos(a), sn = Sin(a), r = radius * 0.8;
            stonePainter.Draw(painter, colors, x, y, radius, a, outline, 8);
            (double x, double y) At(double u, double v) => (x + (u * cs - v * sn) * r, y + (u * sn + v * cs) * r);
            var pit = At(0.42, 0.12);
            painter.Dot(pit.x, pit.y, colors[3]);
            pit = At(-0.3, 0.38);
            painter.Dot(pit.x, pit.y, colors[3]);
            for (int i = 0; i < 9; i++)
            {
                double angle = 3.6 + i / 8.0 * 1.3, d = i % 3 == 1 ? 0.78 : 0.92;
                var moss = At(Cos(angle) * d, Sin(angle) * d);
                painter.Dot(moss.x, moss.y, i % 3 == 1 ? Hex(0x1f3a1e) : moss.y < y ? Hex(0x7cb83a) : Hex(0x3f7a2c));
            }
            painter.Glow(x, y, radius * 2, colors[6], 0.12);
        }

        private void Ring(double k, bool back)
        {
            if (k <= 0 || k >= 1) return;
            double r = 46 * Cubic(k), thickness = Max(1, 3 * (1 - k));
            int count = (int)Ceiling(r * Tau * 1.2);
            for (int j = 0; j < count; j++)
            {
                double a = (double)j / count * Tau, sn = Sin(a), cs = Cos(a);
                if ((sn < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint c = u < 0.15 ? White : u < 0.4 ? Hex(0xffd27a) : colors[u < 0.7 ? 6 : 4];
                    painter.Dot(hitX + cs * (r - offset), 0.5 + sn * (r - offset) * 0.18,
                        c, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
