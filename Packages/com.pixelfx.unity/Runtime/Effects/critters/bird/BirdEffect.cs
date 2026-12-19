using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/bird.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BirdEffect : CritterEffect
    {
        internal const int Width = 112, Height = 80, OriginX = 56, OriginY = 40;
        internal const double Period = 2.4;
        private const double GlideAt = 1.5;
        private readonly CritterGrid grid = new CritterGrid(-26, -26, 52, 46);
        private readonly (double x, double y)[] wing = new (double, double)[8], tail = new (double, double)[4];
        private static readonly (double x, double y)[] Beak = { (10.5, -4.5), (14.5, -3), (10.5, -2) };
        private static readonly (double x, double y)[] Up =
            { (0, 0), (-1, -8), (-5, -15), (-8, -13.5), (-10.5, -10.5), (-11, -7), (-9, -3), (-6, 1) };
        private static readonly (double x, double y)[] Mid =
            { (0, 0), (-3, -2.5), (-9, -2.5), (-10.5, -0.5), (-10, 1.2), (-8.5, 2), (-7, 2.2), (-5, 2) };
        private static readonly (double x, double y)[] Down =
            { (0, 0), (-1, 6), (-3.5, 12), (-6, 11), (-7.5, 8.5), (-8, 6), (-7, 3), (-5, 2) };
        private static readonly (double x, double y)[] Fold =
            { (0, 0), (-3, -4), (-10, -5.5), (-11, -4), (-10, -2.5), (-8.5, -1), (-7, 0.5), (-5, 1.5) };
        private static readonly (double x, double y)[] Glide =
            { (0, 0), (-2, -5), (-7, -10), (-10, -9), (-12, -6.5), (-11.5, -3.5), (-9, -1), (-6, 1) };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BirdEffect(timeline).Render;

        private BirdEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass == PixelFxRenderPass.Back) return;
            double y = Lift(t), beat = Beat(t);
            if (full && t < GlideAt && beat > 0.1 && beat < 0.4)
            {
                double earlier = t - 0.05;
                grid.Clear();
                Pose(earlier, false);
                grid.Polygon(wing, colors[6]);
                grid.Draw(painter, dy: Lift(earlier), alpha: 0.42f);
            }
            Bird(t);
            grid.Draw(painter, dy: y);
            double age = Wrap(t - 0.45, Period);
            if (full && age < 1.8)
            {
                double fx = -6 - 14 * age - 3 * Sin(age * 5), fy = 4 + 9 * age + 1.5 * Cos(age * 5) * age;
                double rock = Sin(age * 5) * 0.8, alpha = Min(1, (1.8 - age) * 2);
                for (int i = -2; i <= 2; i++)
                    painter.Dot(fx + i * Cos(rock), fy + i * Sin(rock) * 0.8, i < 0 ? colors[5] : colors[4], alpha);
                painter.Dot(fx + 2.6 * Cos(rock), fy + 2.6 * Sin(rock) * 0.8, colors[3], alpha);
            }
            painter.Glow(2, y - 6, 16, colors[5], 0.12);
        }

        private static double Beat(double t) => t / GlideAt * 4 % 1;

        private static double Lift(double t)
        {
            t = Wrap(t, Period);
            double y = 0;
            for (int i = 0; i < 6; i++)
            {
                double earlier = Wrap(t - i * 0.02, Period);
                if (earlier < GlideAt && Beat(earlier) < 0.4) y -= 0.45;
            }
            if (t >= GlideAt) y += 2.2 * Sin(PI * ((t - GlideAt) / (Period - GlideAt)));
            return y + 1.2;
        }

        private void Pose(double t, bool far)
        {
            t = Wrap(t, Period);
            var from = Up;
            var to = Glide;
            double blend, retract = 0;
            if (t < GlideAt)
            {
                double u = Beat(t);
                bool down = u < 0.4;
                double k = (1 - Cos(PI * (down ? u / 0.4 : (u - 0.4) / 0.6))) / 2;
                var mid = down ? Mid : Fold;
                from = k < 0.5 ? (down ? Up : Down) : mid;
                to = k < 0.5 ? mid : (down ? Down : Up);
                blend = k < 0.5 ? k * 2 : k * 2 - 1;
            }
            else
            {
                double g = (t - GlideAt) / (Period - GlideAt);
                blend = Smooth(0, 0.15, g);
                retract = Smooth(0.85, 1, g);
            }
            for (int i = 0; i < wing.Length; i++)
            {
                double x = Lerp(Lerp(from[i].x, to[i].x, blend), Up[i].x, retract);
                double y = Lerp(Lerp(from[i].y, to[i].y, blend), Up[i].y, retract);
                wing[i] = (1 + x - (far ? 1 : 0), -2 + y * (far ? 0.85 : 1) - (far ? 1 : 0));
            }
        }

        private static bool Body(double x, double y)
        {
            double nx = (x + 1) / 8.5, ny = y / 5.2;
            return nx * nx + ny * ny <= 1 || (x - 6.5) * (x - 6.5) + (y + 3) * (y + 3) <= 4.6 * 4.6;
        }

        private void Bird(double t)
        {
            grid.Clear();
            Pose(t, true);
            grid.Polygon(wing, colors[1]);
            double fan = 0.25 + 0.35 * Sin(t / Period * Tau * 2);
            for (int i = 0; i < 3; i++)
            {
                double a = PI + (i - 1) * fan * 0.5 + 0.1, length = 9 - Abs(i - 1);
                double x = -7 + Cos(a) * length, y = -1 + Sin(a) * length;
                tail[0] = (-7, -2.4);
                tail[1] = (x, y - 1.2);
                tail[2] = (x, y + 1.2);
                tail[3] = (-7, 0.6);
                grid.Polygon(tail, colors[i == 0 ? 3 : 2]);
            }
            for (double y = -8.5; y <= 6.5; y++)
            for (double x = -9.5; x <= 12.5; x++)
            {
                if (!Body(x, y)) continue;
                bool top = !Body(x, y - 2.2), under = !Body(x + 0.5, y + 1.6);
                int ink;
                if (y > -0.5 && x > -2.5) ink = under ? 8 : x > 3 && y < 2 ? 10 : 9;
                else if (y > 1.5) ink = under ? 4 : 5;
                else ink = top ? (x > 2 ? 5 : 4) : y < -3.5 && x > 3 ? 4 : 3;
                grid.Set(x, y, colors[ink]);
            }
            grid.Polygon(Beak, 0, static (_, y, _) => y < -3 ? Hex(0xf0b030) : Hex(0xa86a18));
            grid.Set(8, -4, colors[0]);
            grid.Set(8, -5, colors[6]);
            grid.Set(9, -4, colors[0]);
            grid.Line(5, -7, 9, -6.5, colors[2]);

            Pose(t, false);
            grid.Polygon(wing, (wing, colors), static (x, y, state) =>
            {
                double distance = double.PositiveInfinity;
                for (int i = 1; i < 3; i++)
                {
                    var a = state.wing[i - 1];
                    var b = state.wing[i];
                    double dx = b.x - a.x, dy = b.y - a.y, length = dx * dx + dy * dy;
                    double u = Unit(((x - a.x) * dx + (y - a.y) * dy) / (length == 0 ? 1 : length));
                    double px = a.x + dx * u - x, py = a.y + dy * u - y;
                    distance = Min(distance, Sqrt(px * px + py * py));
                }
                return state.colors[distance < 1.2 ? 5 : distance < 3 ? 4 : 3];
            });
            var wrist = wing[1];
            for (int i = 3; i < 7; i++)
                grid.Line(wrist.x, wrist.y, Lerp(wrist.x, wing[i].x, 0.92), Lerp(wrist.y, wing[i].y, 0.92), colors[2]);
            grid.Outline(colors[0]);
        }
    }
}
