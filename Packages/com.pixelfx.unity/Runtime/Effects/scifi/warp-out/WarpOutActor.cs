using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class WarpOutEffect
    {
        private sealed partial class Simulation : ExplosionParticles
        {
            private struct Fragment
            {
                internal double X, Y, Vx, Vy, Release, Jitter;
                internal int StartY;
                internal uint Ink;
                internal bool Rim, Free;
            }

            private readonly PixelFxTimeline timeline;
            private readonly PixelFxActorMask mask;
            private readonly PixelPainter painter;
            private readonly uint[] colors;
            private readonly bool full;
            private Fragment[] bits = Array.Empty<Fragment>();
            private (int X, int Y)[] edge = Array.Empty<(int, int)>();
            private int bitCount, remaining, edgeCount, version = -1;
            private Matrix4x4 transform;

            internal Simulation(WarpOutEffect effect)
                : base(effect.timeline.Settings.seed, default, 0, (White, effect.colors[6], effect.colors[5], effect.colors[4]))
            {
                timeline = effect.timeline;
                painter = effect.painter;
                colors = effect.colors;
                full = timeline.Quality == PixelFxQuality.Full;
                mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
            }

            internal void Sample(double t)
            {
                var current = timeline.ActorMask == null ? Matrix4x4.identity : timeline.ActorToSurface;
                if (mask != null && (version != mask.Version || !transform.Equals(current)))
                {
                    version = mask.Version;
                    transform = current;
                    if (time > 0) Advance(0);
                    else ResetEmission();
                }
                Advance(t);
                // Keep ownership through the empty tail. The player restores the source on stop or completion.
                timeline.HasReplacement = bitCount > 0 && time >= Flash;
            }

            protected override void ResetEmission()
            {
                random = new PixelFxRandom(timeline.Settings.seed);
                flashLight = flashCore = liftLight = 0;
                bitCount = remaining = edgeCount = 0;
                if (mask == null || !mask.TryProject(transform, out var projection)) return;
                var bounds = projection.Bounds();
                if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < Top ||
                    bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return;

                int capacity = bounds.width * bounds.height;
                if (bits.Length < capacity) bits = new Fragment[capacity];
                int padded = (bounds.width + 2) * (bounds.height + 2);
                if (edge.Length < padded) edge = new (int, int)[padded];
                for (int y = bounds.yMin - 1; y <= bounds.yMax; y++)
                for (int x = bounds.xMin - 1; x <= bounds.xMax; x++)
                {
                    var c = x < bounds.xMin || x >= bounds.xMax || y < bounds.yMin || y >= bounds.yMax
                        ? default : projection.Sample(x + 0.5, y + 0.5);
                    if (c.a == 0)
                    {
                        if (projection.IsOuterEdge(x + 0.5, y + 0.5)) edge[edgeCount++] = (x, y);
                        continue;
                    }
                    double row = (y - bounds.yMin) / (double)bounds.height;
                    bits[bitCount++] = new Fragment
                    {
                        X = x, Y = y, StartY = y, Ink = Rgb(c.r, c.g, c.b),
                        Release = BreakStart + row * (BreakEnd - BreakStart - 0.12) + random.Range(0, 0.12),
                        Jitter = random.Range(0, 1), Rim = projection.IsInnerEdge(x + 0.5, y + 0.5)
                    };
                }
                remaining = bitCount;
            }

            private void UpdateFragments()
            {
                // Reverse release order shares the source RNG with the sparks. Keep the original draw order.
                for (int i = bitCount - 1; i >= 0; i--)
                {
                    ref var bit = ref bits[i];
                    if (time < bit.Release || (bit.Free && bit.Y < Top + 2)) continue;
                    if (!bit.Free)
                    {
                        bit.Free = true;
                        bit.Vx = (bit.X + 0.5) * random.Range(1.5, 4) + random.Range(-10, 10);
                        bit.Vy = (bit.Y + 19) * random.Range(0.5, 1.5) - random.Range(10, 40);
                    }
                    bit.Vy -= 560 * Step;
                    bit.Vx += (-(bit.X + 0.5) * 14 - bit.Vx * 3) * Step;
                    bit.X += bit.Vx * Step;
                    bit.Y += bit.Vy * Step;
                    if (bit.Y < Top + 2) remaining--;
                }
            }

            internal void DrawPreviewActor()
            {
                for (int i = 0; i < bitCount; i++) painter.Dot(bits[i].X, bits[i].Y, bits[i].Ink);
            }

            private void DrawCharge()
            {
                double k = Clamp(time / Flash);
                int frame = (int)Floor(time * 24);
                for (int i = 0; i < edgeCount; i++)
                {
                    var (x, y) = edge[i];
                    if (PixelFxRandom.At(x, y, frame) < 0.25 + 0.7 * k)
                        painter.Dot(x, y, k > 0.7 && PixelFxRandom.At(x, y, frame, 1) < 0.5 ? White : colors[5]);
                }
                painter.Glow(0, -20, 26, colors[4], 0.4 * k);
            }

            private void DrawBreakup()
            {
                var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
                Color32 tint = actor == null ? Color.white : actor.color;
                double age = time - Flash;
                for (int i = 0; i < bitCount; i++)
                {
                    ref readonly var b = ref bits[i];
                    if (b.Free) continue;
                    bool scan = ((b.StartY + (int)Floor(time * 40)) & 3) == 0;
                    uint source = Rgb((Channel(b.Ink, 0) * tint.r + 127) / 255,
                        (Channel(b.Ink, 8) * tint.g + 127) / 255, (Channel(b.Ink, 16) * tint.b + 127) / 255);
                    uint ink = age < 0.07 || b.Release - time < 0.06 ? White : age < 0.16 || b.Rim ? colors[6] :
                        Mix(source, colors[scan ? 6 : 5], scan ? 0.6 : 0.45);
                    if (tint.a == 255) painter.Dot(b.X, b.Y, ink);
                    else painter.BlendPixel(b.X, b.Y, ink, tint.a / 255.0);
                }
                for (int i = 0; i < bitCount; i++)
                {
                    ref readonly var b = ref bits[i];
                    if (!b.Free || b.Y < Top + 2) continue;
                    double length = Min(8, Abs(b.Vy) * 0.02), k = Clamp((b.Y - Top) / (b.StartY - Top));
                    uint head = k > 0.75 ? White : colors[k > 0.4 ? 6 : 5];
                    if (full && length >= 1 && b.Jitter < 0.33)
                        painter.Line(b.X, b.Y, b.X - b.Vx * 0.01, b.Y + length, (head, colors),
                            static (u, s) => (u < 0.25 ? s.head : s.colors[u < 0.6 ? 5 : 3], 1));
                    else if (b.Jitter < 0.75 || k > 0.6) painter.Dot(b.X, b.Y, b.Jitter > 0.9 ? White : head);
                }
            }
        }
    }
}
