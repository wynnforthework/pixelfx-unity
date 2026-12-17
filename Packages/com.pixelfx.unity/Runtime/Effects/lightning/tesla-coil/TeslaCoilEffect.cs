using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/tesla-coil.js. Arcs and ground strikes
    // adapted from Sprite Fusion lightning and energy, MIT, (c) 2026 Hugo Duprez.
    // See NOTICE.txt.
    internal sealed partial class TeslaCoilEffect
    {
        internal const int Width = 224, Height = 136, OriginX = 112, OriginY = 120;
        internal const float Duration = 2.4f;
        private const int Fps = 30, Frames = 72;
        private const double Period = Frames / (double)Fps, Tau = 2 * PI;
        private static readonly double[] ArcPower = { 1, 0.7, 0.95, 0.55, 0.85, 0.45, 0.7, 0.35 };
        private static readonly double[] StrikePower = { 1, 0.75, 1, 0.6, 0.85, 0.4 };
        private static readonly (int Frame, int Count)[] Volleys =
            { (2, 3), (20, 3), (30, 1), (38, 3), (56, 3), (66, 1) };
        private static readonly double[] FrameTimes = BuildFrameTimes();
        private static readonly uint[] Smoke = { Hex(0x7b6f72), Hex(0x5d5660), Hex(0x433d48), Hex(0x2b2630), Hex(0x1a171e) };

        private struct Arc
        {
            internal int Start, Length, Side;
            internal bool Front;
            internal double X, Y, From, To, Reach;
        }

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly LightningBolt bolt;
        private readonly int seed;
        private readonly uint[] colors, copper, steel, sparks;
        private readonly List<Arc> arcs = new List<Arc>(20);
        private readonly (int Start, int Side, double X, double Phi)[] strikes;

        internal static Color[] DefaultCopperPalette() => new Color[]
        {
            new Color32(0x2a, 0x12, 0x0c, 255), new Color32(0x5a, 0x28, 0x14, 255),
            new Color32(0x8e, 0x4a, 0x1e, 255), new Color32(0xc4, 0x77, 0x2f, 255),
            new Color32(0xea, 0xa6, 0x5a, 255), new Color32(0xff, 0xd9, 0xa0, 255)
        };

        internal static Color[] DefaultSteelPalette() => new Color[]
        {
            new Color32(0x0f, 0x12, 0x1c, 255), new Color32(0x1f, 0x24, 0x33, 255),
            new Color32(0x35, 0x3d, 0x52, 255), new Color32(0x55, 0x60, 0x78, 255),
            new Color32(0x7f, 0x8b, 0xa3, 255), new Color32(0xb8, 0xc3, 0xd6, 255),
            new Color32(0xf2, 0xf6, 0xff, 255)
        };

        private TeslaCoilEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            copper = Array.ConvertAll(settings.copperPalette, c => Hex(PixelFxLibrary.Pack(c)));
            steel = Array.ConvertAll(settings.steelPalette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                sparks = Array.ConvertAll(settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);

            var random = new PixelFxRandom(seed, 1);
            foreach (var volley in Volleys)
            {
                // Upstream rolls the extra arc on every loop test, including the last.
                for (int j = 0; j < volley.Count + (int)random.Range(0, 2); j++)
                {
                    int side = random.Range(0, 1) < 0.5 ? 1 : -1;
                    bool front = random.Range(0, 1) < 0.55;
                    double a = random.Range(0.15, 1.1);
                    double phi = side > 0 ? (front ? a : -a) : (front ? PI - a : PI + a);
                    double angle = random.Range(-1.15, 0.35);
                    arcs.Add(new Arc
                    {
                        Start = (volley.Frame + j * (int)random.Range(2, 5)) % Frames,
                        Length = (int)random.Range(3, 8), Side = side, Front = front,
                        X = Cos(phi) * (RingRadius + TubeRadius * 0.6),
                        Y = RingY + Sin(phi) * RingRadius * Tilt,
                        From = angle, To = angle + random.Range(-0.6, 0.6), Reach = random.Range(24, 52)
                    });
                }
            }
            strikes = new[] { (14, 1, random.Range(38, 56), 0.4), (47, -1, -random.Range(38, 56), PI - 0.4) };
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new TeslaCoilEffect(timeline).Render;

        // Match the accumulated JS clock for sparks emitted close to a frame boundary.
        private static double[] BuildFrameTimes()
        {
            var times = new double[Frames];
            for (int i = 1; i < Frames; i++) times[i] = times[i - 1] + 1.0 / Fps;
            return times;
        }

        private static double Age(double time, int start) =>
            ((time - start / (double)Fps) % Period + Period) % Period;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            int frame = (int)Round(sample * Fps) % Frames;
            double time = FrameTimes[frame], left = 0, right = 0;
            foreach (var arc in arcs)
            {
                int age = (frame - arc.Start + Frames) % Frames;
                if (age >= arc.Length) continue;
                if (arc.Side < 0) left += ArcPower[age] * 0.6;
                else right += ArcPower[age] * 0.6;
            }
            foreach (var strike in strikes)
            {
                if ((frame - strike.Start + Frames) % Frames >= StrikePower.Length) continue;
                if (strike.Side < 0) left++;
                else right++;
            }
            double activity = Min(1, (left + right) * 0.5);
            painter.Clear();
            painter.Glow(0, -10, 58, colors[3], 0.14 + 0.25 * activity);
            painter.Shade(-15, -1.1, 15, 2.1, Iron[0], static (x, y, ink) =>
            {
                double dx = x / 15, dy = (y - 0.5) / 1.6;
                return dx * dx + dy * dy <= 1 ? (ink, 1.0) : default;
            });
            foreach (var strike in strikes)
                DrawFootprint(strike.X, strike.Side, Age(time, strike.Start));

            DrawArcs(frame, false);
            DrawCoil(left, right);
            DrawTorus(left, right);
            if (sparks != null) DrawCorona(frame);
            painter.Glow(0, RingY, 34, colors[3], 0.18 + 0.3 * activity);
            DrawArcs(frame, true);

            foreach (var strike in strikes)
            {
                int age = (frame - strike.Start + Frames) % Frames;
                if (age < StrikePower.Length) DrawStrike(frame, strike.Start, strike.Phi, strike.X, age);
                if (sparks != null)
                    DrawSparks(strike.Start, Age(time, strike.Start), strike.X, -1, -PI / 2, true);
            }
            if (sparks != null)
            {
                foreach (var arc in arcs)
                {
                    double age = Age(time, arc.Start);
                    if (age >= 0.35) continue;
                    double angle = arc.Side > 0 ? arc.From : PI - arc.From;
                    DrawSparks(arc.Start, age, arc.X + Cos(angle) * arc.Reach * 0.75,
                        arc.Y + Sin(angle) * arc.Reach * 0.75, angle, false);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawArcs(int frame, bool front)
        {
            foreach (var arc in arcs)
            {
                if (arc.Front != front) continue;
                int age = (frame - arc.Start + Frames) % Frames;
                if (age >= arc.Length) continue;
                double u = age / (double)(arc.Length - 1);
                double angle = arc.From + (arc.To - arc.From) * (1 - (1 - u) * (1 - u));
                if (arc.Side < 0) angle = PI - angle;
                double length = arc.Reach * (age == 0 ? 0.75 : 1);
                var random = new PixelFxRandom(seed, 21, arc.Start, frame);
                bolt.Zigzag(ref random, arc.X, arc.Y, arc.X + Cos(angle) * length, arc.Y + Sin(angle) * length, 0.32, 0.75);
                bolt.Stroke(ArcPower[age], 0.6, false, light: 0.4);
                painter.Glow(arc.X, arc.Y, 10, colors[5], 0.5 * ArcPower[age]);
            }
        }

        private void DrawCorona(int frame)
        {
            var random = new PixelFxRandom(seed, 9, frame);
            for (int i = 0; i < 6; i++)
            {
                double phi = random.Range(0, Tau), d = random.Range(1, 3);
                double x = Cos(phi) * (RingRadius + TubeRadius + d);
                double y = RingY + Sin(phi) * (RingRadius * Tilt + TubeRadius + d * 0.7);
                painter.Dot(x, y, colors[random.Range(0, 1) < 0.3 ? 5 : 3]);
                if (random.Range(0, 1) < 0.4) painter.Dot(x + Cos(phi), y + Sin(phi) * 0.6, colors[2]);
                painter.Glow(x, y, 4, colors[3], 0.3);
            }
            for (int i = 0; i < 2; i++)
            {
                double phi = random.Range(0, Tau), x = Cos(phi) * (RingRadius + TubeRadius * 0.8);
                double y = RingY + Sin(phi) * (RingRadius * Tilt + TubeRadius * 0.6);
                double angle = Atan2(Sin(phi) * 0.6 - 0.5, Cos(phi)) + random.Range(-0.5, 0.5);
                double length = random.Range(4, 10);
                bolt.Zigzag(ref random, x, y, x + Cos(angle) * length, y + Sin(angle) * length, 0.4, 0.4);
                bolt.Crackle(random.Range(0.35, 0.65), 0.3);
            }
        }

        private void DrawStrike(int frame, int start, double phi, double x, int age)
        {
            var random = new PixelFxRandom(seed, 41, start, frame);
            double power = StrikePower[age];
            bolt.Zigzag(ref random, Cos(phi) * (RingRadius + TubeRadius * 0.6),
                RingY + Sin(phi) * RingRadius * Tilt + 2, x, 0, 0.22, 0.55);
            bolt.Stroke(power, age == 0 ? 0.95 : 0.8, age == 0);
            painter.Circle(x, -1, 3 * power + 1.5, colors[2]);
            painter.Circle(x, -1, 3 * power + 0.5, colors[5]);
            painter.Circle(x, -1, 2 * power, White);
            painter.Glow(x, -10, 40, colors[4], 0.55 * power);
            painter.Glow(x, -3, 12, colors[6], 0.5 * power);
            if (age < 2) painter.Glow(0, -50, 120, colors[3], 0.25 * power);
        }

        private void DrawSparks(int start, double age, double x, double y, double angle, bool ground)
        {
            if (age >= 0.65) return;
            int count = ground ? 18 : 3;
            double spread = ground ? 1.3 : 0.9;
            for (int j = 0; j < count; j++)
            {
                var random = new PixelFxRandom(seed, ground ? 51 : 61, start, j);
                double life = ground ? random.Range(0.3, 0.65) : random.Range(0.15, 0.35);
                if (age >= life) continue;
                double a = angle + random.Range(-spread, spread), speed = random.Range(50, ground ? 190 : 150);
                bolt.DrawSpark(x, y, Cos(a) * speed, Sin(a) * speed, age, life, sparks);
            }
        }

        private void DrawFootprint(double x, int side, double age)
        {
            LightningImpact.Scorch(painter, x, 7, Pow(Clamp(1 - age / 1.1, 0, 1), 1.3),
                1 - Clamp((age - 1.4) / 0.6, 0, 1));
            if (sparks == null) return;
            for (int i = 0; i < 2; i++)
            {
                double u = (age - 0.12 - i * 0.18) / 1.2;
                if (u <= 0 || u >= 1) continue;
                double alpha = Min(1, u * 12) * Min(1, (1 - u) * 2.4) * 0.58;
                if (alpha <= 0.01) continue;
                double cx = x + (i == 0 ? -2 : 3) + u * 5 * side, cy = -3 - u * 16 - i * 2;
                double r = (2.6 + i) * (0.65 + Min(1, u * 2.5) * 0.45 + u * 0.4);
                uint ink = Mix(Mix(Hex(0x5b5566), colors[2], 0.3), Smoke[(int)(u * Smoke.Length)], u);
                painter.Disc(cx, cy, r, ink, alpha * 0.45);
                painter.Disc(cx + r * 0.05, cy + r * 0.06, r * 0.74, ink, alpha * 0.62);
                if (u < 0.5)
                    painter.Disc(cx - r * 0.22, cy - r * 0.3, r * 0.5, Mix(ink, White, 0.12), alpha * 0.4 * (1 - u * 2));
            }
        }
    }
}
