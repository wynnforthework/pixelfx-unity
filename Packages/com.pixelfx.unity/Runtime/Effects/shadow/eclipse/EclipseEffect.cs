using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/eclipse.js, shadow/_lib.js and core/particles.js. See NOTICE.txt.
    internal sealed class EclipseEffect
    {
        internal const int Width = 160, Height = 144, OriginX = 80, OriginY = 72;
        internal const float Period = 4;
        private const double Radius = 19, BeadAngle = -0.72, Tau = 2 * PI;
        private static readonly Streamer[] Streamers = BuildStreamers();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, pearl;
        private readonly int seed;
        private readonly bool full;

        internal static Color[] PearlPalette() => new Color[]
        {
            new Color32(0x5a, 0x4f, 0x8a, 255), new Color32(0xa9, 0x9b, 0xe0, 255),
            new Color32(0xe6, 0xde, 0xfa, 255), new Color32(0xff, 0xfa, 0xf2, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new EclipseEffect(timeline).Render;

        private EclipseEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            pearl = Array.ConvertAll(settings.glowPalette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private struct Streamer
        {
            internal double Angle, Length, Curl, Phase;
            internal int Frequency;
        }

        // The source seeds the stars per variant but keeps the same corona around every moon.
        private static Streamer[] BuildStreamers()
        {
            var rays = new Streamer[30];
            for (int i = 0; i < rays.Length; i++)
            {
                double spread = (PixelFxRandom.At(i, 1) - 0.5) * (PixelFxRandom.At(i, 2) < 0.7 ? 1.3 : 3.1);
                double angle = (i % 2 == 0 ? PI : 0) + spread;
                rays[i] = new Streamer
                {
                    Angle = angle,
                    Length = (10 + PixelFxRandom.At(i, 3) * 28) * (0.45 + 0.75 * Abs(Cos(angle))),
                    Curl = (PixelFxRandom.At(i, 4) - 0.5) * 0.00018,
                    Frequency = 1 + i % 3,
                    Phase = PixelFxRandom.At(i, 5) * Tau
                };
            }
            return rays;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = seconds % Period;
            double phase = Tau * t / Period, pulse = 1 + 0.08 * Sin(phase);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                if (full) DrawStars(t);
                painter.Glow(0, 0, 72 * pulse, colors[4], 0.38);
                painter.Glow(0, 0, 46 * pulse, pearl[1], 0.34);
                if (full) DrawStreamers(t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawMoon(phase, pulse);
                DrawBead(0.75 + 0.25 * Sin(2 * phase + 1));
                DrawHalo(pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawStars(double t)
        {
            for (int i = 0; i < 26; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                double birth = clock.Range(0, Period), life = clock.Range(1.2, 2.6);
                double age = ((t - birth) % Period + Period) % Period;
                if (age >= life) continue;

                var position = new PixelFxRandom(seed, i);
                double x = position.Range(-78, 78), y = position.Range(-70, 70);
                if (x * x + y * y < (Radius + 22) * (Radius + 22)) continue;
                double k = Sin(PI * age / life);
                painter.Dot(x, y, k > 0.7 ? White : pearl[1], k * 1.2);
                if (k <= 0.85 || position.Range(0, 1) >= 0.4) continue;
                painter.Dot(x - 1, y, pearl[0], 0.8);
                painter.Dot(x + 1, y, pearl[0], 0.8);
            }
        }

        private void DrawStreamers(double t)
        {
            foreach (var ray in Streamers)
            {
                double length = ray.Length * (1 + 0.18 * Sin(Tau * ray.Frequency * t / Period + ray.Phase));
                for (double d = 4; d <= length; d += 0.5)
                {
                    double u = d / length, angle = ray.Angle + ray.Curl * d * d, r = Radius + 1 + d;
                    painter.Dot(Cos(angle) * r, Sin(angle) * r, u < 0.3 ? pearl[2] : u < 0.65 ? pearl[1] : colors[5],
                        u < 0.75 ? 1 : (1 - u) * 4);
                }
                double c = Cos(ray.Angle), s = Sin(ray.Angle), end = Radius + length * 0.6;
                painter.GlowLine(c * (Radius + 4), s * (Radius + 4), c * end, s * end, 3, pearl[1], 0.12);
            }
        }

        private void DrawMoon(double phase, double pulse)
        {
            int extent = (int)Radius + 10;
            for (int row = -extent; row < extent; row++)
            for (int col = -extent; col < extent; col++)
            {
                double x = col + 0.5, y = row + 0.5, r = Sqrt(x * x + y * y);
                if (r > Radius + 9 * pulse) continue;
                if (r < Radius - 0.5)
                {
                    painter.Dot(col, row, r > Radius - 2.2 && x < -Radius * 0.45 ? colors[1] : colors[0]);
                    continue;
                }
                if (r < Radius + 0.9)
                {
                    painter.Dot(col, row, pearl[3]);
                    continue;
                }

                double a = Atan2(y, x), edge = (r - Radius) / (9 * pulse);
                double streak = 0.55 + 0.3 * Cos(a * 23 + Sin(a * 5) * 2) + 0.15 * Cos(a * 41 - phase);
                double intensity = Pow(1 - edge, 2.2) * streak * (0.75 + 0.4 * Abs(Cos(a)));
                if (intensity < 0.1) continue;
                uint ink = intensity > 0.72 ? pearl[2] : intensity > 0.42 ? pearl[1] : colors[intensity > 0.22 ? 5 : 4];
                painter.Dot(col, row, ink);
                if (intensity > 0.45 && ((col + row) & 1) == 0) painter.Light(col, row, ink, 0.2 * intensity);
            }
        }

        private void DrawBead(double k)
        {
            double bx = Cos(BeadAngle) * (Radius + 0.4), by = Sin(BeadAngle) * (Radius + 0.4);
            for (int i = 0; i < 8; i++)
            {
                double angle = i * PI / 4 + 0.12, c = Cos(angle), s = Sin(angle);
                double length = (i % 2 == 0 ? 22 : 7) * k * (i == 1 || i == 5 ? 1.6 : 1);
                for (double d = 1; d <= length; d += 0.5)
                {
                    double u = d / length, x = bx + c * d, y = by + s * d;
                    if (x * x + y * y < (Radius - 0.5) * (Radius - 0.5)) break;
                    painter.Dot(x, y, u < 0.35 ? White : u < 0.7 ? pearl[2] : pearl[1], u < 0.5 ? 1 : (1 - u) * 2.2);
                }
            }
            painter.Circle(bx, by, 3 * k, pearl[2]);
            painter.Circle(bx, by, 2.2 * k, pearl[3]);
            painter.Circle(bx, by, 1.4, White);
            painter.Glow(bx, by, 46 * k, pearl[2], 0.8 * k);
            painter.Glow(bx, by, 14, White, 0.8);
        }

        private void DrawHalo(double pulse)
        {
            const double inner = Radius - 0.5, outer = Radius + 16, dark = Radius - 0.6;
            for (int row = -(int)outer; row < outer; row++)
            for (int col = -(int)outer; col < outer; col++)
            {
                double x = col + 0.5, y = row + 0.5, d2 = x * x + y * y;
                // Keep the moon opaque under the bead and the outer corona.
                if (d2 < dark * dark) painter.ClearLight(col, row);
                if (d2 < inner * inner || d2 >= outer * outer) continue;
                double f = 1 - (Sqrt(d2) - inner) / (outer - inner);
                painter.Light(col, row, pearl[2], f * f * (0.35 * pulse));
            }
        }
    }
}
