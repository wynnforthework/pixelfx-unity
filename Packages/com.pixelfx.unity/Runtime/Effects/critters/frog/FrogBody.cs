using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/frog.js. See NOTICE.txt.
    internal sealed partial class FrogEffect
    {
        private readonly CritterGrid grid = new CritterGrid(-22, -40, 44, 44);
        private readonly (double x, double y)[] hind = new (double, double)[4];
        private static readonly (double x, double y, double radius)[] Spots =
            { (-5, -10, 1.6), (0, -11.5, 1.3), (-8, -7, 1.2), (3, -12.5, 0.9) };

        private static double Sq(double x) => x * x;
        private static bool Body(double x, double y) => Sq((x + 1) / 10.5) + Sq((y + 7) / 6) <= 1 ||
            Sq((x - 6) / 6.2) + Sq((y + 8.6) / 4.8) <= 1;

        private uint Skin(double x, double y, bool blink)
        {
            double d = Sq(x - 5.5) + Sq(y + 13.2);
            if (d <= Sq(3.2))
            {
                if (blink) return colors[y < -13.2 ? 4 : 3];
                if (Abs(y + 13) < 0.7 && Abs(x - 6) < 1.8) return colors[0];
                if (x < 4.7 && y < -14) return Hex(0xffd860);
                return d < Sq(2.4) ? Hex(0xc89420) : Hex(0x3a2a08);
            }
            if (!Body(x, y)) return 0;
            if (y > -5 && x > -6) return colors[y > -3 ? 8 : 9];
            foreach (var spot in Spots)
                if (Sq(x - spot.x) + Sq(y - spot.y) < Sq(spot.radius)) return colors[2];
            if (!Body(x + 2, y + 2.4)) return colors[2];
            bool Lit(double k) => Body(-4 + (x + 4) / k, -13 + (y + 13) / k);
            return colors[Lit(0.5) ? 5 : Lit(0.8) ? 4 : 3];
        }

        private void Pose(double t, double angle, double squash, double leg, bool air)
        {
            grid.Clear();
            double cs = Cos(angle), sn = Sin(angle), sx = 1 - squash * 0.6, sy = 1 + squash;
            bool blink = t > 0.88 && t < Crouch;
            for (int y = -22; y <= 1; y++)
            for (int x = -15; x <= 15; x++)
            {
                double dx = x + 0.5, dy = y + 7.5;
                grid.Set(x, y, Skin((dx * cs + dy * sn) / sx, (-dx * sn + dy * cs) / sy - 7, blink));
            }
            HindLeg(sy, leg);
            if (!blink) grid.Set(4.6 * cs - (-14.4 + 7) * sn, 4.6 * sn + (-14.4 + 7) * cs - 7, colors[6]);
            for (int u = 3; u <= 11; u++)
            {
                double v = -7.8 + (u - 3) * 0.05;
                grid.Set(u * sx * cs - (v + 7) * sy * sn, u * sx * sn + (v + 7) * sy * cs - 7, colors[1]);
            }
            double footX = air ? 9 : 8, footY = air ? -1 : -0.5;
            grid.Line(7, -4, footX, footY, colors[3]);
            grid.Set(footX + 1, footY, colors[3]);
            grid.Set(footX - 1, footY, colors[3]);
            double Puff(double a, double b) => t > a && t < b ? Pow(Sin(PI * ((t - a) / (b - a))), 0.7) : 0;
            double throat = Puff(0.05, 0.45) + Puff(0.5, 0.85) + 0.6 * Puff(1.75, 1.95);
            if (throat > 0.05)
            {
                double r = 0.8 + 2.8 * throat, cy = -5.2 + r * 0.25;
                grid.Ellipse(7, cy, r * 1.1, r, colors, static (x, y, c) =>
                    x * -0.6 + y * -0.8 > 0.55 ? c[9] : y > 0.5 ? c[8] : Mix(c[9], c[5], 0.4), 0.9);
                grid.Set(7 - r * 0.4, cy - r * 0.45, colors[6]);
            }
            grid.Outline(colors[0]);
        }

        private void HindLeg(double sy, double leg)
        {
            if (leg < 0.5)
            {
                grid.Ellipse(-7.5, -4.5 + (1 - sy) * 3, 5, 3.6, colors, static (x, y, c) =>
                    c[x * -0.6 + y * -0.8 > 0.35 ? 4 : y > 0.4 ? 2 : 3]);
                hind[0] = (-4, -1.5);
                hind[1] = (-9, -1);
                hind[2] = (-3, -0.5);
                hind[3] = (4, -0.5);
            }
            else
            {
                double ex = -8 - 10 * leg, ey = 4 + 6 * leg;
                hind[0] = (-6, -5);
                hind[1] = (-10, 0);
                hind[2] = (ex, ey);
                hind[3] = (ex - 5, ey + 2);
            }
            grid.Tube(hind, colors, static (u, _) => Lerp(2, 0.7, u),
                static (u, v, c) => c[v > 0.55 ? 2 : u > 0.66 ? 3 : 4]);
            var foot = hind[3];
            double dx = foot.x - hind[2].x, dy = foot.y - hind[2].y, length = Sqrt(dx * dx + dy * dy);
            for (int k = -1; k <= 1; k++)
                grid.Line(foot.x, foot.y, foot.x + dx / length * 2 - dy / length * k * 1.6,
                    foot.y + dy / length * 2 + dx / length * k * 1.6, colors[3]);
        }
    }
}
