using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/diamond-wipe.js. See NOTICE.txt for MIT attribution.
    internal sealed class DiamondWipeEffect : ScreenTransition
    {
        internal const double Period = 2;
        private const int Size = 32, Radius = Size / 2 + 1;
        private const double Grow = 0.24;
        private readonly Gem[] lattice;
        private readonly (double X, double Y, double U, double Spin)[] glints;
        private int count;
        private struct Gem
        {
            internal int X, Y;
            internal double Start, Exit, Spin;
            internal bool Shines;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DiamondWipeEffect(timeline).Render;

        private DiamondWipeEffect(PixelFxTimeline timeline) : base(timeline)
        {
            int rows = (int)Ceiling(Height / (Size * 0.5)), cols = (int)Ceiling((double)Width / Size);
            var gems = new System.Collections.Generic.List<Gem>((rows + 3) * (cols + 3));
            for (int j = -1; j <= rows + 1; j++)
            for (int i = -1; i <= cols + 1; i++)
            {
                int x = i * Size + (j & 1) * Size / 2, y = j * Size / 2;
                if (x + Radius < 0 || y + Radius < 0 || x - Radius > Width || y - Radius > Height) continue;
                double u = Unit((x + 0.45 * y) / (Width + 0.45 * Height)), jitter = PixelFxRandom.At(i, j, seed);
                gems.Add(new Gem
                {
                    X = x, Y = y, Start = 0.04 + (0.66 - 0.04) * Unit(u + (jitter - 0.5) * 0.08),
                    Exit = 1.05 + (1.56 - 1.05) * Unit(u + (PixelFxRandom.At(i, j, seed + 1) - 0.5) * 0.08),
                    Shines = full && jitter < 0.3, Spin = PixelFxRandom.At(i, j, seed + 2) * 3,
                });
            }
            lattice = gems.ToArray();
            if (full) glints = new (double, double, double, double)[lattice.Length];
        }

        private static double Smooth(double a, double b, double t)
        {
            double u = Unit((t - a) / (b - a));
            return u * u * (3 - 2 * u);
        }

        protected override void Draw(double t)
        {
            count = 0;
            foreach (var gem in lattice)
            {
                double enter = (t - gem.Start) / Grow, exit = (t - gem.Exit) / Grow;
                if (gem.Shines && exit > 0.7 && exit < 1.5)
                    glints[count++] = (gem.X, gem.Y, (exit - 0.7) / 0.8, gem.Spin);
                if (enter <= 0 || exit >= 1) continue;
                double radius = Radius * (exit > 0 ? 1 - (3 * exit * exit * exit - 2 * exit * exit)
                    : enter >= 1 ? 1 : 1 + 3.2 * Pow(enter - 1, 3) + 2.2 * Pow(enter - 1, 2));
                if (radius < 0.5) continue;
                double heat = exit > 0 ? Smooth(0, 0.35, exit) : 1 - Smooth(0.45, 1.25, enter);
                DrawGem(gem, radius, heat, t);
                if (gem.Shines && enter > 0.6 && enter < 1.8)
                    glints[count++] = (gem.X, gem.Y - radius, (enter - 0.6) / 1.2, gem.Spin);
            }
            // Highlights sit above the whole lattice, including overlapping neighbours.
            for (int i = 0; i < count; i++)
            {
                var g = glints[i];
                Glint(g.X, g.Y, 9 * Pow(Sin(PI * g.U), 0.7), g.Spin + g.U * 1.5, colors[6], colors[5]);
            }
        }

        private void DrawGem(Gem gem, double radius, double heat, double t)
        {
            int top = Max(0, (int)Floor(gem.Y - radius)), bottom = Min(Height - 1, (int)Ceiling(gem.Y + radius));
            for (int y = top; y <= bottom; y++)
            {
                double dy = y + 0.5 - gem.Y, w = radius - Abs(dy);
                if (w <= 0) continue;
                int left = Max(0, (int)Ceiling(gem.X - w - 0.5)), right = Min(Width - 1, (int)Floor(gem.X + w - 0.5));
                if (heat <= 0.15)
                {
                    Rect(left, y, right - left + 1, 1, ink);
                    continue;
                }
                int stage = heat > 0.66 ? 0 : heat > 0.33 ? 1 : 2;
                for (int x = left; x <= right; x++)
                {
                    double dx = x + 0.5 - gem.X, edge = radius - Abs(dx) - Abs(dy);
                    int face = (dy < 0 ? 0 : 2) + (dx < 0 ? 0 : 1);
                    bool vertical = dx > -1 && dx <= 0, horizontal = dy > -1 && dy <= 0;
                    uint color;
                    if (edge < 1)
                    {
                        int level = (heat > 0.5 ? 7 : 6) - face;
                        color = level == 7 ? White : colors[level];
                        painter.Light(x, y, colors[5], 0.4 * heat * (face == 0 ? 1 : 0.6));
                    }
                    else if (edge < 2 && face == 0 && heat > 0.4) color = colors[5];
                    else if ((vertical || horizontal) && heat > 0.3)
                    {
                        bool tip = vertical && dy < -radius + 4;
                        bool sheen = Abs(((x + y - t * 260) % 90 + 90) % 90 - 45) < 3;
                        color = tip || (sheen && heat > 0.5) ? White : vertical && dy < 0
                            ? colors[heat > 0.6 ? 6 : 5] : colors[heat > 0.6 ? 3 : 2];
                    }
                    else if (face == 3) color = stage == 2 ? ink : colors[0];
                    else color = colors[Max(0, (face == 0 ? 2 : 1) - stage)];
                    painter.Dot(x, y, color);
                }
            }
            if (heat > 0) painter.Glow(gem.X, gem.Y, radius + 6, colors[4], 0.22 * heat);
        }
    }
}
