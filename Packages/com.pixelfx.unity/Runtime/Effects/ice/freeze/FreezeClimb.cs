using System;
using System.Collections.Generic;
using UnityEngine;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class FreezeEffect
    {
        private struct Cell
        {
            internal int X, Y;
            internal uint Ice;
            internal float Distance;
            internal bool Rim, Visited;
        }

        private struct Feather
        {
            internal int X, Y, Dx, Dy, Length;
            internal double At;
        }

        // Only occupied cells participate in the flood. The one-pixel border lets
        // the four neighbours of a clipped sprite be sampled without wrapping.
        private const int Stride = Width + 2;
        private int[] grid;
        private Cell[] cells = Array.Empty<Cell>();
        private int count, actorHeight, top;
        private readonly List<int> open = new List<int>(64);
        private readonly List<(float At, int Index)> order = new List<(float, int)>(512);
        private readonly List<Feather> feathers = new List<Feather>(64);
        private int maskVersion = -1;
        private Matrix4x4 projection;
        private PixelFxRandom afterClimb;

        private static int Index(int x, int y) => (y + OriginY + 1) * Stride + x + OriginX + 1;

        private bool UpdateFrost()
        {
            var mask = timeline.ActorMask;
            int version = mask?.Version ?? 0;
            if (version == maskVersion && projection == timeline.ActorToSurface) return false;
            maskVersion = version;
            projection = timeline.ActorToSurface;
            afterClimb = new PixelFxRandom(timeline.Settings.seed);
            order.Clear();
            feathers.Clear();
            actorHeight = 38;
            if (mask == null || !mask.TryProject(projection, out var sprite)) return true;

            grid ??= new int[Stride * (Height + 2)];
            for (int i = 0; i < count; i++) grid[Index(cells[i].X, cells[i].Y)] = 0;
            count = 0;
            top = Height;
            int bottom = -OriginY;
            for (int y = -OriginY; y < Height - OriginY; y++)
            for (int x = -OriginX; x < Width - OriginX; x++)
            {
                var pixel = sprite.Sample(x + 0.5, y + 0.5);
                if (pixel.a == 0) continue;
                if (cells.Length == count) Array.Resize(ref cells, Max(512, count * 2));
                top = Min(top, y);
                bottom = y;
                double luma = (0.299 * pixel.r + 0.587 * pixel.g + 0.114 * pixel.b) / 255;
                int shade = Min(7, Round(luma < 0.12 ? 2 : 2 + luma * 5.2));
                int p = Index(x, y);
                if (grid[p - 1] == 0 || grid[p - Stride] == 0)
                    shade = Min(7, Array.IndexOf(colors, colors[shade]) + 1);
                cells[count] = new Cell
                {
                    X = x, Y = y, Ice = Mix(colors[shade], colors[6], 0.2), Distance = float.PositiveInfinity
                };
                grid[p] = ++count;
            }
            if (count == 0) return true;
            actorHeight = bottom - top + 1;
            Flood(bottom);
            return true;
        }

        private void Flood(int bottom)
        {
            for (int i = 0; i < count; i++)
            {
                ref var cell = ref cells[i];
                int p = Index(cell.X, cell.Y);
                cell.Rim = grid[p - 1] == 0 || grid[p + 1] == 0 || grid[p - Stride] == 0;
                if (grid[p + Stride] != 0 || cell.Y < bottom - 3) continue;
                cell.Distance = (float)afterClimb.Range(0, 1.5);
                open.Add(i);
            }

            // Preserve the upstream tie order and float32 rounding. Even a visited
            // neighbour consumes a draw from the shared crack/particle stream.
            float longest = 0;
            while (open.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++)
                    if (cells[open[i]].Distance < cells[open[best]].Distance) best = i;
                int index = open[best];
                open[best] = open[open.Count - 1];
                open.RemoveAt(open.Count - 1);
                ref var cell = ref cells[index];
                if (cell.Visited) continue;
                cell.Visited = true;
                longest = Max(longest, cell.Distance);
                int p = Index(cell.X, cell.Y);
                Visit(p + 1, cell.Distance, 1.3);
                Visit(p - 1, cell.Distance, 1.3);
                Visit(p - Stride, cell.Distance, 1);
                Visit(p + Stride, cell.Distance, 1.3);
            }
            for (int i = 0; i < count; i++)
            {
                if (!cells[i].Visited) continue;
                double t = longest > 0 ? Pow(cells[i].Distance / (double)longest, 0.85) : 0;
                order.Add(((float)(ClimbStart + (ClimbEnd - ClimbStart) * t), i));
            }
            order.Sort();
            if (!full) return;
            foreach (var entry in order)
            {
                var c = cells[entry.Index];
                if (!c.Rim || c.Y > bottom - 2) continue;
                // Anchor the noise to the original 24 x 38 actor grid, including
                // its transparent margins, even for a trimmed Unity sprite.
                int key = (c.Y + 38) * 24 + c.X + 12;
                if (PixelFxRandom.At(key, timeline.Settings.seed, 3) > 0.42) continue;
                int p = Index(c.X, c.Y);
                int dx = grid[p - 1] == 0 ? -1 : grid[p + 1] == 0 ? 1 : PixelFxRandom.At(key, 9) < 0.5 ? -1 : 1;
                int dy = grid[p - Stride] == 0 || PixelFxRandom.At(key, 4) < 0.5 ? -1 : 0;
                feathers.Add(new Feather
                {
                    X = c.X + dx, Y = c.Y + dy, Dx = dx, Dy = dy,
                    Length = 1 + (int)(PixelFxRandom.At(key, 7) * 2.6), At = entry.At + 0.04
                });
            }
        }

        private void Visit(int p, double from, double cost)
        {
            int i = grid[p] - 1;
            if (i < 0) return;
            ref var cell = ref cells[i];
            double weight = (cell.Rim ? 0.55 : 1) * cost + afterClimb.Range(0, 1.5);
            if (from + weight >= cell.Distance) return;
            cell.Distance = (float)(from + weight);
            open.Add(i);
        }

        private void EmitClimb()
        {
            int lo = 0;
            while (lo < order.Count && order[lo].At < time - 0.06) lo++;
            int hi = lo;
            while (hi < order.Count && order[hi].At <= time) hi++;
            if (hi == lo) return;
            if (Chance(0.45))
            {
                var c = cells[order[(int)random.Range(lo, hi)].Index];
                Spawn(Kind.Star, c.X + 0.5, c.Y, random.Range(-8, 8), -random.Range(0, 18),
                    random.Range(0.2, 0.42), Chance(0.5) ? colors[6] : White, random.Range(0.6, 1.9));
            }
            if (Chance(0.12))
            {
                var c = cells[order[(int)random.Range(lo, hi)].Index];
                Spawn(Kind.Flake, c.X, c.Y, random.Range(-20, 20), -random.Range(10, 30),
                    random.Range(0.5, 0.9), colors[6], random.Range(0.5, 1.2));
            }
        }

        private void DrawCharacter()
        {
            double k = Clamp((time - Burst) / Thaw);
            double thaw = k * k * (actorHeight + 2) - 2;
            foreach (var entry in order)
            {
                double age = time - entry.At;
                if (age < 0) break;
                var c = cells[entry.Index];
                if (c.Y - top < thaw) continue;
                painter.Dot(c.X, c.Y, broken && c.Y - top < thaw + 1.2 ? colors[7]
                    : age < 0.016 ? White : age < 0.045 ? colors[6] : c.Ice);
                if (age < 0.03) painter.Light(c.X, c.Y, colors[6], 0.3);
            }
            if (broken) return;
            foreach (var f in feathers)
            {
                int length = Round(f.Length * Clamp((time - f.At) / 0.08));
                for (int j = 0; j < length; j++)
                    painter.Dot(f.X + f.Dx * j, f.Y + f.Dy * j, j == length - 1 ? White : colors[6]);
            }
        }
    }
}
