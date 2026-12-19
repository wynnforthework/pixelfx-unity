using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/warp-in.js and core/sim.js band.
    // Column adapted from Sprite Fusion holy light, MIT, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class WarpInEffect
    {
        private readonly (double Offset, double Drift)[] strands = new (double, double)[5];

        private static double OutCubic(double k) => 1 - Pow(1 - k, 3);

        private double WidthAt(double t)
        {
            if (t < Slam) return 0;
            if (t < Close) return width * (1 + 0.45 * Exp(-(t - Slam) * 14) + 0.03 * Sin(t * 31));
            return Lerp(width, 0.7, OutCubic(Clamp((t - Close) / (Snap - Close))));
        }

        private void DrawGeometry(double t, bool near)
        {
            // The column covers the far arcs. The near ripples cover the descending rings.
            if (!near) DrawFloor(t, false);
            double w = WidthAt(t);
            for (int i = 0; i < ringCount; i++)
            {
                double k = (t - rings[i]) / 0.5;
                if (k < 0 || k >= 1) continue;
                double y = Lerp(Top + 6, -1, k * k), rx = w * 1.18 + 1;
                DrawBand(y, rx, 2.6 / rx, 1.5, 1, (colors[3], colors[5], k < 0.25 ? White : colors[6], White), near);
                if (near) painter.Glow(0, y, rx + 6, colors[5], 0.25);
            }

            if (near) DrawFloor(t, true);
            else if (t < Slam) DrawGuide(t);
            else if (w > 0.05 && t <= Snap + 0.14) DrawColumn(t, w);
        }

        private void DrawGuide(double t)
        {
            double alpha = Smooth(0, Slam * 0.8, t) * 0.8;
            double head = Lerp(Top, 0, OutCubic(Clamp(t / (Slam * 0.6))));
            for (int y = Top; y < head; y++)
                painter.Dot(0, y, colors[(y & 1) == 0 ? 6 : 5], alpha * (0.35 + 0.65 * ((y - Top) / (double)-Top)));
            painter.Glow(0, head, 10, colors[5], 0.5 * alpha);

            double rx = Lerp(34, 12, OutCubic(t / Slam)), k = Smooth(0, 0.15, t);
            for (int i = 0; i < 48; i++)
            {
                if ((i & 4) != 0) continue;
                double angle = i / 48.0 * Tau + t * 3;
                painter.Dot(Cos(angle) * rx, Sin(angle) * rx * 0.16, i % 4 == 0 ? White : colors[5], k);
            }
        }

        private void DrawColumn(double t, double w)
        {
            double bottom = 0;
            if (t - Slam < 0.06)
            {
                double k = Clamp((t - Slam) / 0.06) * 0.5 + 0.5;
                bottom = Lerp(Top, 0, k * k * k);
            }
            else if (t > Snap)
            {
                double k = (t - Snap) / 0.14;
                bottom = Lerp(0, Top, k >= 1 ? 1 : 1 - Pow(2, -10 * k));
            }

            bool flash = t - Slam < 0.07;
            double hollow = 0.78 * Smooth(Open - 0.16, Open, t);
            double thin = 1 - Clamp((w - 1.5) / (width - 1.5));
            for (int s = 0; s < strands.Length; s++)
                strands[s] = ((PixelFxRandom.At(seed, s) - 0.5) * 1.3, 0.06 * Sin(t * (1.5 + s) + s * 2));

            int left = (int)Floor(-w * 1.35), right = (int)Ceiling(w * 1.35);
            for (int y = Top; y < bottom; y++)
            {
                int pulse = (((y - Top) * 0.028 - t * 2.6) % 1 + 1) % 1 < 0.09 ? 1 : 0;
                for (int x = left; x <= right; x++)
                {
                    double u = (x + 0.5) / w, q = Abs(u);
                    if (q > 1.35) continue;
                    if (flash || w < 2.4)
                    {
                        uint ink = flash ? (q < 0.55 ? White : colors[q < 0.8 ? 6 : q < 1 ? 5 : 4])
                            : (q < 0.7 ? White : colors[6]);
                        painter.Dot(x, y, ink, q < 1 ? 1 : (1.35 - q) / 0.35);
                        continue;
                    }

                    if (q < 0.78)
                    {
                        int strand = 0;
                        foreach (var s in strands)
                            if (Abs(u - s.Offset - s.Drift) < 0.05) { strand = 1; break; }
                        if (q < hollow)
                        {
                            double a = 0.12 + 0.3 * q * q + 0.3 * strand + 0.25 * pulse + 0.7 * thin;
                            painter.BlendPixel(x + 0.5, y + 0.5, colors[strand + pulse > 0 ? 6 : 5], Clamp(a));
                        }
                        else
                        {
                            int level = (q < 0.22 ? 0 : q < 0.45 ? 1 : 2) - pulse - strand;
                            painter.Dot(x, y, level <= 0 ? White : colors[7 - level]);
                        }
                    }
                    else if (q < 0.96) painter.Dot(x, y, q > 0.86 && q < 0.93 ? White : colors[6]);
                    else painter.Dot(x, y, colors[q < 1.1 ? 5 : 4], (1.35 - q) / 0.39);
                }

                // As the tube opens, move the light to its walls so the sprite stays legible.
                if ((y & 7) != 0) continue;
                if (hollow < 0.4)
                    painter.Glow(0, y, Min(w * 2.6 + 6, y - Top + 2), colors[4], flash ? 0.55 : 0.32);
                else
                {
                    double radius = Min(w + 8, y - Top + 2);
                    painter.Glow(-(w + 3), y, radius, colors[4], 0.24);
                    painter.Glow(w + 3, y, radius, colors[4], 0.24);
                }
            }
        }

        private void DrawFloor(double t, bool near)
        {
            double on = t < Slam ? Smooth(0, Slam, t) * 0.5 : 1 - Smooth(Snap, Snap + 0.5, t);
            if (!near && on > 0.01)
            {
                double rx = width * 1.9 + (t < Slam ? 0 : 2 * Sin(t * 6));
                for (int y = -4; y <= 4; y++)
                for (int x = (int)Floor(-rx); x <= Ceiling(rx); x++)
                {
                    double u = (x + 0.5) / rx, v = (y + 0.5) / 4, d = Sqrt(u * u + v * v);
                    if (d > 1) continue;
                    painter.Dot(x, y, colors[d < 0.35 ? 7 : d < 0.6 ? 6 : d < 0.85 ? 5 : 4], on * Clamp((1.05 - d) * 2.4));
                }
                for (int i = -1; i <= 1; i++) painter.Glow(i * rx * 0.6, -1, rx * 1.3, colors[4], 0.3 * on);
            }

            for (int i = 0; i < ringCount; i++)
            {
                double k = (t - rings[i] - 0.5) / 0.35;
                if (k < 0 || k >= 1) continue;
                DrawBand(0, width * (1.2 + 1.3 * OutCubic(k)), 0.16, 1.5, 1 - k,
                    (colors[3], colors[4], colors[5], colors[6]), near);
            }

            var shock = (colors[3], colors[5], colors[6], White);
            ExplosionDrawing.Wave(painter, (t - Slam) / 0.55, 92, 5, shock, 1.15, !near);
            ExplosionDrawing.Wave(painter, (t - Slam - 0.08) / 0.55, 92 * 0.65, 5, shock, 1.15, !near);

            double closing = (t - Snap) / 0.45;
            if (closing >= 0 && closing < 1)
                DrawBand(0, 10 + 26 * OutCubic(closing), 0.16, 2 * (1 - closing) + 0.5, 1.1 - closing,
                    (colors[4], colors[5], colors[6], White), near);
        }

        private void DrawBand(double y, double radius, double tilt, double thickness, double alpha,
            (uint Body, uint Light, uint Warm, uint Crest) ramp, bool near)
        {
            int count = (int)Ceiling(radius * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, depth = Sin(angle);
                if ((depth >= 0) != near) continue;
                double x = Cos(angle);
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness, r = radius - offset;
                    uint ink = u < 0.15 ? ramp.Crest : u < 0.4 ? ramp.Warm : u < 0.7 ? ramp.Light : ramp.Body;
                    painter.Dot(x * r, y + depth * r * tilt, ink, alpha * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }
    }
}
