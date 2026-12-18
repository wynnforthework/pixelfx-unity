using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/energy-core.js. Energy orb adapted from
    // Sprite Fusion, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class EnergyCoreEffect
    {
        internal const int Width = 112, Height = 100, OriginX = 56, OriginY = 88;
        internal const double Period = 2.4;
        private const double Tau = 2 * PI, Slot = 0.1, CoreRadius = 11, CageRadius = 24;
        private const int CenterY = -36, Top = -64, Bottom = -9;
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private static readonly double[] Beats = { 0.05, 0.25, 1.25, 1.45 };
        private static readonly (double X, double Z)[] Bars = BuildBars();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelPainter center;
        private readonly uint[] colors, metal;
        private readonly int seed;
        private readonly SciFiArc filament;
        private readonly List<(int Slot, SciFiArc Path, SciFiArc Fork)> arcs;
        private readonly SciFiLoopParticles particles;

        internal static Color[] MetalPalette() => new Color[]
        {
            new Color32(0x0e, 0x0d, 0x14, 255), new Color32(0x1e, 0x1c, 0x27, 255),
            new Color32(0x31, 0x2e, 0x3e, 255), new Color32(0x4b, 0x47, 0x59, 255),
            new Color32(0x6f, 0x6a, 0x82, 255), new Color32(0x9d, 0x98, 0xb0, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new EnergyCoreEffect(timeline).Render;

        private EnergyCoreEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            center = painter.Offset(0, CenterY);
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            metal = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            if (timeline.Quality != PixelFxQuality.Full) return;

            filament = new SciFiArc(3);
            arcs = new List<(int, SciFiArc, SciFiArc)>(28);
            particles = new SciFiLoopParticles(Period, (White, colors[6], colors[5], colors[4]));
            ScheduleDischarges();
        }

        private static double[] BuildFrameTimes()
        {
            // Match renderFrames' repeated additions, including the side of each
            // 0.1 s discharge and 15 Hz filament boundary, even on reverse seeks.
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static (double X, double Z)[] BuildBars()
        {
            var bars = new (double, double)[6];
            for (int i = 0; i < bars.Length; i++)
            {
                double angle = i / 6.0 * Tau + PI / 6;
                bars[i] = (CageRadius * Sin(angle), Cos(angle));
            }
            return bars;
        }

        private static double Since(double t, double start) => ((t - start) % Period + Period) % Period;

        private static double Pulse(double t)
        {
            double peak = 0;
            for (int i = 0; i < Beats.Length; i++)
            {
                double age = Since(t, Beats[i]);
                double level = age < 0.03 ? age / 0.03 : Exp(-(age - 0.03) / 0.12);
                peak = Max(peak, (i % 2 == 0 ? 1 : 0.5) * level);
            }
            return peak;
        }

        private void ScheduleDischarges()
        {
            var rng = new PixelFxRandom(seed);
            // Upstream selects the four bars with z > -0.2, in angular order.
            var targets = Array.FindAll(Bars, bar => bar.Z > -0.2);
            for (int slot = 0; slot < (int)Round(Period / Slot); slot++)
            {
                double born = slot * Slot;
                bool hot = Since(born, Beats[0]) < 0.16 || Since(born, Beats[2]) < 0.16;
                if (!hot && rng.Range(0, 1) >= 0.4) continue;
                for (int n = 0; n < (hot ? 2 : 1); n++)
                {
                    double x = targets[(int)rng.Range(0, targets.Length)].X, y = rng.Range(Top + 8, Bottom - 6);
                    double angle = Atan2(y - CenterY, x);
                    double sx = Cos(angle) * CoreRadius, sy = CenterY + Sin(angle) * CoreRadius;
                    var path = new SciFiArc();
                    path.Build(ref rng, sx, sy, x - Sign(x) * 1.5, y, 0.3);
                    var fork = rng.Range(0, 1) < 0.5 ? null : BuildFork(ref rng, path);
                    arcs.Add((slot, path, fork));
                    for (int i = 0; i < 5; i++)
                    {
                        double a = Atan2(y - sy, x - sx) + PI + rng.Range(-1.2, 1.2), speed = rng.Range(60, 170);
                        particles.Spark(born, x, y, Cos(a) * speed, Sin(a) * speed - 40, rng.Range(0.2, 0.5));
                    }
                }
            }
            for (int beat = 0; beat < Beats.Length; beat += 2)
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = rng.Range(0, Tau), speed = rng.Range(40, 110), life = rng.Range(0.25, 0.5);
                    int index = (int)rng.Range(0, 3);
                    particles.Mote(Beats[beat] + 0.02, Cos(a) * CoreRadius, CenterY + Sin(a) * CoreRadius,
                        Cos(a) * speed, Sin(a) * speed, life, index == 0 ? White : colors[7 - index], 0.7);
                }
            }
        }

        private static SciFiArc BuildFork(ref PixelFxRandom rng, SciFiArc path)
        {
            int i = 1 + (int)rng.Range(0, path.Count - 2);
            var start = path[i];
            var prev = path[i - 1];
            double a = Atan2(start.Y - prev.Y, start.X - prev.X)
                + (rng.Range(0, 1) < 0.5 ? -1 : 1) * 0.9 * rng.Range(0.4, 1);
            double length = 7 * rng.Range(0.4, 1);
            var fork = new SciFiArc(3);
            fork.Build(ref rng, start.X, start.Y, start.X + Cos(a) * length, start.Y + Sin(a) * length, 0.35);
            return fork;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength, PixelFxRenderPass pass)
        {
            double t = FrameTimes[(int)Round(sample * 30) % FrameTimes.Length], pulse = Pulse(t);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawHoop(Bottom, false, pulse);
                DrawHoop(Top, false, pulse);
                DrawBars(false, pulse);
                DrawOrbits(t, false, pulse);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawPlinth(t, pulse);
                DrawCore(t, pulse);
                DrawOrbits(t, true, pulse);
                DrawBars(true, pulse);
                DrawHoop(Bottom, true, pulse);
                DrawHoop(Top, true, pulse);
                DrawCap(pulse);
                if (arcs != null) DrawDischarges(t);
                DrawShockRings(t);
                particles?.Draw(painter, t, -54, -98, 54, 11);
                painter.Glow(0, CenterY, 46, colors[4], 0.2 + 0.3 * pulse);
                painter.Glow(0, CenterY, 9, White, 0.35 + 0.4 * pulse);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawDischarges(double t)
        {
            int slot = (int)Floor(t / Slot);
            double k = 1 - (t - slot * Slot) / Slot;
            foreach (var arc in arcs)
            {
                if (arc.Slot != slot) continue;
                arc.Path.Draw(painter, colors[2], colors[5], colors[4], k, 1);
                arc.Fork?.Draw(painter, colors[2], colors[5], colors[4], k, 0.6);
                var end = arc.Path[arc.Path.Count - 1];
                painter.Glow(end.X, end.Y, 8, colors[5], 0.6 * k);
            }
        }

        private void DrawShockRings(double t)
        {
            for (int i = 0; i < Beats.Length; i += 2)
            {
                double age = Since(t, Beats[i]);
                if (age > 0.45) continue;
                double k = age / 0.45, radius = CoreRadius + 34 * (1 - Pow(1 - k, 3));
                uint ink = k < 0.25 ? White : k < 0.5 ? colors[6] : colors[5];
                ExplosionDrawing.Ring(center, radius, Max(1, 3 * (1 - k)), ink, 1.1 - k);
                painter.GlowRing(0, CenterY, radius, 6, colors[4], 0.35 * (1 - k));
            }
        }
    }
}
