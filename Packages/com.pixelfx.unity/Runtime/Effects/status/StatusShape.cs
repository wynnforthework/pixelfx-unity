using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Project the current Simple sprite onto the effect grid. Patch PixelFX 5294518 status/_lib.js.
    // Coordinates inside the shape start at the sprite rect's top left, including transparent padding.
    internal sealed class StatusShape
    {
        private readonly PixelFxTimeline timeline;
        private readonly PixelFxActorMask mask;
        private readonly RectInt canvas;
        private readonly bool drawActor;
        private int maskVersion = -1;
        private Matrix4x4 lastTransform;
        private uint[] cells = Array.Empty<uint>();
        private (int Left, int Right)[] spans = Array.Empty<(int, int)>();

        internal int Left { get; private set; }
        internal int Top { get; private set; }
        internal int Width { get; private set; }
        internal int Height { get; private set; }
        internal bool HasBody { get; private set; }
        internal bool FitsCanvas { get; private set; }

        internal StatusShape(PixelFxTimeline timeline)
        {
            this.timeline = timeline;
            var (width, height, originX, originY) = timeline.Definition.Canvas;
            canvas = new RectInt(-originX, -originY, width, height);
            drawActor = timeline.PreviewActor && timeline.ActorMask == null;
            mask = drawActor ? HitFlashPreviewActor.CreateMask() : timeline.ActorMask;
        }

        internal bool Refresh()
        {
            if (mask == null) return false;
            var transform = drawActor ? Matrix4x4.identity : timeline.ActorToSurface;
            if (maskVersion == mask.Version && lastTransform.Equals(transform)) return false;
            maskVersion = mask.Version;
            lastTransform = transform;
            HasBody = false;
            FitsCanvas = false;
            Width = Height = 0;
            if (!mask.TryProject(transform, out var projection)) return true;

            // Bound the cache by the effect canvas even for very large, rotated or offscreen sprites.
            var rect = projection.Bounds();
            FitsCanvas = rect.xMin >= canvas.xMin && rect.xMax <= canvas.xMax &&
                rect.yMin >= canvas.yMin && rect.yMax <= canvas.yMax;
            Left = Max(canvas.xMin, rect.xMin);
            Top = Max(canvas.yMin, rect.yMin);
            Width = Max(0, Min(canvas.xMax, rect.xMax) - Left);
            Height = Max(0, Min(canvas.yMax, rect.yMax) - Top);
            if (Width == 0 || Height == 0) return true;
            if (cells.Length < Width * Height) cells = new uint[Width * Height];
            if (spans.Length < Height) spans = new (int, int)[Height];
            for (int y = 0; y < Height; y++)
            {
                int left = -1, right = -1;
                for (int x = 0; x < Width; x++)
                {
                    var c = projection.Sample(Left + x + 0.5, Top + y + 0.5);
                    cells[y * Width + x] = c.a == 0 ? 0 : Rgb(c.r, c.g, c.b);
                    if (c.a == 0) continue;
                    if (left < 0) left = x;
                    right = x;
                }
                spans[y] = (left, right);
                if (left >= 0) HasBody = true;
            }
            return true;
        }

        internal bool Covered(int x, int y) =>
            (uint)x < Width && (uint)y < Height && cells[y * Width + x] != 0;

        internal uint ColorAt(int x, int y) => Covered(x, y) ? cells[y * Width + x] : 0;

        internal double Luma(int x, int y)
        {
            uint c = ColorAt(x, y);
            return (0.299 * Channel(c, 0) + 0.587 * Channel(c, 8) + 0.114 * Channel(c, 16)) / 255;
        }

        // Prefer the authored row. Gaps in an animated sprite use the closest occupied row.
        internal (int X, int Y) Edge(double fraction, int side, bool inset = true)
        {
            int row = Min(Height - 1, (int)Floor(Height * fraction + 0.5));
            for (int d = 0; d < Height; d++)
            {
                int y = row - d;
                if (y < 0 || spans[y].Left < 0) y = row + d;
                if (y >= Height || spans[y].Left < 0) continue;
                int x = side < 0 ? spans[y].Left : spans[y].Right;
                return (inset && Covered(x - side, y) ? x - side : x, y);
            }
            return default;
        }

        internal void DrawTint(PixelPainter painter, uint color, double alpha)
        {
            if (!HasBody || (!drawActor && alpha <= 0)) return;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                uint ink = cells[y * Width + x];
                if (ink == 0) continue;
                if (drawActor) painter.Dot(Left + x, Top + y, ink);
                if (alpha > 0) painter.BlendPixel(Left + x, Top + y, color, alpha);
            }
        }
    }
}
