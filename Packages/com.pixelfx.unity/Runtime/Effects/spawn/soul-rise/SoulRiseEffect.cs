using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/soul-rise.js and spawn/_lib.js.
    // Ghost and motes adapted from Sprite Fusion movement and heal, MIT (c) 2026 Hugo Duprez.
    internal sealed partial class SoulRiseEffect : ExplosionParticles
    {
        internal const int Width = 96, Height = 140, OriginX = 48, OriginY = 126;
        internal const float Duration = 3.2f, DefaultHeight = 50, MinHeight = 8, MaxHeight = 72;
        private const double Leave = 0.35, Peak = 2.05, Gone = 2.55;
        private static readonly uint Shadow = Hex(0x0c0f1e);
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors;
        private readonly double height;
        private readonly bool full;
        private bool released;
        private double flash, halo;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new SoulRiseEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private SoulRiseEffect(PixelFxTimeline timeline, uint[] colors)
            : base(timeline.Settings.seed, default, 0, (White, colors[5], colors[4], colors[3]))
        {
            this.timeline = timeline;
            this.colors = colors;
            full = timeline.Quality == PixelFxQuality.Full;
            height = timeline.Settings.height;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            painter.LightStrength = timeline.Settings.glow;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));

        private double Smooth(double from, double to)
        {
            double t = Clamp((time - from) / (to - from));
            return t * t * (3 - 2 * t);
        }

        private double Progress => (1 - Cos(PI * Clamp((time - Leave) / (Peak - Leave)))) / 2;
        private double Sway(int row) => Sin(time * 3 - row * 0.12) * 2.2 * Smooth(Leave, Leave + 0.5);

        protected override void ResetEmission()
        {
            released = false;
            flash = halo = 0;
        }

        protected override void Emit()
        {
            if (!released && time >= Leave)
            {
                released = true;
                halo = 0.55;
                flash = 0.12;
                if (full && rimCount > 0)
                    for (int i = 0; i < 10; i++)
                    {
                        var cell = rim[(int)random.Range(0, rimCount)];
                        Spawn(Kind.Star, left + cell.X, top + cell.Y, random.Range(-20, 20), -random.Range(20, 60),
                            random.Range(0.4, 0.8), Chance(0.5) ? White : colors[5], random.Range(0.8, 1.8));
                    }
            }
            halo -= Step;
            flash -= Step;
            if (!full || rimCount == 0 || time <= Leave || time >= Gone) return;

            double progress = Progress, stretch = 1 + 0.22 * progress;
            double y0 = top * stretch - height * progress, thin = Smooth(Peak - 0.25, Gone);
            for (int i = 0; i < (thin > 0 ? 3 : 1); i++)
            {
                if (!Chance(thin > 0 ? 0.9 : 0.5)) continue;
                var cell = rim[(int)random.Range(0, rimCount)];
                if (thin > 0 && cell.Y / (double)rows < 1 - thin * 1.1 - 0.05) continue;
                double x = (left + cell.X) * (1 - 0.12 * (stretch - 1) * 4) + Sway(cell.Y);
                double y = y0 + cell.Y * stretch;
                double life = Min(random.Range(0.5, 1.1), Min(3.2 - 0.1 - time, (y + 120) / 60));
                if (life <= 0.1) continue;
                Kind kind = Chance(0.7) ? Kind.Mote : Kind.Star;
                double vx = random.Range(-12, 12), vy = -random.Range(25, 60);
                int pick = (int)random.Range(0, 4);
                Spawn(kind, x, y, vx, vy, life, pick == 0 ? White : colors[pick == 3 ? 4 : 5], random.Range(0.5, 1));
            }
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            if (pass != PixelFxRenderPass.Back) RefreshBody();
            Advance(seconds);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                double pool = Smooth(0, Leave) * (1 - Smooth(Leave + 0.4, Peak));
                if (pool > 0) painter.Glow(0, -1, 26, colors[4], 0.3 * pool);
                DrawRing(false);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawBody();
                DrawRing(true);
                if (rimCount > 0 && time >= Leave && time <= Gone + 0.1) DrawSoul();
                if (full) DrawParticles(painter);
                DrawLight(50, colors[4], 0.85, halo / 0.55);
                DrawLight(24, White, 0.8, flash / 0.12);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawLight(double radius, uint ink, double power, double k)
        {
            if (k > 0) painter.Glow(0, -20, radius * (0.55 + 0.45 * k), ink, power * k * k);
        }

        private void DrawRing(bool near)
        {
            double k = (time - Leave) / 0.5;
            if (k <= 0 || k >= 1) return;
            double radius = 6 + 26 * (1 - Pow(1 - k, 3)), thickness = Max(1, 3 * (1 - k));
            int samples = (int)Ceiling(radius * Tau * 1.2);
            for (int j = 0; j < samples; j++)
            {
                double angle = j / (double)samples * Tau, y = Sin(angle);
                if ((y >= 0) != near) continue;
                double x = Cos(angle);
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint ink = u < 0.15 ? (k < 0.12 ? White : colors[6]) : colors[u < 0.4 ? 5 : u < 0.7 ? 4 : 3];
                    painter.Dot(x * (radius - offset), y * (radius - offset) * 0.18, ink,
                        (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
