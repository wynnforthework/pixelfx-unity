using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/chest-open.js and pickups/_lib.js. See NOTICE.txt.
    internal sealed partial class ChestOpenEffect
    {
        private static readonly uint[][] Gems =
        {
            new[] { Hex(0x2a0612), Hex(0x6e0f2a), Hex(0xb81c3c), Hex(0xf0405a), Hex(0xff8a96), Hex(0xffd2d6) },
            new[] { Hex(0x06200f), Hex(0x0f4a26), Hex(0x1a8040), Hex(0x34c060), Hex(0x8af0a0), Hex(0xd8ffe0) },
            new[] { Hex(0x0a1030), Hex(0x142a70), Hex(0x2050c0), Hex(0x3a8cf0), Hex(0x8ccaff), Hex(0xdcf0ff) },
            new[] { Hex(0x1a0a2a), Hex(0x3e1466), Hex(0x6a28a8), Hex(0xa050e0), Hex(0xd09cff), Hex(0xf0e0ff) }
        };
        private static readonly (double x, double y)[] Normals =
            { (0, -1), (-0.7, -0.7), (0.7, -0.7), (-0.6, 0.8), (0, 1), (0.6, 0.8) };
        private readonly PickupLayer item = new PickupLayer(16, 16);

        private struct Loot
        {
            internal uint[] Gem;
            internal double X, Y, Vx, Vy, Start, Radius, Axis, Spin, SpinRate, Settle, Phase, Pop;
            internal bool Rest, Gone;
        }

        private void DrawLoot(in Loot it)
        {
            if (it.Gone || time < it.Start) return;
            double age = time - it.Pop, lift = age > 0 ? 6 * Cubic(Unit(age / 0.1)) : 0;
            double y = it.Y - lift, axis = it.Axis, spin = it.Spin;
            bool flat = false, white = age > 0.095;
            if (it.Rest && it.Gem == null)
            {
                double wobble = Exp(-it.Settle * 8) * Abs(Cos(it.Settle * 22));
                axis = 0;
                spin = Acos(Unit(0.5 + 0.5 * wobble));
                flat = wobble < 0.12;
                y = (flat ? -1.5 : -it.Radius * Cos(spin)) - lift;
            }
            if (it.Y > -10) PickupDrawing.Shadow(painter, it.X, 3, 0.7 * (1 - Unit(-it.Y / 30)));
            if (it.Gem != null) Gemlet(Round(it.X), Round(y), it.Radius, it.Rest ? 0.4 * Sign(it.SpinRate) : it.Spin, it.Gem, white);
            else Coin(flat ? Round(it.X) + 0.5 : Round(it.X), flat ? y : Round(y), it.Radius, axis, flat ? Acos(0.5) : spin, white);
            painter.Glow(it.X, y, 9, it.Gem == null ? colors[5] : it.Gem[4], it.Rest ? 0.26 : 0.18);
            painter.Glow(it.X, y, 3, White, 0.12);
            if (!it.Rest || time >= it.Pop || !full) return;
            double phase = (time * 0.9 + it.Phase) % 1;
            if (phase < 0.16) PickupDrawing.Glint(painter, it.X - 1, y - 1.5, 2.6 * Sin(phase / 0.16 * PI),
                it.Gem == null ? colors[6] : it.Gem[5], 0.5);
        }

        // The front ellipse and a second offset ellipse expose the rim as the coin tumbles.
        private void Coin(double x, double y, double r, double axis, double spin, bool white)
        {
            double cs = Cos(spin), face = Abs(cs), b = Max(0.5, r * face);
            double thickness = 1.2 * Sin(spin) * (cs < 0 ? -1 : 1), ca = Cos(axis), sa = Sin(axis);
            int left = (int)Floor(x) - 5, top = (int)Floor(y) - 5;
            item.Begin(left, top);
            for (int j = top; j <= top + 10; j++)
            for (int i = left; i <= left + 10; i++)
            {
                double dx = i + 0.5 - x, dy = j + 0.5 - y, u = dx * ca + dy * sa, w = -dx * sa + dy * ca;
                double ef = Sqrt(Sq(u / r) + Sq(w / b)), er = Sqrt(Sq(u / r) + Sq((w - thickness) / b));
                if (white && (ef <= 1 || er <= 1)) item[i, j] = White;
                else if (ef <= 1)
                {
                    double lit = -(dx * 0.62 + dy * 0.78) / Max(1, Sqrt(dx * dx + dy * dy));
                    int dim = face < 0.45 ? 1 : 0;
                    int k = b < 1.1 ? (lit > 0 ? 6 : 4) : ef > 0.72 ? (lit > 0.3 ? 6 : lit > -0.35 ? 5 : 3) - dim :
                        b > 2.2 && ef > 0.42 ? (lit > 0.2 ? 4 : 5) - dim : face > 0.6 && lit > 0.5 ? 7 : 5 - dim;
                    item[i, j] = colors[k];
                }
                else if (er <= 1) item[i, j] = colors[Abs(w - thickness) < Abs(w) ? 2 : 3];
            }
            item.Outline(colors[1]);
            item.Draw(painter);
        }

        private void Gemlet(int x, int y, double r, double angle, uint[] ramp, bool white)
        {
            double ca = Cos(angle), sa = Sin(angle), crown = r * 0.75, table = r * 0.5, point = r * 1.3;
            int extent = (int)Ceiling(r * 1.4) + 2;
            item.Begin(x - extent, y - extent);
            for (int j = y - extent; j < y + extent; j++)
            for (int i = x - extent; i < x + extent; i++)
            {
                double dx = i + 0.5 - x, dy = j + 0.5 - y, u = dx * ca + dy * sa, w = -dx * sa + dy * ca;
                int facet;
                if (w < 0)
                {
                    if (w < -crown || Abs(u) > r - (-w / crown) * (r - table)) continue;
                    facet = w < -crown * 0.45 && Abs(u) < table * 0.95 ? 0 : u < 0 ? 1 : 2;
                }
                else
                {
                    if (w > point || Abs(u) > r * (1 - w / point)) continue;
                    facet = Abs(u) < 0.5 ? 4 : u < 0 ? 3 : 5;
                }
                var n = Normals[facet];
                double l = -((n.x * ca - n.y * sa) * 0.62 + (n.x * sa + n.y * ca) * 0.78);
                item[i, j] = white || (facet == 0 && l > 0.3 && u < 0) ? White :
                    ramp[l > 0.6 ? 5 : l > 0.2 ? 4 : l > -0.2 ? 3 : l > -0.6 ? 2 : 1];
            }
            item.Outline(ramp[0]);
            item.Draw(painter);
        }
    }
}
