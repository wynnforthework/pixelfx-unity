using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/arcane-missiles.js and arcane/_lib.js. See NOTICE.txt.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ArcaneMissilesEffect : ArcaneEffect
    {
        internal const int Width = 240, Height = 116, OriginX = 26, OriginY = 88;
        internal const double Period = 1.75;
        private const int HandX = 15, HandY = -24, TargetX = 152, TargetY = -22;
        private readonly Simulation simulation;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ArcaneMissilesEffect(timeline).Render;

        private ArcaneMissilesEffect(PixelFxTimeline timeline) : base(timeline)
        {
            simulation = new Simulation(seed, colors, full);
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            simulation.Advance(seconds);
            double t = simulation.Time;
            var bolts = simulation.Bolts;
            if (pass != PixelFxRenderPass.Front)
            {
                for (int i = 0; i < simulation.HitCount; i++)
                {
                    ref var bolt = ref bolts[simulation.Hits[i]];
                    double k = 1 - Unit((t - bolt.Hit) / 0.5);
                    if (k > 0) painter.Glow(bolt.X, -1, 22, colors[5], 0.25 * k * k);
                }
                if (pass == PixelFxRenderPass.Back) return;
            }

            PreviewActor(pass);
            LockOn(t);
            foreach (var bolt in bolts)
                if (bolt.Count >= 2) Ribbon(bolt, t);
            foreach (var bolt in bolts)
                if (bolt.Count > 0 && bolt.Hit < 0) Head(bolt, t);
            for (int i = 0; i < simulation.HitCount; i++)
            {
                ref var bolt = ref bolts[simulation.Hits[i]];
                double q = (t - bolt.Hit) / 0.35;
                if (q < 1) Pop(bolt.X, bolt.Y, q);
            }
            if (t < 0.55)
                ExplosionDrawing.Sparkle(painter, HandX, HandY, 3 + 2 * Sin(t * 40), colors[6], colors[5], 0.45 * (1 - t / 0.55));
            simulation.Draw(painter);
        }

        private void LockOn(double t)
        {
            double start = Unit(t / 0.22), end = Unit((t - 1.15) / (1.45 - 1.15));
            start *= start * (3 - 2 * start);
            double alpha = start * (1 - end * end * (3 - 2 * end));
            if (alpha <= 0) return;
            double kick = 0;
            for (int i = 0; i < simulation.HitCount; i++)
            {
                double age = (t - simulation.Bolts[simulation.Hits[i]].Hit) / 0.06;
                kick = Max(kick, Exp(-age * age));
            }
            double radius = 9 + 10 * Pow(1 - start, 3) + 3 * kick;
            for (int i = 0; i < 4; i++)
            {
                double a0 = t * 1.5 + i * Tau / 4 - 0.38;
                for (double a = a0; a <= a0 + 0.76; a += 0.06)
                    painter.Dot(TargetX + Cos(a) * radius, TargetY + Sin(a) * radius, kick > 0.4 ? White : colors[5], alpha);
            }
            painter.Glow(TargetX, TargetY, 12, colors[4], 0.2 * alpha);
        }

        private void Ribbon(in Bolt bolt, double t)
        {
            double fade = bolt.Hit < 0 ? 1 : 1 - Unit((t - bolt.Hit) / 0.16);
            if (fade <= 0) return;
            int n = bolt.Count;
            for (int i = 0; i < n - 1; i++)
            {
                var (x0, y0) = bolt.Trail[i];
                var (x1, y1) = bolt.Trail[i + 1];
                double dx = x1 - x0, dy = y1 - y0, length = Sqrt(dx * dx + dy * dy);
                if (length == 0) length = 1;
                double nx = -dy / length, ny = dx / length;
                for (double d = 0; d < length; d += 0.5)
                {
                    double u = (i + d / length) / (n - 1), x = x0 + dx * d / length, y = y0 + dy * d / length;
                    double alpha = (1 - u) * 1.7 * fade, width = 2.6 * Pow(1 - u, 0.8) + 0.3;
                    for (double q = -width; q <= width; q += 0.5)
                    {
                        double v = Abs(q) / width;
                        uint ink = v < 0.35 ? (u < 0.25 ? White : colors[6]) :
                            v < 0.7 ? (u < 0.4 ? colors[6] : colors[5]) : u < 0.5 ? colors[5] : colors[4];
                        painter.Dot(x + nx * q, y + ny * q, ink, alpha * (v < 0.7 ? 1 : 0.75));
                    }
                    for (int s = 0; s < 2; s++)
                    {
                        double angle = u * 10 - t * 26 + bolt.Twist + s * PI, offset = Sin(angle) * (width + 1.4);
                        double z = Cos(angle);
                        if (z > -0.2)
                            painter.Dot(x + nx * offset, y + ny * offset, z > 0.4 ? (u < 0.35 ? White : colors[6]) : colors[4], alpha);
                    }
                }
                double k = 1 - (double)i / n;
                if (i % 3 == 0) painter.Glow(x0, y0, 9 * k + 3, colors[5], 0.3 * k * fade);
            }
        }

        private void Head(in Bolt bolt, double t)
        {
            double x = bolt.X, y = bolt.Y;
            for (int i = 0; i < 4; i++)
            {
                double angle = t * 24 + i * Tau / 4 + bolt.Twist, length = 5.5 + 1.5 * Sin(t * 50 + i);
                double dx = Cos(angle), dy = Sin(angle);
                painter.Line(x + dx * 3.2, y + dy * 3.2, x + dx * length, y + dy * length, colors[6]);
            }
            painter.Circle(x, y, 3.8, colors[4]);
            painter.Circle(x, y, 3, colors[5]);
            painter.Circle(x, y, 2.1, colors[6]);
            painter.Circle(x, y, 1.2, White);
            painter.Glow(x, y, 24, colors[5], 0.6);
            painter.Glow(x, y, 7, White, 0.4);
        }

        private void Pop(double x, double y, double q)
        {
            if (q < 0.16)
            {
                double radius = 9 * (1 - q / 0.16) + 1.5;
                painter.Circle(x, y, radius + 1.5, colors[5]);
                painter.Circle(x, y, radius, White);
            }
            if (q < 0.4)
            {
                double length = 15 * (1 - q / 0.4) + 3;
                for (double d = -length; d <= length; d++)
                {
                    double a = Abs(d) / length;
                    uint ink = a < 0.3 ? White : a < 0.65 ? colors[6] : colors[5];
                    painter.Dot(x + d, y, ink, 1.15 - a);
                    painter.Dot(x, y + d * 0.7, ink, 1.15 - a);
                }
            }
            Ring(x, y, 3.5 + 18 * (1 - Pow(1 - q, 3)), Max(1, 3 * (1 - q)), q < 0.3 ? White : colors[6], 1.2 - q);
        }
    }
}
