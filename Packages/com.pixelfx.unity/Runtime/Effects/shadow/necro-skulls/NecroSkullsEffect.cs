using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/necro-skulls.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed class NecroSkullsEffect
    {
        internal const int Width = 136, Height = 116, OriginX = 68, OriginY = 108;
        internal const float Period = 3;
        private const int Count = 5, CenterY = -52, FlameBase = -32, FlameHeight = 34;
        private const double Tau = 2 * PI, Tilt = -0.12;
        private static readonly string[] Skull =
        {
            "...kkkkk...",
            ".kkhhhllkk.",
            "khhhhlllmmk",
            "khhllllllmk",
            "kleeeleeemk",
            "kleeeleeedk",
            "kmleelleedk",
            ".kmllnllmk.",
            ".kmmlnlmdk.",
            "..kmmmmmk..",
            "..ktgtgtk..",
            "...kkkkk...",
        };

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, bones;
        private readonly int seed;
        private readonly bool full;
        private readonly Pose[] orbit = new Pose[Count];

        internal static Color[] BonePalette() => new Color[]
        {
            new Color32(0x0c, 0x1a, 0x1c, 255), new Color32(0x2c, 0x4a, 0x4a, 255),
            new Color32(0x5c, 0x84, 0x7c, 255), new Color32(0xa6, 0xcd, 0xb8, 255),
            new Color32(0xe4, 0xff, 0xf0, 255)
        };

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new NecroSkullsEffect(timeline).Render;

        private NecroSkullsEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bones = Array.ConvertAll(settings.stonePalette, c => Hex(PixelFxLibrary.Pack(c)));
            seed = settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        // Upstream adds 1/30 each frame. Direct division changes the sign of the
        // depth at some crossings, moving a skull to the opposite layer.
        private static readonly double[] Times = FrameTimes();

        private static double[] FrameTimes()
        {
            var times = new double[(int)(Period * 30)];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private struct Pose
        {
            internal int Index;
            internal double X, Y, Depth;
        }

        private static Pose SkullAt(int i, double t)
        {
            double angle = Tau * t / Period + i * Tau / Count;
            double depth = Sin(angle), x = Cos(angle) * 42, y = depth * 11;
            double bob = Sin(Tau * 2 * t / Period + i * 1.7) * 2;
            return new Pose
            {
                Index = i, Depth = depth,
                X = x * Cos(Tilt) - y * Sin(Tilt),
                Y = CenterY + x * Sin(Tilt) + y * Cos(Tilt) + bob
            };
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            double t = Times[(int)Round(seconds * 30) % Times.Length];
            // Stable depth order. Each trail belongs to its skull even as it crosses the flame.
            int split = 0;
            for (int i = 0; i < Count; i++)
            {
                var pose = SkullAt(i, t);
                if (pose.Depth < 0) split++;
                int j = i;
                while (j > 0 && orbit[j - 1].Depth > pose.Depth)
                {
                    orbit[j] = orbit[j - 1];
                    j--;
                }
                orbit[j] = pose;
            }

            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                painter.Glow(0, -1, 40, colors[4], 0.2);
                DrawOrbit(0, split, t);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (full) DrawMotes(t);
                DrawFlame(t / Period);
                DrawOrbit(split, Count, t);
                painter.Glow(0, CenterY, 46, colors[4], 0.12);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawOrbit(int first, int end, double t)
        {
            if (full)
            {
                for (int i = first; i < end; i++)
                for (int k = 7; k >= 1; k--)
                {
                    var past = SkullAt(orbit[i].Index, t - k * 0.05);
                    double age = k / 8.0, alpha = (1 - age) * 0.5 * (0.6 + 0.4 * (past.Depth + 1) / 2);
                    DrawPuff(past.X, past.Y - age * 7 + 2, 2 + age * 3.6,
                        colors[age < 0.4 ? 5 : age < 0.7 ? 4 : 3], alpha);
                }
            }
            for (int i = first; i < end; i++) DrawSkull(orbit[i], t);
        }

        // Blend in the source's weighted channel order when a puff overlaps the flame.
        private void DrawPuff(double x, double y, double radius, uint ink, double alpha)
        {
            int right = (int)Ceiling(x + radius), bottom = (int)Ceiling(y + radius);
            for (int row = (int)Floor(y - radius); row < bottom; row++)
            for (int col = (int)Floor(x - radius); col < right; col++)
            {
                double dx = col + 0.5 - x, dy = row + 0.5 - y;
                if (dx * dx + dy * dy <= radius * radius) painter.BlendPixel(col, row, ink, alpha);
            }
        }

        private void DrawSkull(Pose pose, double t)
        {
            bool front = pose.Depth >= 0;
            int shade = front ? 0 : 1;
            int left = (int)Floor(pose.X + 0.5) - 5, top = (int)Floor(pose.Y + 0.5) - 6;
            for (int y = 0; y < Skull.Length; y++)
            for (int x = 0; x < Skull[y].Length; x++)
            {
                char cell = Skull[y][x];
                if (cell == '.') continue;
                uint ink = cell switch
                {
                    'h' => bones[4 - shade],
                    'l' or 't' => bones[3 - shade],
                    'm' => bones[2 - shade],
                    'd' => bones[1 - shade],
                    'e' or 'n' => colors[0],
                    _ => bones[0]
                };
                painter.Dot(left + x, top + y, ink);
            }

            double depth = 0.55 + 0.45 * (pose.Depth + 1) / 2;
            double pulse = (0.5 + 0.5 * Sin(Tau * 3 * t / Period + pose.Index * 2.1)) * 0.5 + 0.5;
            for (int x = left + 3; x <= left + 7; x += 4)
            {
                painter.Dot(x, top + 5, front ? (pulse > 0.75 ? White : colors[7]) : colors[6]);
                if (front) painter.Dot(x, top + 4, colors[5]);
                painter.Glow(x + 1, top + 6, 6, colors[5], 0.45 * depth * pulse);
            }
            painter.Glow(pose.X, pose.Y, 11, colors[4], 0.18 * depth);
        }

        private void DrawMotes(double t)
        {
            for (int i = 0; i < 18; i++)
            {
                var clock = new PixelFxRandom(seed, i, 911);
                double born = clock.Range(0, Period), life = clock.Range(0.8, 1.4);
                double age = ((t - born) % Period + Period) % Period;
                if (age >= life) continue;
                var rng = new PixelFxRandom(seed, i);
                double u = age / life, x = rng.Range(-6, 6) + Sin(u * 5 + rng.Range(0, 6)) * 3 * u;
                double y = FlameBase - 6 - u * rng.Range(36, 56);
                painter.Dot(x, y, colors[u < 0.5 ? 7 : 6], u < 0.7 ? 1 : (1 - u) * 3.3);
                painter.Glow(x, y, 3, colors[6], 0.3 * (1 - u));
            }
        }

        private void DrawFlame(double scroll)
        {
            // Both noise fields scroll by exactly one vertical tile per orbit.
            for (int row = FlameBase - FlameHeight; row <= FlameBase; row++)
            {
                double y = row + 0.5, u = (FlameBase - y) / FlameHeight;
                double profile = u < 0.22 ? 0.35 + 0.65 * Sqrt(Max(0, u) / 0.22) : Pow(1 - (u - 0.22) / 0.78, 0.85);
                double cooling = Pow(1 - u, 0.55);
                for (int col = -14; col < 14; col++)
                {
                    double x = col + 0.5;
                    double n1 = SciFiNoise.TileNoise(x * 0.3, y * 0.2 + scroll * 8, 0, 8, 3);
                    double n2 = SciFiNoise.TileNoise(x * 0.6, y * 0.45 + scroll * 16, 0, 16, 5);
                    double width = 10 * profile * (1 + 0.3 * n1) + n2 * 2.2 * u;
                    double d = Abs(x - n1 * 3 * u * u) / Max(0.6, width);
                    if (d > 1) continue;
                    double heat = Pow(1 - d, 0.7) * cooling + n2 * 0.12;
                    uint ink = heat > 0.82 ? White : colors[heat > 0.66 ? 7 : heat > 0.46 ? 6 : heat > 0.27 ? 5 : heat > 0.12 ? 4 : 3];
                    painter.Dot(col, row, ink);
                    if (((col + row) & 1) == 0 && heat > 0) painter.Light(col, row, ink, 0.16 * heat);
                }
            }
            painter.Glow(0, FlameBase - FlameHeight * 0.35, 40, colors[5], 0.45);
            painter.Glow(0, FlameBase - 5, 12, colors[7], 0.25);
        }
    }
}
