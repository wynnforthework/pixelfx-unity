using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/loot-beam.js. See NOTICE.txt.
    internal sealed partial class LootBeamEffect
    {
        private static readonly uint[] Steel = { Hex(0x151726), Hex(0x2c3149), Hex(0x4f5775), Hex(0x8a93b3), Hex(0xd6dcef), White };
        private static readonly uint[] Gold = { Hex(0x3a2008), Hex(0x7a4a10), Hex(0xb8801c), Hex(0xe8b432), Hex(0xffe27a), Hex(0xfff6cc) };
        private static readonly uint[] Leather = { Hex(0x1e0f0e), Hex(0x3e2016), Hex(0x633620) };
        private readonly PickupLayer sword = new PickupLayer(40, 24);

        private static int Axis(int x) => RoundPixel(-4 + (x + 4) / 7.0);

        // The guard and the tip rest on the floor. Cache the stepped silhouette once
        // for this palette, then animate the glint separately.
        private void BuildSword()
        {
            sword.Begin(-16, -12);
            for (int x = -11; x <= 10; x++)
            {
                int col = x + 4, a = Axis(x);
                if (x <= -9)
                {
                    if (x == -10)
                    {
                        sword[col, a - 1] = colors[6];
                        sword[col, a] = White;
                        sword[col, a + 1] = colors[4];
                    }
                    else sword[col, a] = colors[x < -10 ? 5 : 3];
                }
                else if (x <= -5)
                {
                    sword[col, a] = Leather[x % 2 != 0 ? 2 : 1];
                    sword[col, a + 1] = Leather[x % 2 != 0 ? 1 : 0];
                }
                else if (x <= -3)
                {
                    for (int y = a - 3; y <= a + 3; y++)
                    {
                        bool end = Abs(y - a) == 3;
                        sword[col, y] = y == a ? colors[x == -4 ? 6 : 4] : x == -4
                            ? (end ? Gold[3] : Mix(Gold[4], colors[6], 0.3)) : Gold[end ? 0 : 1];
                    }
                }
                else
                {
                    uint edge = Abs(col - 0.5) < 6 ? colors[6] : Mix(Steel[4], colors[6], 0.45);
                    if (x < 9) sword[col, a - 1] = edge;
                    if (x < 10) sword[col, a] = x == 9 ? edge : Mix(Steel[3], colors[4], 0.2);
                    sword[col, a + 1] = Steel[x == 10 ? 2 : 0];
                }
            }
            sword.Outline(Hex(0x0d0b14));
        }

        private void DrawSword(double phase)
        {
            PickupDrawing.Shadow(painter, 3.5, 12.5, 0.95);
            sword.Draw(painter);
            double g = (phase - 0.72) / 0.16;
            if (g <= 0 || g >= 1) return;
            double x = -1 + 9 * ((1 - Cos(g * PI)) / 2);
            PickupDrawing.Glint(painter, x + 4, Axis(RoundPixel(x)) - 1, 2.6 * Sin(g * PI), White, 0.5);
        }
    }
}
