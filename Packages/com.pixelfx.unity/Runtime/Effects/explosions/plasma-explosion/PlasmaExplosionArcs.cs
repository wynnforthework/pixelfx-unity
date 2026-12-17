using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/plasma-explosion.js and core bolt and fork geometry.
    internal sealed partial class PlasmaExplosionEffect
    {
        // Four midpoint subdivisions give 16 segments. Each path is drawn before reusing the buffer.
        private readonly (double X, double Y)[] path = new (double, double)[17];

        private void DrawArcs()
        {
            double left = 1 - Smooth(0.15, 0.85, time);
            if (left <= 0) return;
            // A strike has its own stream. Seeking and drawing the other pass cannot change it.
            var rng = new PixelFxRandom(effectSeed, (int)Floor(time * 18), 17);
            int count = 2 + Round(4 * left);
            for (int i = 0; i < count; i++)
            {
                double angle = rng.Range(0, Tau), length = rng.Range(26, 58) * (0.45 + 0.55 * left);
                Bolt(ref rng, 0, 0, Cos(angle) * length, Sin(angle) * length, 0.28, 16, 0.8 * left);
                if (rng.Range(0, 1) >= 0.5) continue;
                int index = 1 + (int)rng.Range(0, 15);
                var a = path[index - 1];
                var b = path[index];
                double branch = Atan2(b.Y - a.Y, b.X - a.X)
                    + (rng.Range(0, 1) < 0.5 ? -1 : 1) * 0.9 * rng.Range(0.4, 1);
                double size = 14 * rng.Range(0.4, 1);
                Bolt(ref rng, b.X, b.Y, b.X + Cos(branch) * size, b.Y + Sin(branch) * size,
                    0.35, 8, full ? 0.5 * left : 0);
            }
            if (!full) return;
            double r = ShellRadius();
            for (int i = 0; i < 3; i++)
            {
                double a = rng.Range(0, Tau), b = a + rng.Range(0.3, 0.6);
                Bolt(ref rng, Cos(a) * r, Sin(a) * r, Cos(b) * r, Sin(b) * r, 0.4, 8, 0.6 * left);
            }
        }

        private void Bolt(ref PixelFxRandom rng, double x0, double y0, double x1, double y1,
            double jag, int segments, double light)
        {
            // Preserve the random sequence even when a faint branch is omitted.
            if (light <= 0.05)
            {
                for (int i = 1; i < segments; i++) rng.Range(0, 1);
                return;
            }
            path[0] = (x0, y0);
            path[segments] = (x1, y1);
            for (int stride = segments; stride > 1; stride /= 2)
            {
                for (int i = 0; i < segments; i += stride)
                {
                    var a = path[i];
                    var b = path[i + stride];
                    double dx = b.X - a.X, dy = b.Y - a.Y;
                    double offset = rng.Range(-1, 1) * jag;
                    path[i + stride / 2] = ((a.X + b.X) / 2 - dy * offset, (a.Y + b.Y) / 2 + dx * offset);
                }
            }
            for (int i = 1; i <= segments; i++)
            {
                var a = path[i - 1];
                var b = path[i];
                painter.GlowLine(a.X, a.Y, b.X, b.Y, 5, Purple, 0.18 * light);
                painter.Line(a.X + 1, a.Y, b.X + 1, b.Y, colors[4], light * 0.8);
                painter.Line(a.X, a.Y, b.X, b.Y, i < (segments + 1) * 0.6 ? PixelPainter.White : colors[5],
                    Min(1, light * 1.4));
            }
        }
    }
}
