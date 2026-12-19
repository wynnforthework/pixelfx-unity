using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 water/_lib.js. See NOTICE.txt.
    internal abstract partial class WaterEffect
    {
        protected void Lace(double cx, double cy, double rx, double ry, double strength, double t, int pattern)
        {
            if (strength <= 0.01 || rx < 1) return;
            painter.Shade(cx - rx, cy - ry, cx + rx, cy + ry,
                (cx, cy, rx, ry, strength, t, pattern, colors), static (x, y, s) =>
            {
                double dx = (x - s.cx) / s.rx, dy = (y - s.cy) / s.ry, d = dx * dx + dy * dy;
                if (d > 1) return default;
                double u = (x - s.cx) * 0.36, v = (y - s.cy) / (s.ry / s.rx) * 0.36;
                double n = Noise(u + s.pattern * 7.13, v - s.t * 0.35, s.pattern);
                double m = Noise(u * 2.2 - s.t * 0.3, v * 2.2 + s.pattern * 3.1, s.pattern + 9);
                double net = 1 - Abs(n) * 4.6 + m * 0.3, need = 1.02 - s.strength * (1.15 - d * 0.9);
                if (net < need) return default;
                return (net > need + 0.4 ? White : s.colors[6], 1);
            });
        }

        protected void Billow(double x, double y, double r, double alpha = 1, uint[] ramp = null)
        {
            var c = ramp ?? colors;
            if (r < 0.9)
            {
                painter.Dot(x, y, c[6], alpha);
                return;
            }
            painter.Circle(x + r * 0.12, y + r * 0.2, r, c[4], alpha);
            painter.Circle(x, y, r * 0.84, c[6], alpha);
            if (r > 1.6) painter.Circle(x - r * 0.3, y - r * 0.32, r * 0.46, White, alpha);
        }
    }
}
