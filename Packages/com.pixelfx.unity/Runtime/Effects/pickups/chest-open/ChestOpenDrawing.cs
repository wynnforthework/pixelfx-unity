using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/chest-open.js. See NOTICE.txt.
    internal sealed partial class ChestOpenEffect
    {
        private (int dx, int hop, double lid) Shake()
        {
            double dx = 0, lid = 0;
            int hop = 0;
            foreach (var r in Rattles)
            {
                double u = time - r.start;
                if (u < 0 || u > 0.18) continue;
                double e = 1 - u / 0.18;
                dx += Sin(u * 90) * 1.6 * r.scale * e;
                if (u < 0.06 && r.scale > 0.5) hop = 1;
                lid = Max(lid, Max(0, Sin(u * 38)) * 0.13 * r.scale * e);
            }
            if (time >= Open && time < Open + 0.08) hop = 1;
            if (time < Open)
            {
                double strain = Smooth(Open - 0.14, Open, time);
                lid = Max(lid, 0.07 * strain);
                if (strain > 0.2) dx += Floor(time * 60) % 2 != 0 ? 0.6 : -0.6;
            }
            return (Round(dx), hop, lid);
        }

        private double LidAngle(double lid)
        {
            if (time < Open) return lid;
            double u = time - Open, wd = 30 * Sqrt(1 - 0.55 * 0.55);
            return 1.98 * (1 - Exp(-16.5 * u) * (Cos(wd * u) + 16.5 / wd * Sin(wd * u)));
        }

        private double Inner()
        {
            if (time >= Open) return (0.62 + 0.3 * Exp(-(time - Open) * 5)) *
                (1 - Smooth(Collect - 0.3, Dissolve, time)) + 0.05 * Sin(time * 9);
            double k = 0.1 + 0.45 * Smooth(0, Open, time) + 0.5 * Smooth(Open - 0.14, Open, time);
            foreach (var r in Rattles)
                if (time > r.start) k += 0.45 * r.scale * Exp(-(time - r.start) * 9);
            return k;
        }

        private void Seam(int dx, int hop, double lid, double g)
        {
            int y = -10 - hop;
            painter.GlowLine(-11, y + 0.5, 11, y + 0.5, 5, colors[5], 0.22 * g);
            if (g > 0.35 && lid < 0.015)
                painter.Line(-10 + dx, y, 9 + dx, y, (g, ink: colors[6]), static (u, s) =>
                    (Abs(u - 0.5) < 0.2 ? White : s.ink, (s.g - 0.35) * 2.2 * (1 - Abs(u - 0.5) * 0.9)));
            painter.Glow(dx, -7 - hop, 6, colors[6], 0.35 * g);
            if (lid <= 0.015) return;
            for (int i = 0; i < 8; i++)
            {
                double x = -10.5 + i * 3 + dx + (PixelFxRandom.At(i, 3) - 0.5) * 1.5;
                double angle = -PI / 2 + x / 11 * 1.25;
                double length = (7 + PixelFxRandom.At(i, (int)Floor(time * 30), 1) * 12) * Min(1, lid / 0.05);
                double vx = Cos(angle) * length, vy = Sin(angle) * length;
                painter.Line(x, y, x + vx, y + vy, colors, static (u, c) => (u < 0.25 ? White : u < 0.6 ? c[6] : c[5], 1.15 - u));
                painter.GlowLine(x, y, x + vx * 0.7, y + vy * 0.7, 3, colors[5], 0.25);
            }
        }

        private void Fan()
        {
            foreach (var ray in rays)
            {
                double age = time - Open - ray.delay;
                if (age < 0) continue;
                double k = Cubic(Unit(age / 0.1)) * (1 - Smooth(1, 2.1, age)) * (0.72 + 0.28 * Sin(time * ray.frequency + ray.phase));
                if (k <= 0.01) continue;
                double dx = Sin(ray.angle), dy = -Cos(ray.angle), ox = dx * 7, slope = Tan(ray.width);
                double length = ray.length * (0.88 + 0.12 * Sin(time * ray.frequency * 0.7 + ray.phase));
                double endX = ox + dx * length, endY = -12 + dy * length;
                for (int j = (int)Ceiling(endY - 8.5); j <= -5; j++)
                for (int i = (int)Ceiling(Min(ox, endX) - 8.5); i + 0.5 <= Max(ox, endX) + 8; i++)
                {
                    double x = i + 0.5 - ox, y = j + 12.5, d = x * dx + y * dy;
                    if (d < 0 || d > length) continue;
                    double q = Abs(x * dy - y * dx), half = 0.6 + d * slope;
                    double f = q < half ? 1 - 0.35 * (q / half) : 0.65 * (1 - (q - half) / 1.6);
                    if (f <= 0) continue;
                    painter.Light(i, j, colors[q < half * 0.45 ? 6 : 5],
                        k * 0.55 * f * PixelFxFalloff.Power(1 - d / length, 1.4) * Smooth(5, 14, d));
                }
            }
        }

        private void Foreground()
        {
            double g = Inner();
            var sh = Shake();
            PickupDrawing.Pool(painter, 0, 0, 30 + 10 * g, 4, colors[4], (0.1 + (opened ? 0.18 : 0)) * g);
            painter.Glow(0, -16, 24 + 8 * g, colors[4], (0.1 + (opened ? 0.2 : 0)) * g);
            if (!dissolved)
            {
                PaintChest(LidAngle(sh.lid), Min(1.2, g));
                chest.Draw(painter, sh.dx, -sh.hop);
            }
            else
                for (int i = 0; i < bitCount; i++)
                {
                    ref var b = ref bits[i];
                    if (time < b.start) painter.Dot(b.x, b.y, b.start - time < 0.04 ? colors[6] : b.ink);
                }
            if (!opened) Seam(sh.dx, sh.hop, sh.lid, g);
            Fan();
            if (opened && time < Open + 0.2) ExplosionDrawing.Flare(painter, colors, -14, 22, 1 - (time - Open) / 0.2);
            for (int i = 0; i < loot.Length; i++) DrawLoot(loot[i]);
            for (int i = 0; i < ringCount; i++)
            {
                var r = rings[i];
                if (time - r.start > 0.3) continue;
                double k = (time - r.start) / 0.3;
                PickupDrawing.Ring(painter, r.x, r.y, 2 + 5 * Cubic(k), 1, k < 0.3 ? White : colors[6], 1.15 - k);
                painter.Glow(r.x, r.y, 12, colors[5], 0.45 * (1 - k));
                if (k < 0.5) PickupDrawing.Glint(painter, r.x, r.y, 3.4 * (1 - k / 0.5), colors[6], 0.55);
            }
            if (full)
            {
                DrawParticles(painter, false);
                dust.Draw(painter);
            }
            lights.Draw(painter);
        }
    }
}
