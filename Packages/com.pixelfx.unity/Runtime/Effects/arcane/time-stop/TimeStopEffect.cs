using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/time-stop.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class TimeStopEffect : ArcaneEffect
    {
        internal const int Width = 196, Height = 136, OriginX = 98, OriginY = 118;
        internal const double Period = 3.6;
        private const int CenterY = -42, Radius = 26;
        private const double Open = 0.3, Freeze = 1.75, Crack = 2.2, Shatter = 2.42;
        private static readonly double[] Ticks = { 0.36, 0.46, 0.57, 0.7, 0.85, 1.03, 1.24, 1.49 };
        private static readonly double[] RippleStart = Array.ConvertAll(Ticks, ClockTime);
        private static readonly uint[] Flash = { White, White, White, White, White, White, White, White };
        private readonly uint[] cold;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new TimeStopEffect(timeline).Render;

        private TimeStopEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
            cold = Array.ConvertAll(colors, c =>
            {
                double l = (0.299 * Channel(c, 0) + 0.587 * Channel(c, 8) + 0.114 * Channel(c, 16)) / 255 * 255;
                return Rgb(l * 0.92, l * 0.96, Min(255, l * 1.06));
            });
            simulation = new Simulation(seed, colors, cold, full);
        }

        private static double Flow(double t) => t < Open ? 1 : Pow(Max(0, 1 - (t - Open) / (Freeze - Open)), 1.6);

        private static double ClockTime(double t)
        {
            double clock = 0;
            for (double u = 0; u < Min(t, Freeze); u += 1.0 / 120) clock += Flow(u) / 120;
            return clock;
        }

        private static double Spring(double t, double strength) =>
            t <= 0 ? 0 : t >= 1 ? 1 : 1 + (strength + 1) * Pow(t - 1, 3) + strength * Pow(t - 1, 2);

        private static double Hand(double t)
        {
            double steps = 0;
            foreach (double tick in Ticks)
                if (t > tick) steps += Spring((t - tick) / 0.07, 3);
            return -PI / 2 + steps * (Tau / 12);
        }

        private static double Smooth(double t)
        {
            double q = Unit(t);
            return q * q * (3 - 2 * q);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            simulation.Advance(seconds);
            double t = simulation.Time;
            bool frozen = t >= Freeze;
            if (pass != PixelFxRenderPass.Front)
            {
                double k = Smooth(t / Open) * (1 - Smooth((t - Shatter) / 0.5));
                if (k > 0) painter.Glow(0, -1, 40, frozen ? cold[5] : colors[4], 0.25 * k);
                if (full && t < Shatter) Orbit(t, true);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (t < Shatter)
            {
                double scale = Spring(t / Open, 2.6);
                bool white = (frozen && t < Freeze + 0.06) || t >= Shatter - 0.05;
                Face(t, white ? Flash : frozen ? cold : colors, scale, Unit((t - Crack) / 0.18));
                painter.Glow(0, CenterY, Radius * 1.9, frozen ? cold[5] : colors[4], 0.32 * scale);
                painter.GlowRing(0, CenterY, Radius, 7, frozen ? cold[6] : colors[5], 0.28 * scale);
                if (full) Orbit(t, false);
            }
            if (t < 0.35)
            {
                double q = t / 0.35;
                Ring(0, CenterY, Radius * (0.4 + 1.2 * (1 - Pow(1 - q, 3))), Max(1, 3 * (1 - q)),
                    q < 0.3 ? White : colors[6], 1.2 - q);
                if (q < 0.5) ExplosionDrawing.Flare(painter, 0, CenterY, 26 * (1 - q * 2) + 2, 1 - q * 2, colors[6], colors[5]);
            }
            if (t < Shatter)
            {
                for (int i = 0; i < Ticks.Length && t >= Ticks[i]; i++)
                {
                    double q = (simulation.Clock - RippleStart[i]) / 0.32;
                    if (q < 1) Ring(0, CenterY, Radius + 3 + 24 * (1 - Pow(1 - q, 3)), 1, frozen ? cold[5] : colors[5],
                        (frozen ? 0.6 : 0.8) * Pow(1 - q, 1.6));
                }
            }
            else if (t < Shatter + 0.2)
            {
                double q = (t - Shatter) / 0.2;
                ExplosionDrawing.Flare(painter, 0, CenterY, 34 * (1 - q) + 2, 1 - q, colors[6], colors[5]);
                Ring(0, CenterY, Radius + 30 * (1 - Pow(1 - q, 3)), Max(1, 3 * (1 - q)), White, 1.2 - q);
            }
            simulation.Draw(painter);
        }

        private void Orbit(double t, bool back)
        {
            bool frozen = t >= Freeze;
            foreach (var m in simulation.Motes)
            {
                double angle = m.angle + m.speed * simulation.Clock, z = Sin(angle);
                if ((z < 0) != back) continue;
                double x = Cos(angle) * m.radius, y = CenterY + x * m.tilt + z * m.radius * 0.3;
                double speed = Abs(Flow(t) * m.speed);
                painter.Dot(x, y, frozen ? cold[6] : m.color, back ? 0.6 : 1);
                if (speed > 0.2)
                    for (int i = 1; i <= 3; i++)
                    {
                        double a = angle - Sign(m.speed) * i * 0.05 * Min(1, speed);
                        painter.Dot(Cos(a) * m.radius, CenterY + Cos(a) * m.radius * m.tilt + Sin(a) * m.radius * 0.3,
                            i < 2 ? colors[5] : colors[4], (back ? 0.5 : 0.9) * (1 - i / 4.0));
                    }
                if (!back) painter.Glow(x, y, 5, frozen ? cold[6] : colors[6], 0.3);
            }
        }
    }
}
