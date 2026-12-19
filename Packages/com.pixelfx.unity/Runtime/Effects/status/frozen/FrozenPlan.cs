using System.Collections.Generic;
using static System.Math;

namespace PixelFx
{
    // Geometry for Patch PixelFX 5294518 status/frozen.js. Rebuild only when the projected mask changes.
    internal sealed partial class FrozenEffect
    {
        private readonly StatusEyes eyes = new StatusEyes();
        private readonly List<(int X, int Y, int Side)> roots = new List<(int, int, int)>(64);
        private readonly List<(int X, int Y, double Growth)> ferns = new List<(int, int, double)>(160);
        private readonly List<(int X, int Y, int Depth)> snow = new List<(int, int, int)>(48);
        private readonly (int X, int Y, int Gap)[] hooks = new (int, int, int)[6];
        private readonly (int X, int Y, double Length, double Phase, int Cycle)[] icicles =
            new (int, int, double, double, int)[6];
        private int count;
        private double mouthX, mouthY;

        private void Plan()
        {
            int height = shape.Height;
            roots.Clear();
            ferns.Clear();
            snow.Clear();
            System.Array.Clear(hooks, 0, hooks.Length);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < shape.Width; x++)
            {
                if (!shape.Covered(x, y)) continue;
                if (y > height * 0.2 && y < height * 0.85)
                {
                    if (!shape.Covered(x - 1, y)) roots.Add((x, y, -1));
                    if (!shape.Covered(x + 1, y)) roots.Add((x, y, 1));
                }
                if (y < height * 0.6 && !shape.Covered(x, y - 1))
                    snow.Add((x, y, PixelFxRandom.At(x, seed, 3) < 0.45 ? 2 : 1));
                if (y <= 4 || y >= height * 0.72 || !shape.Covered(x, y - 1)) continue;
                int gap = 0;
                while (gap < 7 && y + 1 + gap < height && !shape.Covered(x, y + 1 + gap)) gap++;
                if (gap < 4) continue;
                if (y < height * 0.36)
                {
                    Consider(0, x, y, gap, true);
                    Consider(1, x, y, gap, false);
                }
                else
                {
                    bool left = x < shape.Width * 0.5, high = y < height * 0.5;
                    Consider((high ? 2 : 4) + (left ? 0 : 1), x, y, gap, left != high);
                }
            }

            var random = new PixelFxRandom(unchecked(seed * 11 + 1));
            OrderRoots(ref random);
            for (int i = 0; i < Min(6, roots.Count); i++) GrowFern(roots[i], ref random);
            count = 0;
            foreach (var hook in hooks)
            {
                if (hook.Gap == 0) continue;
                icicles[count] = (hook.X, hook.Y + 1, Min(hook.Gap - 1, random.Range(3, 5.5)),
                    random.Range(0, 1), count % 2 == 1 ? 1 : 2);
                count++;
            }
            eyes.Refresh(shape);
            mouthX = eyes.Count == 2 ? (eyes[0].Right + eyes[1].Left + 1) / 2.0 : shape.Width / 2.0;
            mouthY = eyes.Count == 2 ? Max(eyes[0].Bottom, eyes[1].Bottom) + 2 : height * 0.38;
        }

        private void Consider(int slot, int x, int y, int gap, bool left)
        {
            if (hooks[slot].Gap == 0 || (left ? x < hooks[slot].X : x > hooks[slot].X))
                hooks[slot] = (x, y, gap);
        }

        // The JS comparator draws a random sign at each comparison. Mirror V8's first run
        // and binary insertion for the stock actor. Very large custom masks use a linear shuffle.
        private void OrderRoots(ref PixelFxRandom r)
        {
            if (roots.Count < 2) return;
            if (roots.Count >= 64)
            {
                for (int j = roots.Count - 1; j > 0; j--)
                {
                    int k = (int)r.Range(0, j + 1);
                    (roots[j], roots[k]) = (roots[k], roots[j]);
                }
                return;
            }
            bool reverse = r.Range(0, 1) < 0.5;
            int run = 2;
            while (run < roots.Count && (r.Range(0, 1) < 0.5) == reverse) run++;
            if (reverse) roots.Reverse(0, run);
            for (int i = run; i < roots.Count; i++)
            {
                int lo = 0, hi = i;
                var item = roots[i];
                while (lo < hi)
                {
                    int mid = (lo + hi) >> 1;
                    if (r.Range(0, 1) < 0.5) hi = mid;
                    else lo = mid + 1;
                }
                for (int j = i; j > lo; j--) roots[j] = roots[j - 1];
                roots[lo] = item;
            }
        }

        private void GrowFern((int X, int Y, int Side) root, ref PixelFxRandom r)
        {
            double x = root.X, y = root.Y, angle = (root.Side < 0 ? -0.5 : PI + 0.5) + r.Range(-0.4, 0.4);
            for (int step = 0; step < 9; step++)
            {
                x += Cos(angle) * 1.1;
                y += Sin(angle) * 1.1;
                int col = (int)Floor(x + 0.5), row = (int)Floor(y + 0.5);
                if (!shape.Covered(col, row)) break;
                ferns.Add((col, row, step / 9.0));
                if (step % 2 == 1)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        double branch = angle + side * 1.05;
                        int len = 1 + (int)Floor(r.Range(0, 2) * (1 - step / 9.0) + 0.5);
                        for (int k = 1; k <= len; k++)
                        {
                            int bx = (int)Floor(x + Cos(branch) * k + 0.5), by = (int)Floor(y + Sin(branch) * k + 0.5);
                            if (shape.Covered(bx, by)) ferns.Add((bx, by, (step + k * 0.6) / 9.0));
                        }
                    }
                angle += r.Range(-0.25, 0.25);
            }
        }
    }
}
