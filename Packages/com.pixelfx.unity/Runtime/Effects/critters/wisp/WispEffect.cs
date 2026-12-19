using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/wisp.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class WispEffect : CritterEffect
    {
        internal const int Width = 128, Height = 104, OriginX = 64, OriginY = 96;
        internal const double Period = 3.2;
        internal const float DefaultHover = 36, MinHover = 20, MaxHover = 44;
        private static readonly (double x, double height, double width, int n)[] Tails =
            { (-3.5, 13, 2.5, 3), (3.5, 14, 2.5, 7), (0, 20, 3.2, 11) };
        private static readonly (double width, double height, int tone)[] Layers =
            { (1, 1, 6), (0.76, 0.86, 4), (0.54, 0.68, 2), (0.3, 0.42, 0) };
        private readonly uint[] heat;
        private readonly CritterSwarm swarm;
        private readonly double hover;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new WispEffect(timeline).Render;

        private WispEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            hover = timeline.Settings.wispHover;
            heat = new[] { colors[6], colors[6], colors[5], colors[5], colors[4], colors[4], colors[3], colors[3], colors[3] };
            if (full) swarm = new CritterSwarm((colors[6], colors[5], colors[4], colors[3]));
        }

        private static double Noise(double t, int frequency, double offset, int key) =>
            SciFiNoise.TileNoise(t / Period * frequency + offset, 0.5, frequency, 0, key);

        private (double x, double y) At(double t)
        {
            double a = t / Period * Tau;
            return (34 * Sin(a), -hover - 10 * Sin(2 * a));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            var (x, y) = At(t);
            if (pass != PixelFxRenderPass.Front)
            {
                double near = Unit(1 - (-y - 24) / 30);
                CritterShadow.Draw(painter, x, 0, 7, 1.2, colors[0], 0.4);
                for (int i = -24; i <= 24; i += 6)
                    painter.Glow(x + i, -1, 16, colors[4], (0.08 + 0.1 * near) * (1 - Abs(i) / 32.0));
            }
            if (pass == PixelFxRenderPass.Back) return;

            double a = t / Period * Tau, vx = 34 * Tau / Period * Cos(a), vy = -20 * Tau / Period * Cos(2 * a);
            double lean = Max(-0.9, Min(0.9, -vx / 80)), stretch = Max(-0.3, Min(0.4, vy / 120));
            if (full) Particles(t, false);
            Tail(t, x, y, lean, stretch);
            painter.Shade(x - 9.5, y - 9.5, x + 9.5, y + 9.5, (x, y, t, colors),
                static (px, py, s) =>
                {
                    double dx = px - s.x, dy = py - s.y, angle = Atan2(dy, dx);
                    double radius = 7.5 + 0.7 * Noise(s.t, 16, angle * 1.6 + 10, 3) + (dy > 0 ? -0.6 : 0);
                    double d = Sqrt(dx * dx + dy * dy) / radius;
                    if (d > 1) return default;
                    return (s.colors[d < 0.42 ? 6 : d < 0.68 ? 5 : d < 0.88 ? 4 : 3], 1.0);
                });
            Face(Wrap(t, Period), RoundPixel(x), RoundPixel(y), RoundPixel(Max(-1, Min(1, vx / 60))));
            if (full) Particles(t, true);
            double flicker = 0.85 + 0.15 * Noise(t, 22, 0, 9);
            painter.Glow(x + lean * 3, y - 6, 46 * flicker, colors[4], 0.38);
            painter.Glow(x, y - 1, 13, colors[5], 0.35 * flicker);
        }

        private void Tail(double t, double x, double y, double lean, double stretch)
        {
            foreach (var layer in Layers)
            foreach (var f in Tails)
            {
                double h = (f.height + 0.25 * f.height * Noise(t, 9, f.n, 5)) * (1 + stretch);
                double sway = Noise(t, 6, f.n, 40) * 1.5 + lean * h * 0.9;
                double height = h * layer.height;
                for (int row = 0; row <= height; row++)
                {
                    double u = row / Max(1, height);
                    double half = f.width * layer.width * Pow(1 - u, 0.85) * Min(1, (row + 1.5) / 3.5)
                        + Noise(t, 29, row * 0.45, f.n) * 0.5;
                    if (half < 0.3) continue;
                    double cx = x + f.x + sway * u * u * layer.height + Noise(t, 13, row * 0.2, f.n + 7) * u * 1.1;
                    int end = RoundPixel(cx + half), py = RoundPixel(y - 2 - row);
                    for (int px = RoundPixel(cx - half); px <= end; px++) painter.Dot(px, py, heat[layer.tone]);
                }
            }
        }

        private void Face(double t, int x, int y, int look)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int ex = x + side * 2 - (side > 0 ? 0 : 1) + look;
                if (t > 2.2 && t < 2.28)
                {
                    painter.Dot(ex, y, colors[1]);
                    painter.Dot(ex + 1, y, colors[1]);
                    continue;
                }
                for (int k = -1; k <= 1; k++)
                {
                    painter.Dot(ex, y + k, colors[1]);
                    painter.Dot(ex + 1, y + k, colors[1]);
                }
                painter.Dot(ex + (look > 0 ? 1 : 0), y - 1, colors[6]);
            }
            painter.Dot(x + look, y + 3, colors[2]);
            painter.Dot(x - 1 + look, y + 3, colors[2]);
        }

        private void Particles(double t, bool embers)
        {
            if (embers) swarm.Begin(t);
            int key = unchecked(seed * 7 + (embers ? 2 : 1));
            for (int i = 0; i < (embers ? 26 : 30); i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, Period, ref timing);
                double life = embers ? timing.Range(0.8, 1.6) : timing.Range(0.3, 0.6);
                if (age >= life) continue;
                var start = At(Wrap(t - age, Period));
                var r = new PixelFxRandom(key, i);
                if (embers)
                {
                    double phase = r.Range(0, 100);
                    var (x, y) = CritterMotion.Fly(start.x + r.Range(-5, 5), start.y - r.Range(4, 12),
                        r.Range(-20, 20), -r.Range(20, 45), age, -15, 1.6);
                    swarm.Ember(x + Sin(age * 2.3 + phase) * 3 * Min(1, age), y, age, life,
                        colors[4], r.Range(0, 1) < 0.3 ? 2 : 1, phase);
                }
                else
                {
                    var (x, y) = CritterMotion.Fly(start.x + r.Range(-3, 3), start.y - r.Range(0, 4),
                        r.Range(-8, 8), -r.Range(6, 16), age, -40, 2.5);
                    FireDrawing.Puff(painter, x, y, 1 - age / life, r.Range(1.2, 2.6), r.Range(0, 100), heat);
                }
            }
            if (embers) swarm.Draw(painter);
        }
    }
}
