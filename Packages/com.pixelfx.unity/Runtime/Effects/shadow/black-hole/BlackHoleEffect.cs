using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/black-hole.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class BlackHoleEffect
    {
        internal const int Width = 184, Height = 132, OriginX = 92, OriginY = 124;
        internal const float Period = 4;
        private const int CenterY = -70;
        private const double Tau = 2 * PI, Shadow = 13.5, Bend = 17.5, Tilt = -0.14, Inclination = 0.25;
        private static readonly double CosTilt = Cos(Tilt), SinTilt = Sin(Tilt);
        private static readonly double[] Times = BuildTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, stone;
        private readonly int seed;

        internal static Color[] StonePalette() => new Color[]
        {
            new Color32(0x12, 0x0d, 0x1c, 255), new Color32(0x2e, 0x24, 0x40, 255),
            new Color32(0x54, 0x44, 0x68, 255), new Color32(0x85, 0x73, 0x99, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new BlackHoleEffect(timeline).Render;

        private BlackHoleEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            if (timeline.Quality == PixelFxQuality.Full)
                stone = Array.ConvertAll(settings.stonePalette, c => Hex(PixelFxLibrary.Pack(c)));
        }

        private static double[] BuildTimes()
        {
            // Preserve the accumulated JS clock at pixel boundaries, including backward seeks.
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Smooth(double start, double end, double value)
        {
            double k = Max(0, Min(1, (value - start) / (end - start)));
            return k * k * (3 - 2 * k);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, -1, 44, colors[4], 0.12);
                painter.Glow(0, CenterY, 80, colors[4], 0.32);
                painter.Glow(0, CenterY, 46, Mix(colors[6], colors[5], 0.5), 0.45);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                double t = Times[(int)Round(sample * 30) % Times.Length];
                double phase = Tau * 2 * t / Period, pulse = Pow(Max(0, Cos(phase)), 12);
                if (stone != null) DrawPebbles(t);
                DrawDisk(t, phase, pulse);
                if (stone != null)
                {
                    DrawMotes(t);
                    DrawDebris(t);
                }
                FinishShadow(pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }
    }
}
