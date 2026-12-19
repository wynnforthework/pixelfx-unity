using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/curse.js. Body tint adapted from Sprite Fusion's
    // poison aura, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class CurseEffect
    {
        internal const int Width = 112, Height = 124, OriginX = 56, OriginY = 108;
        internal const float Duration = 3.4f;
        private const double SkullY = -60, Stamp = 0.55, Crack = 1.72, Break = 1.98;
        private static readonly double[] Times = FrameTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors, bones;
        private readonly CurseParticles particles;

        internal static Color[] BonePalette() => new Color[]
        {
            new Color32(0x17, 0x0f, 0x26, 255), new Color32(0x4a, 0x3a, 0x6e, 255),
            new Color32(0x7f, 0x6e, 0xa6, 255), new Color32(0xb3, 0xa4, 0xd4, 255),
            new Color32(0xe2, 0xd8, 0xf6, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new CurseEffect(timeline).Render;

        private CurseEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bones = Array.ConvertAll(settings.stonePalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new CurseParticles(settings.seed, colors, bones);
        }

        private static double Smooth(double start, double end, double value)
        {
            double k = Max(0, Min(1, (value - start) / (end - start)));
            return k * k * (3 - 2 * k);
        }

        // Preserve the 120 Hz accumulator at the exact stamp and crack boundaries.
        private static double[] FrameTimes()
        {
            var times = new double[(int)(Duration * 30) + 1];
            double t = 0;
            for (int i = 1; i < times.Length; i++)
            {
                for (int step = 0; step < 4; step++) t += 1.0 / 120;
                times[i] = t;
            }
            return times;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            int frame = Min(Times.Length - 1, (int)Round(seconds * 30));
            double t = Times[frame];
            var transform = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            PixelFxActorMask.Projection projection = default;
            var bounds = mask != null && mask.TryProject(transform, out projection) ? projection.Bounds() : default;
            bool hasBody = bounds.width > 0 && bounds.height > 0;
            if (!hasBody) bounds = new RectInt(-12, -38, 24, 38);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
                particles?.Render(painter, t, true, false, bounds.yMin, bounds.width, bounds.height);
            if (pass != PixelFxRenderPass.Back)
            {
                if (hasBody) DrawBody(projection, bounds, t);
                if (t < Stamp)
                {
                    double q = t / Stamp;
                    painter.Glow(0, SkullY, 14 + 16 * q, colors[5], 0.2 + 0.5 * q);
                    if (q > 0.15) Ring(SkullY, 4 + 30 * (1 - q * q), 1, colors[q > 0.7 ? 5 : q > 0.4 ? 4 : 3]);
                }
                else if (t < Break) DrawSkull(t);
                double shock = (t - Stamp - 0.08) / 0.3;
                if (shock > 0 && shock < 1)
                    Ring(SkullY + 2, 10 + 26 * (1 - Pow(1 - shock, 3)), Max(1, 2.5 * (1 - shock)),
                        colors[6], 1.2 - shock, true);
                particles?.Render(painter, t, false, true, bounds.yMin, bounds.width, bounds.height);
                Flash(frame, Stamp, SkullY, 64, colors[5], 1, 0.35);
                Flash(frame, Stamp, SkullY, 30, White, 1, 0.1);
                Flash(frame, Stamp, bounds.yMin + 12, 40, colors[4], 0.6, 0.5);
                Flash(frame, Break, SkullY, 40, colors[5], 0.5, 0.25);
                if (t >= Stamp + 0.067 && t < Break) ShadeBone();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Flash(int frame, double start, double y, double radius, uint ink, double power, double life)
        {
            // The source decreases lifetime on the same simulation step that creates the light.
            int steps = frame * 4 - (int)Ceiling(start * 120) + 1;
            if (steps <= 0 || steps >= life * 120) return;
            double left = life;
            for (int i = 0; i < steps; i++) left -= 1.0 / 120;
            double q = left / life;
            painter.Glow(0, y, radius * (0.6 + 0.4 * q), ink, power * q * q);
        }

        private void Ring(double y, double radius, double width, uint ink, double alpha = 1, bool whiteEdge = false)
        {
            double inner = radius - width;
            painter.Shade(-radius, y - radius, radius, y + radius, (y, radius, inner, ink, alpha, whiteEdge),
                static (x, row, s) =>
                {
                    double dy = row - s.y, d2 = x * x + dy * dy;
                    if (d2 < s.inner * s.inner || d2 >= s.radius * s.radius) return default;
                    bool bright = s.whiteEdge && Sqrt(d2) > (s.inner + s.radius) * 0.5;
                    return (bright ? White : s.ink, s.alpha);
                });
        }

        private void DrawBody(PixelFxActorMask.Projection projection, RectInt bounds, double t)
        {
            bool dummy = timeline.ActorMask == null && timeline.PreviewActor;
            double flood = Smooth(Stamp + 0.04, Stamp + 0.42, t);
            double ebb = 1 - Smooth(Break + 0.15, Break + 0.75, t);
            bool tint = flood > 0 && ebb > 0;
            if (!dummy && !tint) return;
            double pulse = 0.85 + 0.15 * Sin(t * 9);
            double scan = (t - Stamp) * 1.3 % 1.4;
            int left = Max(-OriginX, bounds.xMin - 1), right = Min(Width - OriginX - 1, bounds.xMax);
            int top = Max(-OriginY, bounds.yMin - 1), bottom = Min(Height - OriginY - 1, bounds.yMax);
            for (int y = top; y <= bottom; y++)
            {
                int row = y - bounds.yMin;
                double u = (double)row / bounds.height;
                if (!dummy && u > flood + 0.06) break;
                bool edge = flood < 1 && Abs(u - flood) < 0.05;
                bool band = flood >= 1 && Abs(u - scan + 0.2) < 0.06;
                for (int x = left; x <= right; x++)
                {
                    var c = projection.Sample(x + 0.5, y + 0.5);
                    if (c.a != 0)
                    {
                        if (dummy) painter.Dot(x, y, Rgb(c.r, c.g, c.b));
                        if (!tint || u > flood + 0.06) continue;
                        double l = (0.299 * c.r + 0.587 * c.g + 0.114 * c.b) / 255;
                        int index = l > 0.72 ? 6 : l > 0.5 ? 5 : l > 0.33 ? 4 : l > 0.18 ? 3 : 2;
                        painter.BlendPixel(x, y, colors[edge ? 7 : band ? 6 : index],
                            edge ? 0.85 : band ? 0.7 * ebb : 0.6 * ebb * pulse);
                    }
                    else if (tint && u <= flood && projection.IsOuterEdge(x + 0.5, y + 0.5))
                    {
                        bool bright = Sin(row * 0.7 - t * 14 + (x - bounds.xMin) * 0.3) > 0.2;
                        painter.Dot(x, y, colors[bright ? 6 : 4], ebb);
                    }
                }
            }
            if (tint) painter.Glow(0, bounds.yMin + bounds.height * 0.45, 30, colors[4], 0.3 * ebb * pulse);
        }
    }
}
