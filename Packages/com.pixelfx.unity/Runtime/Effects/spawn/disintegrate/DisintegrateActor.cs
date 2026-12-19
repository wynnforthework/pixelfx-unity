using System;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Pixel order and 4-neighbour outline follow Patch PixelFX spawn/_lib.js.
    internal sealed partial class DisintegrateEffect
    {
        private sealed partial class Simulation : ExplosionParticles
        {
            private struct Cell
            {
                internal int X, Y;
                internal uint Ink;
                internal double Key;
                internal bool Edge, Gone;
            }

            private readonly PixelFxTimeline timeline;
            private readonly PixelFxActorMask mask;
            private readonly PixelPainter painter;
            private readonly uint[] colors;
            private readonly bool full;
            private readonly double wind;
            private readonly uint[][] cooling;
            private Cell[] cells = Array.Empty<Cell>();
            private int[] body = Array.Empty<int>(), rim = Array.Empty<int>();
            private int count, rimCount, remaining, stride, top, height, version = -1;
            private Matrix4x4 transform;

            internal Simulation(DisintegrateEffect effect)
                : base(effect.timeline.Settings.seed, default, 0, default)
            {
                timeline = effect.timeline;
                painter = effect.painter;
                colors = effect.colors;
                full = timeline.Quality == PixelFxQuality.Full;
                wind = timeline.Settings.windStrength;
                mask = timeline.ActorMask ?? (timeline.PreviewActor ? HitFlashPreviewActor.CreateMask() : null);
                var accent = Array.ConvertAll(timeline.Settings.glowPalette, c => Hex(PixelFxLibrary.Pack(c)));
                cooling = new[]
                {
                    new[] { colors[6], colors[5], colors[5], colors[4] },
                    new[] { accent[2], accent[1], accent[1], accent[0] },
                    new[] { White, colors[6], colors[5], colors[5] }
                };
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
                // Keep the original hidden after the last cell leaves, until playback releases it.
                timeline.HasReplacement = count > 0 && time >= Handoff;
            }

            protected override void ResetEmission()
            {
                count = rimCount = remaining = moteCount = 0;
                flashLight = flashCore = 0;
                if (mask == null || !mask.TryProject(transform, out var projection)) return;
                var bounds = projection.Bounds();
                if (bounds.width <= 0 || bounds.height <= 0 || bounds.xMin < -OriginX || bounds.yMin < -OriginY ||
                    bounds.xMax > Width - OriginX || bounds.yMax > Height - OriginY) return;

                top = bounds.yMin;
                height = bounds.height;
                stride = bounds.width + 2;
                int size = stride * (height + 2);
                if (cells.Length < size)
                {
                    cells = new Cell[size];
                    body = new int[size];
                    rim = new int[size];
                }
                else Array.Clear(cells, 0, size);

                // One empty border lets the peel and outline use the projected pixel grid,
                // including holes, flipped sprites and non-native display sizes.
                for (int y = 0; y < height; y++)
                for (int x = 0; x < bounds.width; x++)
                {
                    var color = projection.Sample(bounds.xMin + x + 0.5, top + y + 0.5);
                    if (color.a != 0) cells[(y + 1) * stride + x + 1].Ink = Rgb(color.r, color.g, color.b);
                }
                for (int i = 0; i < size; i++)
                {
                    ref var cell = ref cells[i];
                    int mx = i % stride - 1, my = i / stride - 1;
                    cell.X = bounds.xMin + mx;
                    cell.Y = top + my;
                    if (cell.Ink == 0)
                    {
                        if ((i > 0 && cells[i - 1].Ink != 0) || (i + 1 < size && cells[i + 1].Ink != 0) ||
                            (i >= stride && cells[i - stride].Ink != 0) || (i + stride < size && cells[i + stride].Ink != 0))
                            rim[rimCount++] = i;
                        continue;
                    }
                    cell.Edge = cells[i - 1].Ink == 0 || cells[i + 1].Ink == 0 ||
                        cells[i - stride].Ink == 0 || cells[i + stride].Ink == 0;
                    cell.Key = my / (double)height + 0.14 * (PixelFxRandom.At(mx, my, 3) - 0.5)
                        + 0.05 * FireDrawing.Noise(mx * 0.45, 7) - (cell.Edge ? 0.03 : 0);
                    body[count++] = i;
                }
                remaining = count;
                if (full && motes.Length < count) motes = new Mote[count];
            }

            private static uint Tint(uint ink, Color32 tint)
            {
                return Rgb((Channel(ink, 0) * tint.r + 127) / 255, (Channel(ink, 8) * tint.g + 127) / 255,
                    (Channel(ink, 16) * tint.b + 127) / 255);
            }

            internal void DrawBody()
            {
                if (time < Handoff && timeline.PreviewActor && timeline.ActorMask == null)
                    for (int i = 0; i < count; i++)
                    {
                        ref var c = ref cells[body[i]];
                        painter.Dot(c.X, c.Y, c.Ink);
                    }
                if (time < Flash)
                {
                    double k = time / Flash;
                    int frame = (int)Floor(time * 30);
                    for (int i = 0; i < rimCount; i++)
                    {
                        int index = rim[i], mx = index % stride - 1, my = index / stride - 1;
                        double h = PixelFxRandom.At(mx * 61 + my, frame, 7);
                        if (h < 0.12 + 0.62 * k * k)
                            painter.Dot(cells[index].X, cells[index].Y, k > 0.72 && PixelFxRandom.At(mx, my, frame) < 0.5
                                ? White : colors[h < 0.2 ? 6 : 5]);
                    }
                    painter.Glow(0, Core, 26, colors[4], 0.42 * k);
                    painter.Glow(0, Core, 12, colors[6], 0.25 * k * k);
                }
                if (time < Handoff) return;
                double f = Front(time), shake = time < Flash ? (Floor(time * 60) % 2 == 1 ? 0.6 : -0.6) : 0;
                bool white = time >= Flash && time < Start;
                var actor = timeline.BindingFor(PixelFxStage.Single, 0).Actor;
                Color32 tint = actor == null ? Color.white : actor.color;
                for (int i = 0; i < count && remaining > 0; i++)
                {
                    int index = body[i];
                    ref var b = ref cells[index];
                    if (b.Gone) continue;
                    uint source = Tint(b.Ink, tint), ink;
                    if (white) ink = b.Edge ? colors[6] : White;
                    else if (time < Flash) ink = b.Edge ? Mix(source, colors[6], 0.7) : Mix(source, colors[5], 0.25);
                    else
                    {
                        double d = b.Key - f;
                        ref var above = ref cells[index - stride];
                        ink = (above.Ink == 0 || above.Gone) && d < 0.06 ? White :
                            d < 0.03 ? Mix(source, colors[6], 0.7) : d < 0.1 ? Mix(source, colors[5], 0.4) :
                            b.Edge ? Mix(source, colors[5], 0.5) : Mix(source, colors[4], 0.16);
                    }
                    if (tint.a == 255) painter.Dot(b.X + shake, b.Y, ink);
                    else painter.BlendPixel(b.X + shake, b.Y, ink, tint.a / 255.0);
                }
                if (white)
                {
                    painter.Glow(0, Core, 34, colors[5], 0.7);
                    ExplosionDrawing.Sparkle(painter, 0, Core - 3, 9, colors[6], colors[4], 0.5);
                }
                if (count > 0 && time >= Start && f < 1.05)
                {
                    double y = top + Clamp(f) * height, k = 1 - Smooth(0.85, 1.05, f);
                    painter.GlowLine(-10, y, 10, y, 8, colors[5], 0.32 * k);
                    painter.Glow(0, y, 22, colors[4], 0.2 * k);
                }
            }
        }
    }
}
