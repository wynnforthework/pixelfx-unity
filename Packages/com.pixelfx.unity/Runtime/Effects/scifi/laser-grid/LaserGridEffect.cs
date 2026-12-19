using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/laser-grid.js. Beam adapted from Sprite Fusion energy,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class LaserGridEffect
    {
        internal const int Width = 128, Height = 84, OriginX = 64, OriginY = 76, Period = 3;
        private const double Tau = 2 * PI;
        private const int Post = 48, Inner = Post - 4, Top = -64;
        private static readonly double[] Times = BuildTimes();
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, metal;
        private readonly int seed;
        private readonly SciFiLoopParticles particles;
        private readonly Beam[] beams = new Beam[5];

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new LaserGridEffect(timeline).Render;

        private LaserGridEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality != PixelFxQuality.Full) return;
            particles = new SciFiLoopParticles(Period, (White, colors[6], colors[4], colors[3]));
            ScheduleSparks();
        }

        private static double[] BuildTimes()
        {
            // Keep the same side of pixel boundaries as the upstream accumulated 30 Hz clock.
            var times = new double[Period * 30];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double SweepX(double t, int side) =>
            side * (34 - 68 * (0.5 - 0.5 * Cos(Tau * (t / Period) + (side > 0 ? 0 : 1.9))));

        private void ScheduleSparks()
        {
            var rng = new PixelFxRandom(seed);
            for (int i = 0; i < 36; i++)
            {
                double born = (i / 36.0) * Period + rng.Range(0, 0.05);
                int side = i % 2 == 0 ? -1 : 1;
                double x = SweepX(born, side);
                int direction = SweepX(born + 0.02, side) < x ? -1 : 1;
                double angle = -PI / 2 - direction * rng.Range(0.2, 1.1);
                particles.Spark(born, x, -1, Cos(angle) * rng.Range(50, 140),
                    Sin(angle) * rng.Range(50, 140), rng.Range(0.2, 0.45));
                if (i % 4 == 0)
                    particles.Smoke(born, x, -2, rng.Range(-4, 4), -rng.Range(6, 14),
                        rng.Range(0.8, 1.2), Hex(0x3a2a30), rng.Range(1.6, 2.4));
            }
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength)
        {
            painter.Clear();
            double t = Times[(int)Round(seconds * 30) % Times.Length], phase = t / Period;
            beams[0] = Beam.Horizontal(-14 + 8 * Sin(Tau * phase));
            beams[1] = Beam.Horizontal(-31 + 12 * Sin(Tau * 2 * phase + 1.3));
            beams[2] = Beam.Horizontal(-48 + 9 * Sin(Tau * phase + 3.6));
            beams[3] = new Beam(-Inner, Top + 6, SweepX(t, -1), 0);
            beams[4] = new Beam(Inner, Top + 6, SweepX(t, 1), 0);

            DrawFloor(t);
            if (particles != null) DrawHaze(phase);
            DrawPost(-1);
            DrawPost(1);
            foreach (var beam in beams) DrawBeam(beam, t);
            if (particles != null) DrawDust(phase);
            for (int i = 0; i < beams.Length; i++)
            for (int j = i + 1; j < beams.Length; j++)
                DrawCrossing(beams[i], beams[j]);
            for (int i = 3; i < beams.Length; i++)
            {
                double x = beams[i].X1;
                painter.Dot(x, -1, White);
                painter.Dot(x - 1, 0, colors[6]);
                painter.Dot(x + 1, 0, colors[6]);
                painter.Glow(x, -1, 10, colors[4], 0.55);
                painter.Glow(x, -1, 4, White, 0.35);
            }
            particles?.Draw(painter, t, -62, -80, 62, 7);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawFloor(double t)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 14; k++)
            {
                double x = SweepX(t - k * 0.025, side);
                uint ink = k < 2 ? White : k < 5 ? colors[6] : k < 9 ? colors[4] : colors[3];
                painter.Dot(x, 0, ink, 1 - k / 14.0);
                painter.Dot(x, 1, colors[3], 0.6 - k / 24.0);
            }
            for (int x = -40; x <= 40; x += 20) painter.Glow(x, -2, 20, colors[3], 0.12);
        }

        private void DrawPost(int side)
        {
            int left = side * Post - 4, lens = side * Inner;
            for (int y = Top + 4; y < 0; y++)
            {
                double glint = 0;
                for (int i = 0; i < 3; i++)
                {
                    double d = (y - beams[i].Y0) / 2.5;
                    glint = Max(glint, Exp(-d * d));
                }
                for (int i = 0; i < 8; i++)
                {
                    uint ink = metal[i == 0 || i == 7 ? 0 : i == 1 ? 4 : i == 4 ? 1 : i == 6 ? 2 : 3];
                    if (i == (side < 0 ? 6 : 1) && glint > 0.35)
                        ink = glint > 0.75 ? colors[5] : colors[3];
                    painter.Dot(left + i, y, ink);
                }
            }
            for (int y = Top + 12; y < -4; y += 9) painter.Dot(left + 3, y, metal[5]);
            for (int y = Top; y < Top + 10; y++)
            for (int i = -1; i < 9; i++)
            {
                bool rim = i == -1 || i == 8 || y == Top || y == Top + 9;
                painter.Dot(left + i, y, metal[rim ? 0 : y == Top + 1 ? 5 : i < 3 ? 4 : 2]);
            }
            painter.Dot(lens, Top + 6, White);
            painter.Dot(lens, Top + 5, colors[5]);
            painter.Dot(lens, Top + 7, colors[4]);
            for (int i = -3; i < 11; i++)
            {
                bool rim = i == -3 || i == 10;
                painter.Dot(left + i, -2, metal[rim ? 0 : 4]);
                painter.Dot(left + i, -1, metal[rim ? 0 : 2]);
                painter.Dot(left + i, 0, metal[1]);
            }

            // Carriages follow the rounded beam heights along the inside rails.
            for (int k = 0; k < 3; k++)
            {
                int y = (int)Floor(beams[k].Y0 + 0.5);
                for (int row = -2; row <= 2; row++)
                for (int i = 0; i < 4; i++)
                {
                    bool rim = Abs(row) == 2 || i == (side < 0 ? 3 : 0);
                    painter.Dot(left + (side < 0 ? 5 : -1) + i, y + row, metal[rim ? 0 : row < 0 ? 5 : 3]);
                }
                painter.Dot(lens, y, White);
                painter.Glow(lens, y, 7, colors[4], 0.55);
            }
            painter.Glow(lens, Top + 6, 8, colors[4], 0.55);
        }
    }
}
