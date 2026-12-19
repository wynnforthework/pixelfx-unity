using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/bat.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BatEffect : CritterEffect
    {
        internal const int Width = 112, Height = 80, OriginX = 56, OriginY = 40;
        internal const double Period = 2.4;
        private readonly CritterGrid grid = new CritterGrid(-24, -22, 48, 40);
        private readonly (double x, double y)[] membrane = new (double, double)[9];
        private readonly (double x, double y)[] ear = new (double, double)[3];
        private static readonly (int arm, int length, int[] angles, int[] lengths, int lift)[] Poses =
        {
            (-58, 8, new[] { -112, -76, -38 }, new[] { 9, 11, 9 }, 1),
            (-18, 9, new[] { -40, -12, 16 }, new[] { 10, 11, 9 }, 0),
            (28, 8, new[] { 50, 72, 94 }, new[] { 9, 10, 8 }, -2),
            (-42, 6, new[] { -66, -38, -10 }, new[] { 7, 8, 6 }, -1)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BatEffect(timeline).Render;

        private BatEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        private static (double x, double y) Flight(double t)
        {
            double a = t / Period * Tau;
            return (22 * Sin(a), 7 * Sin(2 * a));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            var position = Flight(t);
            int pose = (int)Floor(Wrap(t / Period * 6, 1) * 4) % 4;
            int x = RoundPixel(position.x), y = RoundPixel(position.y + Poses[pose].lift);
            if (full)
            {
                for (int k = 2; k <= 16; k++)
                {
                    var a = Flight(t - (k - 1) * 0.022);
                    var b = Flight(t - k * 0.022);
                    for (double eye = -1.5; eye <= 1.5; eye += 3)
                        painter.GlowLine(a.x + eye, a.y - 0.5, b.x + eye, b.y - 0.5, 2.6, colors[8], 0.16 * (1 - k / 17.0));
                }
                Dust(t);
                if (pose == 2)
                {
                    Body(1);
                    grid.Recolor(colors[4], static (_, _, ink, _, _, tint) => Mix(ink, tint, 0.35));
                    grid.Draw(painter, x, y - Poses[1].lift + Poses[pose].lift, alpha: 0.35f);
                }
            }
            Body(pose);
            grid.Draw(painter, x, y);
            painter.Glow(x - 3, y - 6, 10, colors[5], 0.12);
            for (double eye = -1.5; eye <= 1.5; eye += 3)
            {
                painter.Glow(x + eye, y - 0.5, 7, colors[8], 0.6);
                painter.Glow(x + eye, y - 0.5, 2.5, colors[9], 0.5);
            }
            painter.Glow(x, y, 22, colors[7], 0.25);
            for (int i = 0; i < 2; i++)
            {
                double k = Wrap(t - (i == 0 ? 0.3 : 1.5), Period) / 0.24;
                if (k < 1)
                    ExplosionDrawing.Sparkle(painter, x - 2, y - 1, 1 + 2.5 * Sin(PI * k), colors[10], colors[9], 0.4 * Sin(PI * k));
            }
        }

        private void Dust(double t)
        {
            int key = unchecked(seed * 11 + 1);
            for (int i = 0; i < 9; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                var random = new PixelFxRandom(key, i);
                double x = random.Range(-50, 50) + Sin(age * 1.1 + random.Range(0, 6)) * 3;
                double y = random.Range(-34, 34) + age * random.Range(-2, 3);
                double twinkle = Sin(age * 2.6 + random.Range(0, 6));
                double alpha = Min(1, Min(age * 2, (Period - age) * 2)) * (0.4 + 0.5 * twinkle);
                painter.Dot(x, y, twinkle > 0.7 ? colors[6] : colors[5], alpha);
                if (twinkle > 0.5) painter.Glow(x, y, 3, colors[5], 0.2 * alpha);
            }
        }

        private void Body(int pose)
        {
            grid.Clear();
            Wing(pose, -1);
            Wing(pose, 1);
            grid.Ellipse(0, 0.5, 3.8, 4.8, colors, static (nx, ny, c) =>
                nx * -0.6 + ny * -0.8 > 0.45 ? c[4] : nx * 0.6 + ny * 0.8 > 0.55 ? c[2] :
                ny > 0.1 && Abs(nx) < 0.5 ? c[4] : c[3]);
            for (int side = -1; side <= 1; side += 2)
            {
                ear[0] = (side * 0.6, -3.5);
                ear[1] = (side * 3.6, -9.5);
                ear[2] = (side * 3.8, -3);
                grid.Polygon(ear, side < 0 ? colors[4] : colors[3]);
                grid.Line(side * 2.6, -4, side * 3.2, -7.5, colors[5]);
            }
            grid.Set(-2, -1, colors[8]);
            grid.Set(1, -1, colors[8]);
            grid.Set(-1, 0, colors[1]);
            grid.Set(0, 0, colors[1]);
            grid.Set(-1, 1, colors[6]);
            grid.Set(0, 1, colors[6]);
            grid.Set(-2, 5, colors[3]);
            grid.Set(1, 5, colors[3]);
            grid.Outline(colors[0]);
        }

        private void Wing(int pose, int side)
        {
            var f = Poses[pose];
            double arm = f.arm * PI / 180, sx = side * 2.5, wx = sx + side * Cos(arm) * f.length, wy = -2 + Sin(arm) * f.length;
            membrane[0] = (sx, -2);
            membrane[1] = (wx, wy);
            membrane[8] = (side * 2, 3.5);
            for (int i = 0; i < 3; i++)
            {
                double a = f.angles[i] * PI / 180;
                membrane[2 + 2 * i] = (wx + side * Cos(a) * f.lengths[i], wy + Sin(a) * f.lengths[i]);
            }
            for (int i = 3; i < 8; i += 2)
            {
                var a = membrane[i - 1];
                var b = membrane[i + 1];
                double pull = i == 7 ? 0.38 : 0.22;
                membrane[i] = (Lerp((a.x + b.x) / 2, wx, pull), Lerp((a.y + b.y) / 2, wy, pull));
            }
            double dx = membrane[2].x - wx, dy = membrane[2].y - wy;
            grid.Polygon(membrane, (sx, wx, wy, dx, dy, length: Sqrt(dx * dx + dy * dy), f.arm, colors),
                static (x, y, s) =>
                {
                    double edge = Abs(((x - s.wx) * s.dy - (y - s.wy) * s.dx) / s.length);
                    if (edge < 1.2 && s.arm < 20) return s.colors[3];
                    double near = Sqrt((x - s.sx) * (x - s.sx) + (y + 2) * (y + 2));
                    return s.colors[near < 4.5 ? 1 : 2];
                });
            grid.Line(sx, -2, wx, wy, colors[4]);
            for (int i = 2; i <= 6; i += 2)
                grid.Line(wx, wy, membrane[i].x, membrane[i].y, colors, static (u, c) => c[u < 0.6 ? 4 : 3]);
            grid.Set(wx, wy - 1, colors[5]);
        }
    }
}
