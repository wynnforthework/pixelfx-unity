using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Port of Patch PixelFX 5294518. Particle recipes adapt Sprite Fusion's
    // explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FlamethrowerEffect
    {
        internal const int Width = 184, Height = 104, OriginX = 30, OriginY = 60;
        internal const float Duration = (float)Period;
        private const double Period = 1.6, Cough = 0.55, Reach = 112, Speed = 280;
        private const int Surges = 5;
        private static readonly uint[] Pilot = { Hex(0x1b2a8a), Hex(0x3a62e0), Hex(0xa8d4ff) };
        private static readonly int[] StreamHeat = { 0, 2, 4, 6, 7 };

        private readonly PixelPainter painter;
        private readonly uint[] heat;
        private readonly uint glow, smokeInk;
        private readonly bool full;
        private readonly int seed;

        private FlamethrowerEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.25);
            smokeInk = Mix(Hex(0x2a2430), heat[7], 0.3);
            full = timeline.Quality == PixelFxQuality.Full;
            seed = settings.seed;
            if (full) InitParticles();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new FlamethrowerEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        private void Render(byte[] pixels, double sample)
        {
            double time = sample >= 0 && sample < Period ? sample : Wrap(sample);
            painter.Clear();
            if (full) DrawTipParticles(time);
            DrawLicks(time);
            DrawStream(time);
            double pilotFlow = Flow(time);
            DrawPilot(pilotFlow);
            if (full)
            {
                DrawDrops(time);
                DrawCough(time);
            }
            painter.Glow(2, 0, 34 * pilotFlow, glow, 0.8 * pilotFlow);
            painter.Glow(2, 0, 9, Pilot[2], 0.45 * pilotFlow);
            for (int d = 8; d <= Reach; d += 8)
                painter.Glow(d, Center(d, time), 12 + d * 0.16, glow, 0.3 * Flow(time - d / Speed));
            painter.Glow(Reach, Center(Reach, time) - 10, 52, glow, 0.34 * Flow(time - Reach / Speed));
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawLicks(double time)
        {
            double phase = time / Period;
            for (int i = 0; i < 13; i++)
            {
                int stream = unchecked((seed * 3 + i) * 19);
                double p = (i * 0.618 + phase) % 1, x = 10 + p * (Reach - 14), u = x / Reach;
                double k = Flow(time - x / Speed);
                if (k < 0.35) continue;
                double height = (2 + 11 * u) * (0.55 + 0.6 * (0.5 + 0.5 * NoiseAt(time, 5, stream + 1)))
                    * k * Min(1, (1 - p) * 6);
                Tongue(painter, x, Center(x, time) - JetWidth(x, time) * 0.6, height,
                    1.1 + 1.6 * u, -height * 0.55, time, stream, heat, HotLayers, Period);
            }
        }

        private void DrawStream(double time)
        {
            double phase = time / Period;
            for (int x = 0; x <= Reach; x++)
            {
                double center = Center(x, time);
                double width = JetWidth(x, time) * (1 + 0.15 * PeriodicNoise(x * 0.4 - phase * 24, 24, seed + 4));
                if (width < 0.4) continue;
                int surge = ((x * 0.035 - phase * Surges) % 1 + 1) % 1 < 0.12 ? 1 : 0;
                for (int y = (int)Floor(center - width - 1); y <= Ceiling(center + width + 1); y++)
                {
                    double q = Abs(y + 0.5 - center) / width;
                    if (q > 1.15) continue;
                    int level = q < 0.3 ? 0 : q < 0.55 ? 1 : q < 0.78 ? 2 : q < 1 ? 3 : 4;
                    if (x > Reach * 0.45 && q < 0.55) level++;
                    level = Max(0, Min(4, level - surge));
                    if (level == 4 && PeriodicNoise(x * 0.5 + y * 7.3 - phase * 40, 40, seed + 6) < 0) continue;
                    painter.Dot(x, y, heat[StreamHeat[level]]);
                }
                if (width <= 1.2) continue;
                for (int i = 0; i < 2; i++)
                {
                    double a = x * 0.22 - phase * PI * 2 * 9 + i * PI;
                    double c = Cos(a);
                    if (c > -0.1)
                        painter.Dot(x, center + Sin(a) * width * 0.55, heat[c > 0.55 ? 0 : 1]);
                }
            }
        }

        private void DrawPilot(double flow)
        {
            for (int x = 0; x < 6; x++)
            for (int y = -2; y <= 2; y++)
                if (Abs(y) <= 2 - x * 0.3)
                    painter.Dot(x, y, Pilot[y == 0 ? (x < 2 ? 2 : 1) : 0]);
            painter.Circle(1, 0, 1.6 * flow, White);
        }

        private double Center(double x, double time)
        {
            double u = x / Reach;
            return 5 * Pow(u, 2) + NoiseAt(time, 1.2, seed + 9, x * 0.02) * 2.2 * Pow(u, 1.5);
        }

        private static double JetWidth(double x, double time) => (2.1 + 5 * Pow(x / Reach, 0.7)) * Flow(time - x / Speed);
        private static double Wrap(double time) => (time % Period + Period) % Period;
        private static double NoiseAt(double time, double rate, int stream, double offset = 0) =>
            LoopNoise(time, rate, stream, Period, offset);

        private static double Flow(double time)
        {
            double phase = Wrap(time);
            return 1 - Smooth(Cough, Cough + 0.04, phase) * (1 - Smooth(Cough + 0.1, Cough + 0.16, phase))
                + 0.25 * Exp(-Pow((phase - Cough - 0.2) / 0.05, 2));
        }

        private static double Smooth(double start, double end, double time)
        {
            double u = Max(0, Min(1, (time - start) / (end - start)));
            return u * u * (3 - 2 * u);
        }
    }
}
