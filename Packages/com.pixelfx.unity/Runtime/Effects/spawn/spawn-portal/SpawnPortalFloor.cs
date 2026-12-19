using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class SpawnPortalEffect
    {
        private static double Lip(double angle, double spin) =>
            1 + 0.05 * FireDrawing.Noise(angle * 3 + spin * 0.6, 5) + 0.035 * FireDrawing.Noise(angle * 8 - spin * 1.3, 9);

        private void DrawVortex(double rx, double spin, double heat, double wind)
        {
            double ry = rx * Squash;
            painter.Shade(-rx - 2, -ry - 2, rx + 2, ry + 2, (rx, ry, spin, colors), static (x, y, s) =>
            {
                double u = x / s.rx, v = y / s.ry, q = Sqrt(u * u + v * v);
                double lip = Lip(Atan2(v, u), s.spin);
                if (q > lip) return default;
                double w = q / lip;
                uint ink = v < 0 && w > 0.72 ? s.colors[w > 0.86 ? 2 : 1] : w > 0.55 ? s.colors[0] : VoidInk;
                return (ink, 1.0);
            });
            int n = Max(40, Round(rx * 5));
            for (int arm = 0; arm < 3; arm++)
            for (int j = 0; j <= n; j++)
            {
                double q = 0.14 + 0.82 * (j / (double)n), angle = spin + arm * Tau / 3 - wind * Log(q);
                double lip = Lip(angle, spin);
                uint ink = q > 0.8 ? (heat > 1.1 ? White : colors[6]) : colors[q > 0.55 ? 5 : q > 0.32 ? 4 : 3];
                painter.Dot(Cos(angle) * q * lip * rx, Sin(angle) * q * lip * ry, ink, q > 0.3 ? 1 : q / 0.3);
                if (q > 0.4 && j % 2 == 0)
                    painter.Dot(Cos(angle - 0.32) * q * 0.94 * lip * rx, Sin(angle - 0.32) * q * 0.94 * lip * ry,
                        colors[q > 0.7 ? 4 : 3], 0.85);
            }
            painter.Glow(0, 0, rx * 0.45, colors[3], 0.35 * heat);
        }

        private void DrawFloor(double rx, double spin, double heat, bool near)
        {
            if (time > Open * 0.35 && time < Pop && rx >= 1)
            {
                double ry = rx * Squash;
                int count = (int)Ceiling(rx * 7);
                for (int j = 0; j < count; j++)
                {
                    double angle = j / (double)count * Tau, s = Sin(angle);
                    if ((s >= 0) != near) continue;
                    double lip = Lip(angle, spin), c = Cos(angle), x = c * rx * lip, y = s * ry * lip;
                    double noise = FireDrawing.Noise(angle * 9 + spin * 3, 13);
                    painter.Dot(c * (rx * lip + 1.2), s * (ry * lip + 1), colors[1]);
                    painter.Dot(x, y, near ? (noise > -0.3 || heat > 1.1 ? White : colors[6]) : colors[noise > 0.2 ? 6 : 5]);
                    if (j % 6 == 0) painter.Glow(x, y, 7, colors[5], (near ? 0.3 : 0.2) * Min(1.4, heat));
                }
            }
            for (int i = 0; i < ringCount; i++) DrawRing(rings[i], near);
            if (!full) return;
            foreach (var mote in swirl)
            for (int j = 0; j < 3; j++)
            {
                double a = mote.Angle - j * 0.08 * (1.4 / Max(0.3, mote.Radius));
                if ((Sin(a) >= 0) != near) continue;
                double x = Cos(a) * mote.Radius * rx, y = Sin(a) * mote.Radius * rx * Squash;
                painter.Dot(x, y - 0.5, j == 0 ? mote.Ink : colors[5], j == 0 ? 1 : 0.9 - j * 0.3);
                if (j == 0) painter.Glow(x, y, 3, colors[5], 0.35);
            }
        }

        private void DrawRing(Ring ring, bool near)
        {
            double k = (time - ring.Start) / ring.Life;
            if (k < 0 || k >= 1) return;
            double radius = ring.From + (ring.To - ring.From) * OutCubic(k);
            double thickness = Max(1, ring.Thickness * (1 - k));
            int samples = (int)Ceiling(radius * Tau * 1.2);
            for (int j = 0; j < samples; j++)
            {
                double angle = j / (double)samples * Tau, y = Sin(angle);
                if ((y >= 0) != near) continue;
                double x = Cos(angle);
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint ink = u < 0.15 ? (ring.Hot && k < 0.15 ? White : colors[7]) : colors[u < 0.4 ? 6 : u < 0.7 ? 5 : 4];
                    painter.Dot(x * (radius - offset), y * (radius - offset) * (Squash * 0.62), ink,
                        (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
