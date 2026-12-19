using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/chest-open.js. See NOTICE.txt.
    internal sealed partial class ChestOpenEffect
    {
        private static readonly uint[] Iron =
            { Hex(0x0e0d16), Hex(0x1d1c28), Hex(0x2f2e3e), Hex(0x474658), Hex(0x6a6a7e), Hex(0x9898ac) };
        private readonly PickupLayer chest = new PickupLayer(40, 44);
        private readonly LidRow[] rows = new LidRow[32];

        private struct LidRow
        {
            internal double Angle, Depth, Light;
            internal bool Visible, Outside, Crest, Seam;
        }

        // Project the rotating half ellipse. Only the nearest strip at each screen row is visible.
        private int ProjectLid(double angle)
        {
            const double cs = 0.94, sn = 0.34, height = 9 / cs;
            double ct = Cos(angle), st = Sin(angle);
            Array.Clear(rows, 0, rows.Length);
            int first = rows.Length;
            for (int i = 0; i <= 260; i++)
            {
                double a = i / 260.0 * PI, ca = Cos(a), sa = Sin(a), dz = 6 + 6 * ca, dy = 5.5 * sa;
                double z = -6 + dz * ct - dy * st, y = height + dz * st + dy * ct;
                if (y < height - 0.05) continue;
                double depth = z * cs + y * sn;
                int row = (int)Floor(-(y * cs + (6 - z) * sn)) + rows.Length;
                if (rows[row].Visible && depth <= rows[row].Depth) continue;
                double nz = ca / 6, ny = sa / 5.5, length = Sqrt(nz * nz + ny * ny);
                nz /= length;
                ny /= length;
                double rz = nz * ct - ny * st, ry = nz * st + ny * ct;
                rows[row] = new LidRow { Visible = true, Angle = a, Depth = depth, Outside = rz * cs + ry * sn > 0,
                    Light = ry * 0.95 + rz * 0.3 - 0.2 };
                first = Min(first, row);
            }
            int crest = -1;
            for (int i = first; i < rows.Length; i++)
                if (rows[i].Visible && rows[i].Outside && (crest < 0 || rows[i].Light > rows[crest].Light)) crest = i;
            if (crest >= 0 && rows[crest].Light > 0.5) rows[crest].Crest = true;
            for (int seam = 1; seam <= 2; seam++)
            {
                double distance = 0.4;
                int best = -1;
                for (int i = first; i < rows.Length; i++)
                {
                    if (!rows[i].Visible) continue;
                    double d = Abs(rows[i].Angle - seam * PI / 3);
                    if (d >= distance) continue;
                    best = i;
                    distance = d;
                }
                if (best >= 0) rows[best].Seam = true;
            }
            return first;
        }

        private uint Heat(int i, double g) => colors[Max(0, Min(7, Round(i + g * 2.2)))];

        private void Hoard(double g)
        {
            for (int y = -13; y <= -10; y++)
            for (int x = -12; x < 12; x++)
            {
                double noise = PixelFxRandom.At(x, y, 7);
                int k = noise < 0.18 ? 5 : noise < 0.55 ? 4 : 3;
                chest[x, y] = y == -13 && Abs(x + 0.5) > 9 ? wood[2] : Heat(k - (y == -13 ? 1 : 0), g);
            }
            for (int x = -9; x < 9; x++)
            {
                int top = -13 - Round(2.2 * Pow(Cos((x + 0.5) / 10 * (PI / 2)), 1.4));
                for (int y = top; y < -13; y++)
                    chest[x, y] = Heat(y == top || PixelFxRandom.At(x, y, 3) < 0.3 ? 5 : 4, g);
            }
        }

        private static int Tone(double l) => l > 0.6 ? 5 : l > 0.25 ? 4 : l > -0.1 ? 3 : l > -0.45 ? 2 : 1;

        private void Lid(double angle, double g)
        {
            int first = ProjectLid(angle);
            for (int i = first; i < rows.Length; i++)
            {
                ref var row = ref rows[i];
                if (!row.Visible) continue;
                double u = row.Angle;
                for (int x = -12; x < 12; x++)
                {
                    bool corner = x == -12 || x == 11, left = x == -9 || x == 7;
                    double side = (x + 12.5) / 24;
                    uint ink;
                    if (row.Outside)
                    {
                        if (i == first && corner && angle < 0.6) continue;
                        double l = row.Light + 0.2 - side * 0.35 - (i == first ? 0.45 : 0);
                        bool hasp = x >= -2 && x <= 1;
                        if (u < 0.3 || (u < 0.55 && hasp))
                        {
                            int level = Tone(l + (hasp ? 0.15 : 0.1));
                            ink = colors[level >= 4 ? level + 1 : level + 2];
                        }
                        else if (corner) ink = Iron[x < 0 ? 4 : 2];
                        else if (left || x == -8 || x == 8) ink = Iron[Tone(l + (left ? 0.3 : -0.3))];
                        else if (row.Seam) ink = wood[0];
                        else
                        {
                            ink = wood[row.Crest && side < 0.62 ? 6 : Tone(l)];
                            if (PixelFxRandom.At(x >> 1, Round(u * 6), 11) < 0.2)
                                ink = wood[Max(0, Array.IndexOf(wood, ink) - 1)];
                        }
                    }
                    else
                    {
                        double k = g * Pow(u / PI, 1.3);
                        ink = corner ? wood[0] : u < 0.3 ? Heat(1, g) : row.Seam ? wood[0] :
                            k > 0.6 ? Mix(wood[4], colors[5], 0.3) : wood[k > 0.35 ? 3 : k > 0.15 ? 2 : 1];
                    }
                    chest[x, i - rows.Length] = ink;
                }
            }
        }

        private void PaintChest(double angle, double g)
        {
            chest.Begin(-20, -32);
            if (angle > 1.2) Lid(angle, g);
            Hoard(g);
            if (angle <= 1.2) Lid(angle, g);
            for (int y = -9; y < 0; y++)
            for (int x = -12; x < 12; x++)
            {
                double side = (x + 12.5) / 24;
                uint ink;
                if (y == -9) ink = colors[side < 0.3 ? 6 : side < 0.7 ? 5 : 4];
                else if (y == -1 || y == -5) ink = wood[y == -1 ? 1 : 0];
                else
                {
                    bool top = y == -8 || y == -4, bottom = y == -6 || y == -2;
                    ink = wood[top ? (side < 0.45 ? 4 : 3) : bottom ? 2 : 3];
                    if (!top && PixelFxRandom.At(x >> 1, y, 5) < 0.2) ink = wood[bottom ? 1 : 2];
                }
                if (x == -12) ink = y == -9 ? colors[5] : Iron[4];
                if (x == 11) ink = y == -9 ? colors[3] : Iron[2];
                if (y > -9 && (x == -9 || x == 7)) ink = Iron[y == -7 || y == -3 ? 5 : 4];
                if (y > -9 && (x == -8 || x == 8)) ink = Iron[2];
                chest[x, y] = ink;
            }
            for (int y = -9; y <= -4; y++)
            for (int x = -2; x <= 1; x++)
                chest[x, y] = colors[x == 1 || y == -4 ? 3 : x == -2 && y == -9 ? 7 : 5];
            uint key = g < 0.15 ? wood[0] : g < 0.4 ? colors[4] : g < 0.7 ? colors[6] : White;
            chest[-1, -7] = chest[0, -7] = chest[-1, -6] = key;
            chest[0, -6] = Scale(key, 0.85);
            chest.Outline(wood[0]);
        }
    }
}
