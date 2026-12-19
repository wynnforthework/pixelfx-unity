using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class WarpInEffect
    {
        private struct BodyPixel
        {
            internal int X, Y;
            internal uint Ink;
            internal bool Edge;
            internal double Arrival, Jitter;
        }

        private BodyPixel[] body = Array.Empty<BodyPixel>();
        private readonly (int Left, int Right)[] rows = new (int, int)[Height];
        private int bodyCount, bodyTop, maskVersion = -1;
        private Matrix4x4 lastTransform;
        private RectInt bounds;
        private PixelFxActorMask.Projection projection;

        private bool RefreshBody()
        {
            var transform = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            if (mask == null || (maskVersion == mask.Version && lastTransform.Equals(transform))) return false;
            maskVersion = mask.Version;
            lastTransform = transform;
            bodyCount = 0;
            bodyTop = -38;
            if (!mask.TryProject(transform, out projection)) return true;
            bounds = projection.Bounds();
            // A partial or empty reconstruction must never hide the original sprite.
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < Top ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return true;

            if (body.Length < bounds.width * bounds.height) body = new BodyPixel[bounds.width * bounds.height];
            bodyTop = bounds.yMin;
            // The default scan lands on the floor. Extend it for actors positioned below the anchor.
            int end = Max(1, bounds.yMax + 1);
            for (int y = bodyTop; y < bounds.yMax; y++)
            {
                int left = bounds.xMax, right = bounds.xMin - 1;
                double progress = Clamp((y + 0.5 - (bodyTop - 2)) / (end - (bodyTop - 2)));
                double arrival = Scan0 + (Scan1 - Scan0) * Acos(1 - 2 * progress) / PI;
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                {
                    var c = projection.Sample(x + 0.5, y + 0.5);
                    if (c.a == 0) continue;
                    left = Min(left, x);
                    right = x;
                    body[bodyCount++] = new BodyPixel
                    {
                        X = x, Y = y, Ink = Rgb(c.r, c.g, c.b),
                        Edge = projection.IsInnerEdge(x + 0.5, y + 0.5),
                        Arrival = arrival, Jitter = PixelFxRandom.At(seed, x - bounds.xMin, y - bodyTop)
                    };
                }
                rows[y + OriginY] = (left, right);
            }
            return true;
        }

        private int ScanRow(double t)
        {
            double k = Clamp((t - Scan0) / (Scan1 - Scan0));
            int end = bodyCount == 0 ? 1 : Max(1, bounds.yMax + 1);
            return (int)Floor(Lerp(bodyCount == 0 ? -40 : bodyTop - 2, end, (1 - Cos(PI * k)) / 2));
        }

        private bool TryRow(int y, out int left, out int right)
        {
            left = right = 0;
            if (bodyCount == 0 || y < bodyTop || y >= bounds.yMax) return false;
            (left, right) = rows[y + OriginY];
            return left <= right;
        }

        private void DrawBody(double t)
        {
            if (t < Scan0 - 0.2) return;
            int blink = (int)Floor(t * 24);
            var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
            Color32 tint = actor != null ? actor.color : Color.white;
            double alpha = tint.a / 255.0;
            double opacity = 0.8 * Smooth(Scan0 - 0.25, Scan0 - 0.05, t) * alpha;
            for (int i = 0; i < bodyCount; i++)
            {
                ref readonly var pixel = ref body[i];
                double age = t - pixel.Arrival;
                if (age < 0)
                {
                    if (pixel.Edge && PixelFxRandom.At(pixel.X, pixel.Y, blink) < 0.6)
                        painter.Dot(pixel.X, pixel.Y, colors[1], opacity);
                    continue;
                }

                double k = age / Cool;
                int dx = age < 0.06 && pixel.Jitter < 0.3 ? (pixel.Jitter < 0.15 ? -1 : 1) : 0;
                // Cool to the tinted sprite color without tinting the beam or its particles.
                uint source = Rgb((Channel(pixel.Ink, 0) * tint.r + 127) / 255,
                    (Channel(pixel.Ink, 8) * tint.g + 127) / 255, (Channel(pixel.Ink, 16) * tint.b + 127) / 255);
                uint ink = k < 0.18 ? White : k < 0.45 ? Mix(source, colors[6], 0.72) :
                    k < 0.75 ? Mix(source, colors[5], 0.38) : source;
                if (tint.a == 255) painter.Dot(pixel.X + dx, pixel.Y, ink);
                else painter.BlendPixel(pixel.X + dx, pixel.Y, ink, alpha);
                if (k < 0.5) painter.Light(pixel.X + dx, pixel.Y, colors[5], 0.22 * (1 - k / 0.5));
            }
        }

        private void DrawScanline(double t)
        {
            if (t < Scan0 || t > Scan1) return;
            int y = ScanRow(t);
            double w = WidthAt(t) * 1.5;
            bool occupied = TryRow(y, out int left, out int right);
            for (int x = (int)Floor(-w); x <= Ceiling(w); x++)
            {
                bool inside = occupied && x >= left && x <= right;
                painter.Dot(x, y, inside ? White : colors[6], inside ? 1 : 1 - Abs(x + 0.5) / (w + 1));
            }
            painter.GlowLine(-w, y, w, y, 5, colors[5], 0.5);
            if (!occupied) return;
            ExplosionDrawing.Sparkle(painter, left + 0.5, y, 2, colors[6], colors[5], 0.3);
            ExplosionDrawing.Sparkle(painter, right + 0.5, y, 2, colors[6], colors[5], 0.3);
        }

        private void DrawOutline(double alpha)
        {
            if (bodyCount == 0) return;
            for (int y = bounds.yMin - 1; y <= bounds.yMax; y++)
            for (int x = bounds.xMin - 1; x <= bounds.xMax; x++)
                if (projection.IsOuterEdge(x + 0.5, y + 0.5)) painter.Dot(x, y, colors[6], alpha);
        }
    }
}
