using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class RespawnBeamEffect
    {
        private struct BodyPixel
        {
            internal int X, Y;
            internal uint Ink;
            internal bool Edge;
            internal double Arrival;
        }

        private readonly PixelFxActorMask mask;
        private Matrix4x4 lastTransform;
        private int version = -1, bodyCount, rimCount, bodyTop = -38, bodyHeight = 38;
        private BodyPixel[] body = Array.Empty<BodyPixel>();
        private (int X, int Y)[] rim = Array.Empty<(int, int)>();

        private void RefreshBody()
        {
            var transform = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
            if (mask == null || (version == mask.Version && transform.Equals(lastTransform))) return;
            version = mask.Version;
            lastTransform = transform;
            // Scan sparks and the final burst depend on the silhouette. Replay if the projection changes.
            if (time > 0) Advance(0);
            bodyCount = rimCount = 0;
            bodyTop = -38;
            bodyHeight = 38;
            if (!mask.TryProject(transform, out var projection)) return;
            var bounds = projection.Bounds();
            if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < Top ||
                bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return;

            int capacity = (bounds.width + 2) * (bounds.height + 2);
            if (body.Length < capacity)
            {
                body = new BodyPixel[capacity];
                rim = new (int, int)[capacity];
            }

            // Match spawn/_lib.js row order, including the one-pixel border and internal holes.
            for (int y = bounds.yMin - 1; y <= bounds.yMax; y++)
            {
                double progress = Clamp((bounds.yMax - y) / (bounds.height + 2.0));
                double arrival = Start + Scan * Acos(1 - 2 * progress) / PI;
                for (int x = bounds.xMin - 1; x <= bounds.xMax; x++)
                {
                    var c = projection.Sample(x + 0.5, y + 0.5);
                    bool left = projection.Sample(x - 0.5, y + 0.5).a != 0;
                    bool right = projection.Sample(x + 1.5, y + 0.5).a != 0;
                    bool up = projection.Sample(x + 0.5, y - 0.5).a != 0;
                    bool down = projection.Sample(x + 0.5, y + 1.5).a != 0;
                    if (c.a == 0)
                    {
                        if (left || right || up || down) rim[rimCount++] = (x, y);
                        continue;
                    }
                    body[bodyCount++] = new BodyPixel
                    {
                        X = x, Y = y, Ink = Rgb(c.r, c.g, c.b), Arrival = arrival,
                        Edge = !(left && right && up && down)
                    };
                }
            }
            if (bodyCount == 0) return;
            bodyTop = bounds.yMin;
            bodyHeight = bounds.height;
        }

        private double ScanY() => bodyTop + bodyHeight -
            (1 - Cos(PI * Clamp((time - Start) / Scan))) / 2 * (bodyHeight + 2);

        private void DrawScan(double width)
        {
            if (time < Start) return;
            if (time < Done + 0.05) DrawRows();
            else if (timeline.ActorMask == null && timeline.PreviewActor)
            {
                // Standalone previews have no SpriteRenderer to resume drawing the actor.
                for (int i = 0; i < bodyCount; i++) painter.Dot(body[i].X, body[i].Y, body[i].Ink);
            }
            if (time < Done)
            {
                double y = ScanY();
                painter.Line(-width - 2, y, width + 2, y, colors[5],
                    static (u, ink) => (Abs(u - 0.5) < 0.35 ? White : ink, 1.0));
                painter.Line(-width, y + 1, width, y + 1, colors[4], 0.6);
                painter.GlowLine(-width, y, width, y, 6, colors[5], 0.6);
            }
            double k = (time - Done) / 0.25;
            if (k <= 0 || k >= 1 || bodyCount == 0) return;
            for (int i = 0; i < rimCount; i++)
                painter.Dot(rim[i].X, rim[i].Y, k < 0.4 ? White : colors[5], 1.2 - k);
            ExplosionDrawing.Sparkle(painter, 6, bodyTop + 6, Round(6 * (1 - k)), White, colors[5], 0.5);
        }

        private void DrawRows()
        {
            var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
            Color32 tint = actor != null ? actor.color : Color.white;
            int frame = (int)(time * 30);
            for (int i = 0; i < bodyCount; i++)
            {
                ref readonly var pixel = ref body[i];
                double age = time - pixel.Arrival;
                if (age < 0) continue;
                int row = pixel.Y - bodyTop;
                int dx = age < 0.12 && PixelFxRandom.At(row, frame, 9) < 0.3
                    ? (PixelFxRandom.At(row, frame, 4) < 0.5 ? -2 : 2) : 0;
                uint source = Rgb((Channel(pixel.Ink, 0) * tint.r + 127) / 255,
                    (Channel(pixel.Ink, 8) * tint.g + 127) / 255, (Channel(pixel.Ink, 16) * tint.b + 127) / 255);
                uint ink = pixel.Edge && age < 0.3 ? colors[6] : age < 0.05 ? White : age < 0.14 ? colors[5] :
                    age < 0.3 ? Mix(source, colors[5], 0.5 * (1 - (age - 0.14) / 0.16)) : source;
                if (tint.a == 255) painter.Dot(pixel.X + dx, pixel.Y, ink);
                else painter.BlendPixel(pixel.X + dx, pixel.Y, ink, tint.a / 255.0);
            }
        }
    }
}
