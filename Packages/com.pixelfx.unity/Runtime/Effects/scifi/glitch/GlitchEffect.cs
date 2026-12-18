using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/glitch.js. See NOTICE.txt.
    internal sealed class GlitchEffect
    {
        internal const int Width = 88, Height = 64, OriginX = 44, OriginY = 54;
        internal const float Period = 2.4f;
        private const int Frames = 72;
        private static readonly (int Start, int End, double Power)[] Bursts =
            { (9, 16, 0.8), (33, 37, 0.5), (51, 62, 1) };
        private static readonly double[] Times = BuildTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors;
        private readonly bool full;
        private readonly int seed;
        private readonly uint[] body = new uint[Width * Height];
        private readonly (int Start, int End, int Offset, double Tint)[] tears = new (int, int, int, double)[4];
        private int left, top, width, height, frame, tearCount;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new GlitchEffect(timeline).Render;

        private GlitchEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            seed = timeline.Settings.seed;
            full = timeline.Quality == PixelFxQuality.Full;
        }

        private static double[] BuildTimes()
        {
            // Match the upstream rolling bar at exact row boundaries on forward and backward seeks.
            var times = new double[Frames];
            for (int i = 1; i < Frames; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private double RandomAt(int key) => PixelFxRandom.At(seed, frame, key);
        private double RandomAt(int key, int index) => PixelFxRandom.At(seed, frame, key, index);
        private static int Nearest(double x) => (int)Floor(x + 0.5);

        private bool ReadBody()
        {
            var transform = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            if (mask == null || !mask.TryProject(transform, out var projection)) return false;
            var bounds = projection.Bounds();
            left = bounds.xMin;
            top = bounds.yMin;
            width = bounds.width;
            height = bounds.height;
            // Never suppress a source sprite if the replacement would be cropped or degenerate.
            if (width <= 0 || height <= 0 || left < -OriginX || top < -OriginY ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return false;
            bool visible = false;
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                Color32 source = projection.Sample(left + col + 0.5, top + row + 0.5);
                uint ink = source.a == 0 ? 0 : Rgb(source.r, source.g, source.b);
                body[row * width + col] = ink;
                visible |= ink != 0;
            }
            return visible;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength)
        {
            timeline.HasReplacement = ReadBody();
            if (!timeline.HasReplacement)
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }
            painter.Clear();
            frame = (int)Round(seconds * 30) % Frames;
            double k = 0;
            bool flash = false;
            foreach (var b in Bursts)
            {
                if (frame < b.Start || frame > b.End) continue;
                k = b.Power;
                flash = frame == b.Start;
                break;
            }
            int split = k > 0 ? Nearest(1 + RandomAt(1) * 3 * k) * (RandomAt(2) < 0.5 ? -1 : 1) : 0;
            PrepareTears(k);
            bool interlaced = full && k > 0 && RandomAt(11) < 0.3;
            int roll = full && k > 0 && RandomAt(12) < 0.15 ? -2 - (int)(RandomAt(13) * 2) : 0;
            bool poster = full && k > 0 && RandomAt(14) < 0.15 * k;
            double bar = top + Times[frame] / 2.4 * 2 * (height + 12) % (height + 12) - 6;

            if (split != 0) DrawSplit(split, roll);
            DrawBody(roll, interlaced, poster, bar);
            if (full)
            {
                if (roll != 0) DrawWrap(roll);
                if (k > 0) DrawBlocks(k);
                DrawDeadPixels();
            }

            double cx = left + width / 2.0, cy = top + height / 2.0;
            if (flash) painter.Glow(cx, cy, 26, colors[5], 0.4);
            if (k > 0)
            {
                painter.Glow(cx - split * 4, cy, 18, colors[2], 0.18 * k);
                painter.Glow(cx + split * 4, cy, 18, colors[4], 0.18 * k);
            }
            if (Abs(bar - cy) < height / 2.0 + 3)
                painter.GlowLine(left - 2, bar, left + width + 2, bar, 4, colors[4], 0.12);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void PrepareTears(double k)
        {
            tearCount = 0;
            if (k > 0)
            {
                tearCount = 1 + (int)(RandomAt(3) * 4 * k);
                for (int i = 0; i < tearCount; i++)
                {
                    int start = (int)(RandomAt(4, i) * height);
                    tears[i] = (start, start + 1 + (int)(RandomAt(5, i) * 5),
                        Nearest((RandomAt(6, i) - 0.5) * 16 * k), RandomAt(7, i));
                }
            }
            else if (RandomAt(8) < 0.07)
            {
                int start = (int)(RandomAt(9) * height);
                tears[tearCount++] = (start, start + 1, RandomAt(10) < 0.5 ? -2 : 2, 1);
            }
        }

        private (int Offset, double Tint) Tear(int row)
        {
            for (int i = 0; i < tearCount; i++)
                if (row >= tears[i].Start && row < tears[i].End) return (tears[i].Offset, tears[i].Tint);
            return (0, 1);
        }

        private void DrawSplit(int split, int roll)
        {
            for (int row = 0; row < height; row++)
            {
                int x = left + Tear(row).Offset, y = top + row + roll;
                for (int col = 0; col < width; col++)
                {
                    if (body[row * width + col] == 0) continue;
                    painter.Dot(x + col - split, y, colors[2]);
                    painter.Dot(x + col + split, y, colors[4]);
                }
            }
        }

        private void DrawBody(int roll, bool interlaced, bool poster, double bar)
        {
            for (int row = 0; row < height; row += interlaced ? 2 : 1)
            {
                var (offset, tint) = Tear(row);
                int x = left + offset, y = top + row + roll;
                bool scan = Abs(top + row - bar) < 1;
                int edge = -1;
                for (int col = 0; col < width; col++)
                {
                    uint ink = body[row * width + col];
                    if (ink == 0) continue;
                    if (edge < 0 || offset > 0) edge = col;
                    if (poster)
                    {
                        double luma = 0.299 * Channel(ink, 0) + 0.587 * Channel(ink, 8) + 0.114 * Channel(ink, 16);
                        ink = luma / 255 > 0.32 ? colors[5] : colors[1];
                    }
                    else if (tint < 0.35) ink = Mix(ink, tint < 0.18 ? colors[2] : colors[4], 0.6);
                    else if (scan) ink = Mix(ink, colors[5], 0.35);
                    painter.Dot(x + col, y, ink);
                }
                if (!full || edge < 0 || Abs(offset) <= 2 || RandomAt(top + row) >= 0.6) continue;
                int length = 4 + (int)(RandomAt(top + row, 1) * 10);
                for (int i = 1; i <= length; i++)
                    painter.Dot(x + edge + Sign(offset) * i, y, body[row * width + edge], 1 - i / (length + 1.0));
            }
        }

        private void DrawWrap(int roll)
        {
            for (int row = 0; row < Min(height, -roll); row++)
            for (int col = 0; col < width; col++)
            {
                uint ink = body[row * width + col];
                if (ink != 0 && ((row + col) & 1) != 0)
                    painter.Dot(left + col, top + height + roll + row, Mix(ink, colors[1], 0.5));
            }
        }

        private void DrawBlocks(double power)
        {
            int count = 2 + (int)(RandomAt(20) * 5 * power);
            for (int i = 0; i < count; i++)
            {
                int w = 2 + (int)(RandomAt(21, i) * 9), h = 1 + (int)(RandomAt(22, i) * 3);
                int x = left - 6 + (int)(RandomAt(23, i) * (width + 12)), y = top + (int)(RandomAt(24, i) * height);
                uint ink = ((int)(RandomAt(25, i) * 5)) switch
                {
                    0 => White, 1 => colors[2], 2 => colors[4], 3 => colors[5], _ => colors[3]
                };
                bool checker = RandomAt(26, i) < 0.4;
                for (int j = 0; j < h; j++)
                for (int l = 0; l < w; l++)
                    painter.Dot(x + l, y + j, checker && ((j + l) & 1) == 0 ? colors[0] : ink);
            }
        }

        private void DrawDeadPixels()
        {
            foreach (var b in Bursts)
            {
                int age = (frame - b.Start + Frames) % Frames;
                if (age > b.End - b.Start + 8) continue;
                for (int i = 0; i < 10 * b.Power; i++)
                {
                    int life = 4 + (int)(PixelFxRandom.At(seed, b.Start, i) * 6);
                    int elapsed = age - (int)(PixelFxRandom.At(seed, b.Start, i, 1) * (b.End - b.Start + 1));
                    if (elapsed < 0 || elapsed > life || (elapsed > life / 2.0 && (elapsed & 1) != 0)) continue;
                    double x = left + PixelFxRandom.At(seed, b.Start, i, 2) * width;
                    double y = top + PixelFxRandom.At(seed, b.Start, i, 3) * height;
                    int side = PixelFxRandom.At(seed, b.Start, i, 4) < 0.5 ? -1 : 1;
                    painter.Dot(x + side * elapsed * (1 + PixelFxRandom.At(seed, b.Start, i, 5) * 2),
                        y - elapsed * 0.5, i % 3 == 0 ? White : i % 3 == 1 ? colors[2] : colors[4]);
                }
            }
        }
    }
}
