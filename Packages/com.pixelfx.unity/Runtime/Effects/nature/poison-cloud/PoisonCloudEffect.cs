using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/poison-cloud.js and core/particles.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class PoisonCloudEffect : PixelFxSampledEffect
    {
        internal const int Width = 256, Height = 100, OriginX = 128, OriginY = 86;
        internal const double Period = 4;
        internal const float DefaultSpread = 1, MinSpread = 0.25f, MaxSpread = 1.125f;
        private readonly double extent;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new PoisonCloudEffect(timeline).Render;

        private PoisonCloudEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            extent = 96.0 * timeline.Settings.poisonSpread;
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Front)
            {
                double pulse = 0.85 + 0.15 * Sin(Tau * t * 2 / Period);
                for (double x = -extent; x <= extent; x += 22)
                    painter.Glow(x, -3, 30, colors[5], 0.14 * pulse * (1 - Abs(x) / (extent * 1.3)));
                for (int i = 0; i < 6; i++)
                {
                    var rng = new PixelFxRandom(seed, i, 7);
                    double x = Sin(Tau * t / Period + rng.Range(0, Tau)) * extent * rng.Range(0.2, 0.7)
                        + rng.Range(-0.3, 0.3) * extent;
                    double k = 0.6 + 0.4 * Sin(Tau * t * 3 / Period + i);
                    painter.Glow(x, -rng.Range(4, 10), rng.Range(14, 22), colors[6], 0.2 * k);
                }
                Sheet(t / Period, 0, 36, 0.84, 0.46, 4, 2);
                if (full) Sheet(t / Period, 1, 26, 0.96, 0.5, 8, 2);
            }
            if (pass == PixelFxRenderPass.Back) return;
            if (full) Plumes(t, seed * 7 + 2);
            Sheet(t / Period, 2, 16, 1.04, 0.56, 8, 3);
            if (full) Specks(t, seed * 11 + 5);
            painter.Glow(0, -6, extent * 0.9, colors[5], 0.1);
        }

        private readonly struct Tongue
        {
            internal readonly int Direction;
            internal readonly double Phase, X, Height;

            internal Tongue(int direction, double phase, double extent, int height)
            {
                Direction = direction;
                Phase = phase;
                X = direction * extent * (0.3 + 0.82 * phase);
                Height = height * (0.75 - 0.45 * phase);
            }
        }

        private readonly Tongue[] tongues = new Tongue[6];

        private void Sheet(double phase, int index, int height, double width, double opacity, int flow, int count)
        {
            int dim = 2 - index;
            int n = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < count; i++)
            {
                double q = (phase + (double)i / count + index * 0.17 + (side > 0 ? 0.5 / count : 0)) % 1;
                tongues[n++] = new Tongue(side, q, extent, height);
            }

            int limit = (int)Ceiling(extent * 1.25);
            for (int x = -limit; x <= limit; x++)
            {
                double px = x + 0.5, ax = Abs(px), envelope = 1 - Smooth(0.5, 1, ax / (extent * width));
                double noise = SciFiNoise.TileNoise(ax * 0.07 - phase * flow, index * 3.7, flow, 0, seed + index);
                double h = height * envelope * (0.55 + 0.45 * noise);
                for (int i = 0; i < n; i++)
                {
                    ref var g = ref tongues[i];
                    double behind = g.Direction * (g.X - px);
                    if (behind < -1.5 || behind > 30) continue;
                    h = Max(h, g.Height * Sqrt(Max(0, 1 - behind / 30)) * Smooth(-1.5, 1.5, behind) *
                        (1 - Smooth(0.75, 1, g.Phase)));
                }
                if (h < 0.6) continue;
                int top = -RoundPixel(h);
                double u = x * 0.05 - phase * flow * (x < 0 ? -1 : 1);
                for (int y = top; y <= 1; y++)
                {
                    double v = Unit(-y / h);
                    double streak = 0.7 + 0.3 * SciFiNoise.TileNoise(u, y * 0.55, flow, 0, seed + 9 + index);
                    double level = v - (streak - 0.7) * 0.6;
                    int shade = y == top ? 4 : level < 0.16 ? 6 : level < 0.42 ? 5 : level < 0.68 ? 4 : 3;
                    painter.BlendPixel(x, y, colors[shade - dim], opacity * (y == top ? 0.65 : (0.6 + 0.4 * (1 - v)) * streak));
                }
            }
            for (int i = 0; i < n; i++) Curl(tongues[i], dim, opacity);
        }

        private void Curl(Tongue g, int dim, double opacity)
        {
            double k = PixelFxFalloff.HalfSine(g.Phase);
            if (k < 0.15 || g.Height < 4) return;
            double r = 1.8 + g.Height * 0.22, cx = g.X - g.Direction * r * 0.6, cy = -g.Height * 0.72;
            double spin = -g.Direction * g.Phase * Tau * 2.2;
            for (double a = 0; a < 4.6; a += 0.1)
            {
                double radius = r * (1 - a * 0.12), cs = g.Direction * Cos(spin + a), sn = Sin(spin + a);
                double px = cx + cs * radius, py = cy + sn * radius, w = 1.6 * (1 - a / 6);
                for (double d = -w; d <= w; d += 0.8)
                    painter.BlendPixel(px + cs * d, py + sn * d, colors[(d > w * 0.4 ? 5 : 4) - dim],
                        opacity * 0.75 * k * (1 - a / 5.5));
            }
        }

        private void Plumes(double t, int key)
        {
            for (int i = 0; i < 5; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(2.4, 3.2);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double u = age / life, x0 = rng.Range(-0.55, 0.55) * extent, rise = rng.Range(13, 19);
                double length = rng.Range(34, 48), phase = rng.Range(0, Tau), amp = rng.Range(3, 5);
                double head = 14 + rise * age, tail = Max(10, head - length);
                double fade = Smooth(0, 0.15, u) * (1 - Smooth(0.5, 1, u));
                for (double h = tail; h <= head; h += 0.7)
                {
                    double s = (h - tail) / Max(1, head - tail), twist = Cos(h * 0.22 + age * 2.4 + phase);
                    double w = 0.6 + 2.2 * Abs(twist) * (1 - s * 0.5);
                    double x = x0 + amp * Sin(h * 0.12 + age + phase) * (0.4 + s);
                    double alpha = fade * Sin(PI * Min(1, s * 1.2)) * 0.32;
                    for (double o = -w; o <= w; o++)
                        painter.BlendPixel(x + o, -h, colors[(twist > 0 ? 5 : 2) + (Abs(o) < w * 0.5 ? 1 : 0)], alpha);
                }
            }
        }

        private void Specks(double t, int key)
        {
            for (int i = 0; i < 30; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(t, ref timing), life = timing.Range(1.5, 2.6);
                if (age >= life) continue;
                var rng = new PixelFxRandom(key, i);
                double u = age / life, side = rng.Range(0, 1) < 0.5 ? -1 : 1;
                double x = side * (rng.Range(0.05, 0.7) * extent + age * rng.Range(6, 14));
                double y = -rng.Range(2, 20) - Sin(age * rng.Range(1.5, 3) + rng.Range(0, Tau)) * 2;
                double a = Min(1, u * 5) * Min(1, (1 - u) * 3) * (0.6 + 0.4 * Sin(age * rng.Range(6, 10) + rng.Range(0, Tau)));
                if (a < 0.1) continue;
                painter.Dot(x, y, colors[a > 0.7 ? 7 : 6], a * 1.3);
                painter.Glow(x, y, 4, colors[6], 0.3 * a);
            }
        }
    }
}
