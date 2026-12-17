using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // The burn routine in Patch PixelFX 5294518 fire/_lib.js adapts Sprite Fusion fire.
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal abstract partial class BurningProp
    {
        private static readonly (double Width, double Height, int Heat)[] BigLayers =
            { (1, 1, 6), (0.8, 0.9, 5), (0.62, 0.78, 4), (0.44, 0.6, 3), (0.26, 0.4, 1), (0.12, 0.22, 0) };

        protected readonly PixelPainter painter;
        protected readonly uint[] heat;
        protected readonly uint glow;
        protected readonly int seed;
        private readonly uint smokeInk;
        private readonly int duration;
        private readonly double baseY, flameHeight, lean, wind, glowRadius, glowStrength;
        private readonly (double X, double Y, double Height, double Width, bool Back, int Seed)[] tongues;

        protected BurningProp(PixelFxTimeline timeline,
            (double X, double Y, double Height, double Width, bool Back)[] design,
            int duration, double baseY, double height, double lean, double spread, double wind,
            (int Puffs, int Licks, int Smoke, int Embers) rates,
            (double Size, double MinLife, double MaxLife) smoke, double glowRadius, double glowStrength)
        {
            this.duration = duration;
            this.baseY = baseY;
            flameHeight = height;
            this.lean = lean;
            this.wind = wind;
            this.glowRadius = glowRadius;
            this.glowStrength = glowStrength;
            var settings = timeline.Settings;
            var canvas = timeline.Definition.Canvas;
            painter = new PixelPainter(canvas.Width, canvas.Height, canvas.OriginX, canvas.OriginY)
                { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.25);
            smokeInk = Mix(Hex(0x5b5566), heat[6], 0.25);
            seed = settings.seed;
            tongues = new (double, double, double, double, bool, int)[design.Length];
            var r = new PixelFxRandom(seed, 77);
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = design[i];
                tongues[i] = (q.X + r.Range(-0.3, 0.3), q.Y, 2 + flameHeight * q.Height * r.Range(0.92, 1.08),
                    q.Width * r.Range(0.92, 1.08), q.Back, unchecked((seed * 7 + i) * 13));
            }
            if (timeline.Quality == PixelFxQuality.Full)
                InitParticles(design, spread, rates, smoke);
        }

        protected void Render(byte[] pixels, double sample)
        {
            double time = sample >= 0 && sample < duration ? sample : Wrap(sample);
            double flicker = Flicker(time);
            painter.Clear();
            DrawSupport(flicker);
            if (plume != null)
            {
                DrawPlume(time);
                GatherPuffs(time);
            }
            DrawTongues(time, true);
            DrawTongues(time, false);
            DrawFuel(time, flicker);
            if (plume != null)
            {
                DrawTipFlames(time);
                DrawEmbers(time);
            }
            DrawFlameLight(time, flicker);
            if (plume != null) DrawSparks(time);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        protected abstract void DrawSupport(double flicker);
        protected abstract void DrawFuel(double time, double flicker);
        protected virtual void DrawSparks(double time) { }

        protected void DrawRect(int x, int y, int width, int height, uint ink)
        {
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
                painter.Dot(col, row, ink);
        }

        private void DrawTongues(double time, bool back)
        {
            for (int i = 0; i < tongues.Length; i++)
            {
                var q = tongues[i];
                if (q.Back != back) continue;
                double h = TongueHeight(i, time);
                Tongue(painter, q.X, baseY + q.Y, h, q.Width, Sweep(i, time, h), time, q.Seed, heat,
                    back ? BackLayers : q.Width > 2.2 ? BigLayers : HotLayers, duration, 1.1 + h * 0.04);
            }
        }

        private void DrawFlameLight(double time, double fl)
        {
            double x = Lean(time) * 12;
            painter.Glow(x, baseY - flameHeight * 0.35, glowRadius * 1.5, glow, 0.22 * fl * glowStrength);
            painter.Glow(x, baseY - flameHeight * 0.75, glowRadius, glow, 0.34 * fl * glowStrength);
            painter.Glow(0, baseY - flameHeight * 0.2, glowRadius * 0.32, heat[2], 0.2 * fl * glowStrength);
            painter.Glow(0, baseY - 2, 8, heat[0], 0.14 * fl * glowStrength);
        }

        protected double Wrap(double time) => (time % duration + duration) % duration;
        private double NoiseAt(double time, double rate, int stream) => LoopNoise(time, rate, stream, duration);
        private double Flicker(double time) => 0.74 + 0.16 * NoiseAt(time, 7.3, seed + 1) + 0.1 * NoiseAt(time, 19, seed + 2);
        private double Lean(double time) => NoiseAt(time, 0.67, seed + 90) * lean;

        private double TongueHeight(int index, double time)
        {
            var q = tongues[index];
            double leap = Max(0, NoiseAt(time, 2.6, q.Seed + 70) - 0.55) * 1.4;
            return (q.Height + 0.25 * q.Height * NoiseAt(time, 3.3, q.Seed) + q.Height * leap) * (0.9 + 0.1 * Flicker(time));
        }

        private double Sweep(int index, double time, double height)
        {
            var q = tongues[index];
            return NoiseAt(time, 2.2, q.Seed + 40) * (1 + height * 0.08) + Lean(time) * height * 0.9
                - Max(-2.5, Min(2.5, q.X * 0.3));
        }

        private (double X, double Y) Tip(int index, double time)
        {
            double h = TongueHeight(index, time);
            return (tongues[index].X + Sweep(index, time, h) * 0.85, baseY + tongues[index].Y - h * 0.88 + 3);
        }
    }
}
