using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/respawn-beam.js. Beam, rings and floor sparks
    // adapted from Sprite Fusion holy-light, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class RespawnBeamEffect : ExplosionParticles
    {
        internal const int Width = 128, Height = 150, OriginX = 64, OriginY = 136;
        internal const float Duration = 2.5f;
        private const int Top = -OriginY;
        private const double Slam = 0.32, Drop = 0.07, Start = Slam + 0.08, Scan = 0.95,
            Done = Start + Scan, Handoff = Done + 0.04, Lift = Done + 0.12;

        private readonly PixelFxTimeline timeline;
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly bool full;
        private readonly double halfWidth;
        private readonly (double Offset, double Frequency, double Width)[] strands =
            new (double, double, double)[6];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new RespawnBeamEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private RespawnBeamEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (White, colors[5], colors[4], colors[3]))
        {
            this.timeline = timeline;
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            halfWidth = timeline.Settings.warpWidth;
            painter.LightStrength = timeline.Settings.glow;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            for (int i = 0; i < strands.Length; i++)
                strands[i] = (PixelFxRandom.At(i, 1) * 1.6 - 0.8, 1 + PixelFxRandom.At(i, 2) * 3, PixelFxRandom.At(i, 3));
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private static double Smooth(double a, double b, double t)
        {
            double k = Clamp((t - a) / (b - a));
            return k * k * (3 - 2 * k);
        }

        private double BeamWidth()
        {
            if (time < Slam - Drop) return 0;
            if (time < Slam) return halfWidth * 0.6;
            if (time < Lift) return halfWidth * (1 + 0.4 * Exp(-(time - Slam) * 10)) * (0.92 + 0.08 * Sin(time * 40));
            return halfWidth * Pow(1 - Clamp((time - Lift) / 0.3), 3);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Back) RefreshBody();
            Advance(seconds);
            painter.Clear();
            double w = BeamWidth();
            if (pass != PixelFxRenderPass.Front) DrawColumn(w);
            if (pass != PixelFxRenderPass.Back)
            {
                timeline.HasReplacement = bodyCount > 0 && time < Handoff;
                DrawFloor();
                DrawScan(w);
                if (time >= Slam && time < Slam + 0.1)
                    painter.Glow(0, -30, 56, White, 0.6 * (1 - (time - Slam) / 0.1));
                // The source draws every particle in front, including the dust.
                if (full) DrawParticles(painter);
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawColumn(double w)
        {
            if (time < Slam)
            {
                double k = Smooth(0, Slam * 0.7, time) * (1 - Smooth(Slam - Drop, Slam, time) * 0.5);
                for (int y = Top; y < -1; y += 2)
                    painter.Dot(0, y + (int)(time * 60) % 2, colors[5], k * (0.35 + 0.65 * (y - Top) / -Top));
                Band(10 - 4 * k, 1, k, true, false);
                painter.Glow(0, -2, 16, colors[4], 0.4 * k);
            }
            if (w <= 0.2) return;
            double end = time < Slam ? Top + (-1 - Top) * Pow(Clamp((time - Slam + Drop) / Drop), 3)
                : -1 - Height * Pow(Clamp((time - Lift) / 0.4), 3);
            double writing = Smooth(Start - 0.05, Start + 0.1, time) * (1 - Smooth(Done, Lift, time));
            double fill = 0.2 - 0.1 * writing, core = 1 - Smooth(Slam + 0.06, Start + 0.08, time);
            int frame = (int)(time * 30);
            for (int x = (int)Floor(-w); x <= Ceiling(w); x++)
            {
                double u = (x + 0.5) / w, q = Abs(u);
                if (q > 1) continue;
                if (q > 0.86)
                {
                    for (int y = Top; y <= end; y++)
                        painter.Dot(x, y, q > 0.94 && PixelFxRandom.At(x, y, frame) < 0.7 ? White : colors[5]);
                }
                else if (q < 0.7 * core)
                {
                    for (int y = Top; y <= end; y++)
                    {
                        bool hot = q < 0.35 * core;
                        if (hot && full)
                            foreach (var s in strands)
                                if (Abs(u - s.Offset * 0.6 - 0.05 * Sin(time * s.Frequency * 3 + y * 0.05)) < 0.04)
                                {
                                    hot = false;
                                    break;
                                }
                        painter.Dot(x, y, hot ? White : q < 0.5 * core ? colors[6] : colors[5]);
                    }
                }
                else
                {
                    // Strand opacity is constant along a column until the next frame.
                    double alpha = fill * (1.2 - q);
                    uint ink = colors[4];
                    if (full)
                        foreach (var s in strands)
                            if (Abs(u - s.Offset - 0.06 * Sin(time * s.Frequency + s.Offset * 7)) < 0.045 + 0.03 * s.Width)
                            {
                                ink = colors[5];
                                alpha = 0.55 - 0.25 * writing;
                                break;
                            }
                    for (int y = Top; y <= end; y++) painter.BlendPixel(x, y, ink, alpha);
                }
            }
            if (end > Top + 24)
            {
                painter.GlowLine(-w, Top + 24, -w, end, 6, colors[4], 0.3);
                painter.GlowLine(w, Top + 24, w, end, 6, colors[4], 0.3);
            }
            painter.Glow(0, -5, w * 1.5 + 6, colors[5], 0.45);
        }

        private void DrawFloor()
        {
            double t = (time - Slam) / 0.45;
            if (t > 0 && t < 1)
            {
                double rx = 14 + 18 * (1 - Pow(1 - t, 3)), ry = 3 + 1.5 * t;
                painter.Shade(-rx, 0.5 - ry, rx, 0.5 + ry, (rx, ry, t, colors), static (x, y, s) =>
                {
                    double dx = x / s.rx, dy = (y - 0.5) / s.ry, d = Sqrt(dx * dx + dy * dy);
                    if (d > 1) return default;
                    return (d < 0.4 ? White : s.colors[d < 0.7 ? 6 : 5], (1 - s.t) * 1.4 * (1 - d * d));
                });
                painter.Glow(0, -2, rx * 1.3, colors[5], 0.5 * (1 - t));
            }
            for (int i = 0; i < 2; i++)
            {
                double k = (time - Slam - 0.08 * i) / 0.5;
                if (k > 0 && k < 1)
                    Band(8 + (i == 0 ? 34 : 22) * (1 - Pow(1 - k, 3)), Max(1, 3 * (1 - k)), 1.15 - k, false, k < 0.15);
            }
        }

        private void Band(double radius, double thickness, double alpha, bool farOnly, bool hot)
        {
            int samples = (int)Ceiling(radius * Tau * 1.2);
            for (int j = 0; j < samples; j++)
            {
                double angle = j / (double)samples * Tau, x = Cos(angle), y = Sin(angle);
                if (farOnly && y >= 0) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint ink = u < 0.15 ? (hot ? White : colors[6]) : colors[u < 0.4 ? 5 : u < 0.7 ? 4 : 3];
                    painter.Dot(x * (radius - offset), y * (radius - offset) * 0.2, ink, alpha * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
