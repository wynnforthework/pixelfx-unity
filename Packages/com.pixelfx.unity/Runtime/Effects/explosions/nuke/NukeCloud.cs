using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/_lib.js, cel-shaded plume and column for Nuke.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class NukeEffect
    {
        private static readonly uint[] Cap =
            { Hex(0xa0918c), Hex(0x7c6f6e), Hex(0x5f5458), Hex(0x40373f), Hex(0x271f27) };

        private struct PlumeLobe
        {
            internal double Angle, Azimuth, Offset, Size, Heat, DriftX, DriftY, Fade, Glow;
        }

        private struct ColumnLobe
        {
            internal double Y, X, Size, Phase, Alpha, Speed;
        }

        private struct Lobe
        {
            internal double Depth, X, Y, Radius, Fire, Glow, Alpha, Fade, Outward;
            internal int Shade;
        }

        private readonly PlumeLobe[] plume = new PlumeLobe[50];
        private readonly List<ColumnLobe> column = new List<ColumnLobe>(160);
        private readonly List<Lobe> sorted = new List<Lobe>(160);
        private double capY, age, roll, growth, columnAge, accumulator;

        private double Tube => 14 + 12 * growth;
        private double Ring => 4 + 42 * growth;
        private double Heat => 1.25 - 0.42 * age;
        private double HeatFraction => Clamp(Heat + 0.3);
        private double Ember => Clamp((Heat + 1) / 1.1);
        private double Top => capY + Tube * 0.3;

        private void ResetCloud()
        {
            age = roll = growth = columnAge = accumulator = 0;
            capY = -26;
            column.Clear();
            sorted.Clear();
            for (int i = 0; i < plume.Length; i++)
                plume[i] = new PlumeLobe
                {
                    Angle = 2 * PI * ((i * 0.618034 + random.Range(-0.08, 0.08)) % 1),
                    Azimuth = 2 * PI * (i + random.Range(-0.35, 0.35)) / plume.Length,
                    Offset = random.Range(-0.55, 0.12),
                    Size = random.Range(9.5, 14.5),
                    Heat = random.Range(-0.22, 0.08),
                    DriftX = random.Range(-1, 1),
                    DriftY = random.Range(-1, 0.4),
                    Fade = random.Range(-0.9, 0.5),
                    Glow = random.Range(0.55, 1.15),
                };
        }

        private void AdvancePlume()
        {
            age += Step;
            roll += 2.4 * (0.12 + 0.88 * Exp(-age / 2.4)) * Step;
            growth = 1 - Exp(-age / 1.6);
            capY = -26 - 152 * (1 - Exp(-age / 1.7)) - 3 * age;

            if (!full || age <= 4 || age >= 6.4) return;
            // The upstream rim sheds smoke in depth order, sharing the column's random stream.
            ProjectPlume();
            double chance = 1.6 * Step * Smooth(4, 5, age);
            foreach (var b in sorted)
            {
                if (b.Outward < 0.2 || !Chance(chance * b.Fade)) continue;
                double x = b.X, y = b.Y - capY, length = Sqrt(x * x + y * y);
                if (length > 0) { x /= length; y /= length; }
                Spawn(Kind.Smoke, b.X + x * b.Radius * 0.6, b.Y + y * b.Radius * 0.6,
                    x * random.Range(10, 26), y * random.Range(4, 12) - random.Range(2, 8),
                    random.Range(1, 1.7), Cap[(int)random.Range(0, 2)], b.Radius * random.Range(0.3, 0.45));
            }
        }

        private void AdvanceColumn(bool active)
        {
            columnAge += Step;
            double length = Max(10, -Top);
            if (active)
            {
                for (accumulator += Step * 84 * (125 / length); accumulator > 1; accumulator--)
                    column.Add(new ColumnLobe
                    {
                        Y = -1,
                        X = random.Range(-1, 1),
                        Size = random.Range(5.5, 7),
                        Phase = random.Range(0, 2 * PI),
                        Speed = random.Range(0.8, 1.2),
                    });
            }

            for (int i = column.Count - 1; i >= 0; i--)
            {
                var b = column[i];
                double u = Clamp(-b.Y / length);
                b.Y -= 125 * b.Speed * (0.45 + 0.55 * Min(1, -b.Y / 24)) * Step;
                b.Alpha = Min(1, b.Alpha + Step * 4);
                if (!active) b.Alpha -= Step * (2 - u);
                if (b.Y < Top || b.Alpha <= 0) column.RemoveAt(i);
                else column[i] = b;
            }
        }

        private void DrawCloud()
        {
            ProjectPlume();
            foreach (var lobe in sorted)
            {
                DrawLobe(lobe, Cap);
                if (lobe.Fire > 0.25)
                    painter.Glow(lobe.X, lobe.Y, lobe.Radius * 1.25 + 2, fire[2], 0.07 * lobe.Fire);
            }
            double span = Ring + Tube;
            if (HeatFraction > 0) painter.Glow(0, capY, span * 1.8 + 14, fire[3], 0.32 * HeatFraction);
            if (Ember > 0.05) painter.Glow(0, Top, span * (0.5 + 0.7 * Ember) + 8, fire[4], 0.22 * Ember * Ember);
            DrawHollow();
            ProjectColumn();
            foreach (var lobe in sorted) DrawLobe(lobe, dust);
        }

        private void DrawHollow()
        {
            double alpha = 1 - Smooth(6, 8.3 - 0.6, time - Lift);
            if (alpha <= 0) return;
            double cy = capY + Tube * 0.42, rx = Ring * 0.7 + 5, ry = Tube * 0.28 + 2;
            double glow = Ember;
            for (int y = (int)Floor(cy - ry); y <= cy + ry; y++)
            for (int x = (int)Floor(-rx); x <= rx; x++)
            {
                double dx = (x + 0.5) / rx, dy = (y + 0.5 - cy) / ry, d = Sqrt(dx * dx + dy * dy);
                if (d > 1) continue;
                uint ink = d < 0.55 * glow ? Mix(Cap[4], fire[d < 0.3 * glow ? 5 : 6], 0.75 * glow) : Cap[4];
                painter.BlendPixel(x, y, ink, (d < 0.6 ? 0.8 : d < 0.85 ? 0.5 : 0.22) * alpha);
            }
        }

        // Stable insertion preserves spawn order at equal depth, including after backward seeks.
        private void Insert(Lobe lobe)
        {
            int i = sorted.Count;
            while (i > 0 && sorted[i - 1].Depth > lobe.Depth) i--;
            sorted.Insert(i, lobe);
        }

        private void ProjectColumn()
        {
            sorted.Clear();
            double length = Max(10, -Top);
            foreach (var b in column)
            {
                double u = Clamp(-b.Y / length), foot = Pow(1 - u, 4);
                double radius = b.Size * (0.75 + 0.5 * foot + 0.35 * u) * Min(1, b.Alpha * 1.5);
                Insert(new Lobe
                {
                    Depth = b.Y,
                    X = b.X * (3.5 + 22 * foot) * 0.45 + Sin(columnAge * 1.7 + b.Phase + u * 3) * 1.4 * u,
                    Y = b.Y - radius * 0.3 * foot,
                    Radius = radius,
                    Fire = Clamp(Clamp(1 - time / 1.8) * (1.1 - u * 0.9)),
                    Glow = Ember * 0.8 * Smooth(0.55, 1, u),
                    Alpha = b.Alpha * (1 - Smooth(0.85, 1, u)) * 0.9,
                    Shade = u > 0.5 ? 0 : 1,
                });
            }
        }

        private void ProjectPlume()
        {
            sorted.Clear();
            double span = Ring + Tube;
            foreach (var q in plume)
            {
                double fade = 1 - Smooth(6.0 + q.Fade, 8.3 + q.Fade * 0.5, age);
                if (fade <= 0) continue;
                double loose = Pow(Smooth(6.0 - 1.8 + q.Fade, 8.3, age), 1.5) * 26;
                double angle = q.Angle - roll, up = Sin(angle), outward = Cos(angle);
                double tube = Tube * (1 + q.Offset), radius = Ring + tube * outward;
                double x = radius * Cos(q.Azimuth), z = radius * Sin(q.Azimuth);
                double heat = Heat + q.Heat - 0.18 * Max(0, outward) * Clamp(age * 2)
                    + 0.6 * Max(0, -up) * Clamp(Heat + 0.6);
                double fire = Clamp((heat - 0.2) / 0.75), distance = Sqrt(x * x + z * z) / span;
                Insert(new Lobe
                {
                    Depth = z / span,
                    Outward = outward,
                    Fade = fade,
                    X = x + q.DriftX * loose,
                    Y = capY - tube * up * 0.48 + z * 0.16 + q.DriftY * loose,
                    Radius = q.Size * (0.5 + 0.5 * growth) * (1 + 0.45 * Clamp(1 - heat)) * (1 + 0.35 * (1 - fade)),
                    Fire = fire,
                    Glow = Ember * Clamp((0.3 + 1.15 * Ember - distance) / 0.45) * (0.45 + 0.55 * Max(0, -up)) * q.Glow,
                    Alpha = fade * (0.82 + 0.18 * fire),
                    Shade = (age / 8.3 > 0.72 ? 1 : 0) + (up < -0.35 ? 1 : 0) + (z / span < -0.35 ? 1 : 0),
                });
            }
        }

        private void DrawLobe(Lobe b, uint[] smoke)
        {
            double r = b.Radius;
            if (r < 0.7 || b.Alpha <= 0.01) return;
            double rim = 1 - Min(0.35, 1.6 / r), seam = 1 - Min(0.3, 1.3 / r);
            double edgeAlpha = b.Alpha * (0.55 + 0.4 * (1 - Min(1, b.Alpha)));
            for (int y = (int)Floor(b.Y - r); y <= b.Y + r; y++)
            {
                double dy = (y + 0.5 - b.Y) / r;
                if (dy * dy >= 1) continue;
                double halfWidth = r * Sqrt(1 - dy * dy);
                for (int x = (int)Floor(b.X - halfWidth - 0.5); x <= b.X + halfWidth; x++)
                {
                    double dx = (x + 0.5 - b.X) / r, d2 = dx * dx + dy * dy;
                    if (d2 > 1) continue;
                    double d = Sqrt(d2), nz = Sqrt(1 - d2);
                    double sky = -0.5 * dx - 0.66 * dy + 0.56 * nz;
                    double heat = b.Fire * (1.32 - 0.78 * d) + 0.14 * sky * b.Fire;
                    double light = 0;
                    uint ink;
                    if (heat > 0.44)
                    {
                        int i = Min(6, Max(0, (int)Floor((1.3 - heat) * 8 * 0.78)));
                        if (d > seam) i = Min(6, Max(4, i + 2));
                        else if (d > seam - 0.22) i = Min(6, i + 1);
                        ink = fire[i];
                        light = 0.05 * b.Fire;
                    }
                    else
                    {
                        double lit = -0.42 * dx - 0.78 * dy + 0.46 * nz;
                        int tone = lit > 0.66 && d > 0.4 ? 0 : lit > 0.16 ? 1 : lit > -0.3 ? 2 : lit < -0.64 ? 4 : 3;
                        ink = smoke[Min(4, tone + b.Shade)];
                        if (lit <= -0.3)
                        {
                            double glow = b.Glow * (0.6 + 0.4 * dy);
                            if (glow > 0.55)
                            {
                                ink = fire[glow > 0.8 ? 5 : 6];
                                light = 0.08 * glow;
                            }
                            else if (glow > 0.34) ink = Mix(ink, fire[6], 0.6);
                            else if (glow > 0.16) ink = Mix(ink, fire[7], 0.45);
                        }
                    }
                    painter.BlendPixel(x, y, ink, heat > 0.44 || d <= rim ? b.Alpha : edgeAlpha);
                    if (light > 0) painter.Light(x, y, ink, light);
                }
            }
        }

        private static double Clamp(double value) => Max(0, Min(1, value));

        private static double Smooth(double start, double end, double value)
        {
            double u = Clamp((value - start) / (end - start));
            return u * u * (3 - 2 * u);
        }
    }
}
