using System;
using static System.Math;
using static PixelFx.FireDrawing;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518. The flame tongue adapts Sprite Fusion fire,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class CandleEffect
    {
        internal const int Width = 56, Height = 76, OriginX = 28, OriginY = 64, Duration = 4;
        private const int Top = -16, Wick = Top - 3, DripX = 4, DripStart = Top + 2, DripEnd = -7;
        private static readonly uint[] Root = { Hex(0x1b2a8a), Hex(0x3a62e0), Hex(0x7fb4ff) };
        private static readonly uint[] Wax = { Hex(0x2e201e), Hex(0x5e4436), Hex(0x8e6e58), Hex(0xb8957a), Hex(0xd8b896), Hex(0xf0dcc0) };
        private static readonly uint[] Brass = { Hex(0x2a1a10), Hex(0x6a4a1e), Hex(0xb4862e), Hex(0xe8c060), Hex(0xfff0b0) };
        private static readonly int[] WaxColumns = { 1, 4, 5, 4, 4, 3, 3, 2, 0 };
        private static readonly (double Width, double Height, int Heat)[] CalmLayers =
            { (1, 1, 5), (0.8, 0.88, 3), (0.6, 0.72, 2), (0.38, 0.52, 1), (0.18, 0.3, 0) };

        private readonly PixelPainter painter;
        private readonly uint[] heat;
        private readonly uint glow;
        private readonly int seed;
        private readonly (double Born, double Vx, double Vy, double Life, double Size)[] smoke;
        private readonly (double Born, double X, double Y, double Vx, double Vy, double Life, double Phase)[] motes;

        private CandleEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = settings.glow };
            heat = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            Array.Reverse(heat);
            glow = Mix(Mix(heat[3], heat[4], 0.5), White, 0.3);
            seed = settings.seed;
            int smokeCount = timeline.Quality == PixelFxQuality.Full ? 6 : 0;
            smoke = new (double, double, double, double, double)[smokeCount];
            motes = new (double, double, double, double, double, double, double)[smokeCount == 0 ? 0 : 10];
            for (int i = 0; i < smoke.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 300), i);
                smoke[i] = (r.Range(0, Duration), r.Range(-1.5, 1.5), -r.Range(8, 12), r.Range(1.4, 2.2), r.Range(0.8, 1.2));
            }
            for (int i = 0; i < motes.Length; i++)
            {
                var r = new PixelFxRandom(unchecked(seed + 400), i);
                motes[i] = (r.Range(0, Duration), r.Range(-20, 20), r.Range(-44, -8), r.Range(-3, 3),
                    r.Range(-4, 2), r.Range(2.5, 4), r.Range(0, 6.3));
            }
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new CandleEffect(timeline);
            return (pixels, _, time, _) => effect.Render(pixels, time);
        }

        private void Render(byte[] pixels, double sample)
        {
            double time = sample >= 0 && sample < Duration ? sample : Wrap(sample);
            double flicker = 0.86 + 0.08 * NoiseAt(time, 2, seed + 1) + 0.06 * NoiseAt(time, 7, seed + 2);
            double stretch = Max(0, NoiseAt(time, 0.75, seed + 3) - 0.3) * 0.6;
            double height = 12 * (1 + stretch) * (0.94 + 0.06 * flicker);
            double sway = NoiseAt(time, 0.5, seed + 4) * 1.6 + NoiseAt(time, 1.5, seed + 5) * 0.5;
            double centerY = Wick - height * 0.4;

            painter.Clear();
            DrawFloorLight(flicker);
            painter.Glow(sway * 0.3, centerY, 38 * flicker, glow, 0.42 * flicker);
            painter.GlowRing(sway * 0.3, centerY, 10, 4, heat[2], 0.12 * flicker);
            DrawDish(flicker);
            DrawWax(flicker);
            DrawDrip(time / Duration, flicker);
            DrawFlame(time, height, sway);
            DrawParticles(time, height, sway, centerY);
            painter.Glow(sway * 0.5, Wick - height * 0.3, 10, heat[1], 0.35 * flicker);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFloorLight(double flicker)
        {
            for (int y = -4; y <= 6; y++)
            for (int x = -26; x < 26; x++)
            {
                double dx = (x + 0.5) / 26, dy = (y - 0.5) / 5, distance = dx * dx + dy * dy;
                if (distance >= 1) continue;
                double k = 1 - Sqrt(distance);
                painter.Light(x, y, glow, k * k * (0.3 * flicker));
            }
        }

        private void DrawDish(double flicker)
        {
            painter.Shade(-10, -1.6, 10, 3.6, Mix(Brass[3], heat[3], 0.3 * flicker), static (x, y, litRim) =>
            {
                double dx = x / 10, dy = (y - 1) / 2.6, distance = Sqrt(dx * dx + dy * dy);
                if (distance > 1) return default;
                uint ink = distance > 0.82 ? Brass[0] : dy < -0.2 * distance
                    ? distance > 0.6 ? litRim : Brass[2]
                    : distance > 0.55 ? Brass[1] : Brass[2];
                return (ink, 1);
            });
            Rect(-8, 2, 17, 1, Brass[1]);
            Rect(-7, 3, 15, 1, Brass[0]);
        }

        private void DrawWax(double flicker)
        {
            for (int i = 0; i < WaxColumns.Length; i++)
                Rect(i - 4, Top + 1, 1, -Top - 2, Wax[WaxColumns[i]]);
            Rect(-2, -8, 1, 7, Wax[4]);
            Rect(-3, -1, 7, 1, Wax[2]);
            painter.Dot(-4, -1, Wax[0]);
            painter.Dot(4, -1, Wax[0]);

            Rect(-3, Top, 7, 1, Mix(Wax[5], heat[2], 0.25 * flicker));
            painter.Dot(-4, Top, Wax[1]);
            painter.Dot(4, Top, Wax[1]);
            Rect(-2, Top + 1, 5, 1, Mix(Wax[5], heat[1], 0.5 * flicker));
            Rect(-1, Top + 1, 3, 1, Mix(Wax[4], heat[2], 0.45 * flicker));

            Rect(3, Top + 1, 1, DripEnd - Top - 1, Wax[4]);
            Rect(4, Top + 2, 1, DripEnd - Top - 2, Wax[3]);
            painter.Dot(5, Top + 3, Wax[0]);
            Rect(5, Top + 4, 1, DripEnd - Top - 4, Wax[0]);
            Rect(3, DripEnd, 2, 2, Wax[4]);
            painter.Dot(5, DripEnd, Wax[3]);
            painter.Dot(5, DripEnd + 1, Wax[2]);
            Rect(6, DripEnd, 1, 2, Wax[0]);
            Rect(3, DripEnd + 2, 3, 1, Wax[0]);
            painter.Dot(3, Top + 2, Wax[5]);

            Rect(-4, Top + 1, 1, 4, Wax[4]);
            Rect(-5, Top + 3, 1, 2, Wax[1]);
            painter.Dot(-4, Top + 5, Wax[3]);
        }

        private void DrawDrip(double run, double flicker)
        {
            double swell = Smooth(0, 0.3, run), set = Smooth(0.85, 1, run);
            if (set >= 1 || swell <= 0.15) return;
            double slide = Smooth(0.3, 0.85, run);
            int y = (int)Floor(DripStart + (DripEnd - DripStart) * slide + 0.5);
            painter.Dot(DripX, y, Mix(Wax[5], heat[1], 0.4 * flicker));
            if (swell <= 0.6 || set >= 0.5) return;
            painter.Dot(DripX + 1, y, Wax[4]);
            painter.Dot(DripX + 1, y + 1, Wax[2]);
        }

        private void DrawFlame(double time, double height, double sway)
        {
            painter.Line(0, Top, 0, Wick + 1, Wax[0]);
            painter.Dot(0, Wick + 1, heat[4]);
            Tongue(painter, 0, Wick + 1, height, 2.6, sway, time, unchecked(seed * 31), heat, CalmLayers,
                Duration, wobble: 0.6, jitter: 0.25, noiseRate: 0.35);
            for (int x = -2; x <= 2; x++)
            {
                int distance = Abs(x);
                painter.Dot(x, Wick + 1, Root[distance == 2 ? 0 : 1], 1 - distance * 0.2);
                if (distance <= 1) painter.Dot(x, Wick + 2, Root[0], 0.7);
            }
            painter.Dot(0, Wick, Root[2]);
        }

        private void DrawParticles(double time, double height, double sway, double centerY)
        {
            foreach (var q in smoke)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                var (x, _) = Drift(sway, q.Vx, 1, 1, age);
                var (y, _) = Drift(Wick - height, q.Vy, -6, 0.8, age);
                SmokePuff(painter, x + NoiseAt(time - age, 0.6, seed + 60) * (1 + age * 2),
                    y, 1 - age / q.Life, q.Size, 0, false, 0.6);
            }
            foreach (var q in motes)
            {
                double age = Wrap(time - q.Born);
                if (age >= q.Life) continue;
                double x = q.X + q.Vx * age + Sin(age * 1.3 + q.Phase) * 2, y = q.Y + q.Vy * age;
                double dy = y - centerY, distance = Sqrt(x * x + dy * dy);
                double k = Min(1, Min(age * 2, (q.Life - age) * 2)) * Clamp(1.2 - distance / 26);
                if (k <= 0.15) continue;
                painter.Dot(x, y, heat[k > 0.6 ? 1 : 3], k);
                painter.Glow(x, y, 3, heat[2], 0.2 * k);
            }
        }

        private void Rect(int x, int y, int width, int height, uint ink)
        {
            for (int row = y; row < y + height; row++)
            for (int col = x; col < x + width; col++)
                painter.Dot(col, row, ink);
        }

        private static double Wrap(double time) => (time % Duration + Duration) % Duration;
        private static double NoiseAt(double time, double rate, int stream) => LoopNoise(time, rate, stream, Duration);
        private static double Clamp(double value) => Max(0, Min(1, value));
        private static double Smooth(double from, double to, double time)
        {
            double u = Clamp((time - from) / (to - from));
            return u * u * (3 - 2 * u);
        }
    }
}
