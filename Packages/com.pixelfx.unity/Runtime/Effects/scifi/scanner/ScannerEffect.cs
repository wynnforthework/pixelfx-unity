using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/scanner.js. See NOTICE.txt.
    internal sealed partial class ScannerEffect
    {
        internal const int Width = 112, Height = 78, OriginX = 42, OriginY = 58;
        internal const float Period = 3.2f;
        private const double Cycle = 3.2, Lock = 0.3, Start = 0.42, End = 1.6, Done = 1.75, Release = 2.5;
        private static readonly double[] Times = BuildTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly uint[] colors;
        private readonly SciFiLoopParticles bits;
        private readonly bool[] covered = new bool[Width * Height];
        private readonly (int Left, int Right)[] rows = new (int, int)[Height];
        private readonly double[] arrival = new double[Height];
        private readonly (int X, int Y)[] outline = new (int, int)[Width * Height];
        private int edgeCount, version = -1;
        private Matrix4x4 lastProjection;
        private int left, right, top, bottom;
        private bool hasBody;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new ScannerEffect(timeline).Render;

        private ScannerEffect(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            painter.LightStrength = timeline.Settings.glow;
            if (timeline.Quality == PixelFxQuality.Full) bits = new SciFiLoopParticles(Cycle, default);
        }

        private static double[] BuildTimes()
        {
            // Match the JS accumulated clock at the lock, readout and release boundaries.
            var times = new double[96];
            for (int i = 1; i < times.Length; i++) times[i] = times[i - 1] + 1.0 / 30;
            return times;
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static int Index(int x, int y) => (y + OriginY) * Width + x + OriginX;
        private bool Covered(int x, int y) =>
            (uint)(x + OriginX) < Width && (uint)(y + OriginY) < Height && covered[Index(x, y)];

        private bool ReadBody()
        {
            var transform = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            // A snapshot keeps the initial projection when the actor walks away.
            if (version >= 0 && !timeline.BindingFor(PixelFxStage.Single, 0).Follow) transform = lastProjection;
            if (mask == null || !mask.TryProject(transform, out var projection)) return false;
            if (version == mask.Version && transform.Equals(lastProjection)) return hasBody;
            version = mask.Version;
            lastProjection = transform;
            hasBody = false;
            edgeCount = 0;
            bits?.ClearBirths();
            var bounds = projection.Bounds();
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < -OriginY ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return false;

            left = bounds.xMin;
            right = bounds.xMax;
            top = bounds.yMin;
            bottom = bounds.yMax;
            Array.Clear(covered, 0, covered.Length);
            for (int y = top; y < bottom; y++)
            {
                int first = right, last = left - 1;
                for (int x = left; x < right; x++)
                {
                    if (projection.Sample(x + 0.5, y + 0.5).a == 0) continue;
                    covered[Index(x, y)] = true;
                    first = Min(first, x);
                    last = x;
                    hasBody = true;
                }
                rows[y + OriginY] = (first, last);
            }
            if (!hasBody) return false;

            // One exterior pixel in the projected grid, including holes in the sprite.
            for (int y = Max(-OriginY, top - 1); y <= Min(Height - OriginY - 1, bottom); y++)
            {
                double u = Clamp((y + 0.5 - (top - 3)) / (bottom + 4.0 - top));
                arrival[y + OriginY] = Start + (End - Start) * Acos(1 - 2 * u) / PI;
                for (int x = Max(-OriginX, left - 1); x <= Min(Width - OriginX - 1, right); x++)
                {
                    if (!Covered(x, y) && (Covered(x - 1, y) || Covered(x + 1, y)
                        || Covered(x, y - 1) || Covered(x, y + 1)))
                        outline[edgeCount++] = (x, y);
                }
                if (bits == null || y < top || y >= bottom || (y - top) % 3 != 0) continue;
                var row = rows[y + OriginY];
                if (row.Right < row.Left) continue;
                EmitBit(row.Left - 1, y, -1);
                EmitBit(row.Right + 1, y, 1);
            }
            return true;
        }

        private void EmitBit(int x, int y, int side)
        {
            if (PixelFxRandom.At(timeline.Settings.seed, y, side) >= 0.6) return;
            bits.Mote(arrival[y + OriginY], x, y, side * (30 + 50 * PixelFxRandom.At(y, side, 3)),
                -10 + 20 * PixelFxRandom.At(y, side, 4), 0.2 + 0.15 * PixelFxRandom.At(y, side, 5),
                PixelFxRandom.At(y, side, 6) < 0.4 ? White : colors[5], 0.6);
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength)
        {
            if (!ReadBody())
            {
                Array.Clear(pixels, 0, pixels.Length);
                return;
            }
            painter.Clear();
            double t = Times[(int)Round(seconds * 30) % Times.Length];
            // The library supplies a stand-in only when there is no scene actor.
            if (timeline.ActorMask == null)
                mask.DrawFill(painter, 0, 0, 32, 0, static (source, _) =>
                    Rgb(source.r, source.g, source.b));

            double u = Clamp(t / Lock);
            double locked = u <= 0 ? 0 : u >= 1 ? 1 : 1 + 3.2 * Pow(u - 1, 3) + 2.2 * Pow(u - 1, 2);
            double spread = (1 - locked) * 14 + Pow(Clamp((t - Release) / 0.45), 3) * 12;
            bool visible = !(t > Release + 0.45 || (t > Release + 0.25 && (int)Floor((t - Release) * 20) % 2 == 1));
            if (visible) DrawBrackets(t, spread);
            if (t >= Lock && t < Lock + 0.3) DrawLockFlash((t - Lock) / 0.3);
            if (t > Start) DrawOutline(t);
            double progress = Clamp((t - Start) / (End - Start));
            if (t > Start && t < End) DrawStrip(progress);
            if (visible && t > Lock) DrawReadout(t, spread, progress);
            bits?.Draw(painter, t, -40, -58, 68, 9);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawOutline(double t)
        {
            double sinceDone = ((t - Done) % Cycle + Cycle) % Cycle;
            bool pulse = sinceDone < 0.3 && 1 - sinceDone / 0.3 > 0.4;
            double erase = top - 2 + (bottom - top + 4) * Clamp((t - Release) / 0.4);
            for (int i = 0; i < edgeCount; i++)
            {
                var (x, y) = outline[i];
                double age = t - arrival[y + OriginY];
                if (age < 0 || (t > Release && y < erase)) continue;
                uint ink = pulse || age < 0.07 ? White : age < 0.25 ? colors[6] : age < 0.6 ? colors[5]
                    : t > Release - 0.3 ? colors[3] : colors[4];
                painter.Dot(x, y, ink);
            }
        }

        private void DrawStrip(double progress)
        {
            int y = (int)Floor(top - 3 + (bottom - top + 4) * (-(Cos(PI * progress) - 1) / 2));
            for (int k = 1; k <= 5; k++)
            {
                if (y - k < top || y - k >= bottom) continue;
                var row = rows[y - k + OriginY];
                for (int x = row.Left; x <= row.Right; x++)
                    if (Covered(x, y - k))
                        painter.BlendPixel(x + 0.5, y - k + 0.5, k < 2 ? colors[6] : colors[5], 0.55 - k * 0.09);
            }
            var span = y >= top && y < bottom ? rows[y + OriginY] : (Left: 0, Right: -1);
            for (int x = left - 6; x <= right + 5; x++)
            {
                painter.Dot(x, y, x >= span.Left && x <= span.Right ? White : colors[6]);
                painter.BlendPixel(x + 0.5, y - 0.5, colors[5], 0.35);
            }
            painter.GlowLine(left - 4, y, right + 3, y, 6, colors[5], 0.45);
            if (span.Right < span.Left) return;
            ExplosionDrawing.Sparkle(painter, span.Left - 0.5, y + 0.5, 2, colors[6], colors[5], 0.3);
            ExplosionDrawing.Sparkle(painter, span.Right + 1.5, y + 0.5, 2, colors[6], colors[5], 0.3);
        }
    }
}
