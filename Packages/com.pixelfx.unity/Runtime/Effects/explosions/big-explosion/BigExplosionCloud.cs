using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/_lib.js, specialized for Big Explosion.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BigExplosionCloud
    {
        internal static readonly uint[] Smoke =
            { Hex(0x83777f), Hex(0x6e6470), Hex(0x575060), Hex(0x3f3947), Hex(0x29242f) };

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
            internal double Depth, X, Y, Radius, Fire, Glow, Alpha;
            internal int Shade;
        }

        private readonly PlumeLobe[] plume = new PlumeLobe[42];
        private readonly List<ColumnLobe> column = new List<ColumnLobe>(64);
        private readonly List<Lobe> sorted = new List<Lobe>(64);
        private double age, roll, growth, columnAge, accumulator;

        internal double X => 0;
        internal double Y { get; private set; }
        internal double Tube => 9 + 12 * growth;
        internal double Ring => 2 + 17 * growth;
        internal double Hot => Clamp(Heat + 0.3);
        private double Heat => 1.2 - 0.42 * age;
        private double Top => Y + Tube * 0.45;

        internal void Reset(ref PixelFxRandom random)
        {
            age = roll = growth = columnAge = accumulator = 0;
            Y = -34;
            column.Clear();
            sorted.Clear();
            for (int i = 0; i < plume.Length; i++)
                plume[i] = new PlumeLobe
                {
                    Angle = 2 * PI * ((i * 0.618034 + random.Range(-0.08, 0.08)) % 1),
                    Azimuth = 2 * PI * (i + random.Range(-0.35, 0.35)) / plume.Length,
                    Offset = random.Range(-0.55, 0.12),
                    Size = random.Range(6, 11),
                    Heat = random.Range(-0.22, 0.08),
                    DriftX = random.Range(-1, 1),
                    DriftY = random.Range(-1, 0.4),
                    Fade = random.Range(-0.9, 0.5),
                    Glow = random.Range(0.55, 1.15),
                };
        }

        internal void AdvancePlume(double dt)
        {
            age += dt;
            roll += 2.6 * (0.12 + 0.88 * Exp(-age / 1.7)) * dt;
            growth = 1 - Exp(-age);
            Y = -34 - 118 * (1 - Exp(-age / 1.25)) - 4 * age;
        }

        internal void AdvanceColumn(double dt, bool active, ref PixelFxRandom random)
        {
            columnAge += dt;
            double length = Max(10, -Top);
            if (active)
            {
                for (accumulator += dt * 28 * (85 / length); accumulator > 1; accumulator--)
                    column.Add(new ColumnLobe
                    {
                        Y = -1,
                        X = random.Range(-1, 1),
                        Size = random.Range(7, 11),
                        Phase = random.Range(0, 2 * PI),
                        Speed = random.Range(0.8, 1.2),
                    });
            }

            for (int i = column.Count - 1; i >= 0; i--)
            {
                var b = column[i];
                double u = Clamp(-b.Y / length);
                b.Y -= 85 * b.Speed * (0.45 + 0.55 * Min(1, -b.Y / 24)) * dt;
                b.Alpha = Min(1, b.Alpha + dt * 4);
                if (!active) b.Alpha -= dt * (2 - u);
                if (b.Y < Top || b.Alpha <= 0) column.RemoveAt(i);
                else column[i] = b;
            }
        }

        internal void Draw(PixelPainter painter, uint[] fire, double t)
        {
            ProjectColumn(t);
            foreach (var lobe in sorted) DrawLobe(painter, fire, lobe);

            ProjectPlume();
            foreach (var lobe in sorted)
            {
                DrawLobe(painter, fire, lobe);
                if (lobe.Fire > 0.25)
                    painter.Glow(lobe.X, lobe.Y, lobe.Radius * 1.25 + 2, fire[2], 0.07 * lobe.Fire);
            }
            if (Hot > 0) painter.Glow(X, Y, (Ring + Tube) * 1.8 + 14, fire[3], 0.32 * Hot);
        }

        // Stable insertion preserves spawn order at equal depth, including after backward seeks.
        private void Insert(Lobe lobe)
        {
            int i = sorted.Count;
            while (i > 0 && sorted[i - 1].Depth > lobe.Depth) i--;
            sorted.Insert(i, lobe);
        }

        private void ProjectColumn(double t)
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
                    X = b.X * (5 + 18 * foot) * 0.45 + Sin(columnAge * 1.7 + b.Phase + u * 3) * 2.5 * u,
                    Y = b.Y - radius * 0.3 * foot,
                    Radius = radius,
                    Fire = Clamp((1 - t / 1.4) * (1.1 - u * 0.9)),
                    Glow = Hot * Smooth(0.55, 1, u),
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
                double fade = 1 - Smooth(4.4 + q.Fade, 6.4 + q.Fade * 0.5, age);
                if (fade <= 0) continue;
                double loose = Pow(Smooth(4.4 - 1.8 + q.Fade, 6.4, age), 1.5) * 22;
                double angle = q.Angle - roll, up = Sin(angle), outward = Cos(angle);
                double tube = Tube * (1 + q.Offset), radius = Ring + tube * outward;
                double x = radius * Cos(q.Azimuth), z = radius * Sin(q.Azimuth);
                double heat = Heat + q.Heat - 0.18 * Max(0, outward) * Clamp(age * 2)
                    + 0.5 * Max(0, -up) * Clamp(Heat + 0.6);
                double fire = Clamp((heat - 0.2) / 0.75), center = 1 - Min(1, Abs(x) / span);
                Insert(new Lobe
                {
                    Depth = z / span,
                    X = X + x + q.DriftX * loose,
                    Y = Y - tube * up * 0.72 + z * 0.22 + q.DriftY * loose,
                    Radius = q.Size * (0.5 + 0.5 * growth) * (1 + 0.9 * Clamp(1 - heat)) * (1 + 0.35 * (1 - fade)),
                    Fire = fire,
                    Glow = Clamp((Heat + 0.45) / 0.85) * (0.4 + 0.35 * Max(0, -up) + 0.4 * center) * q.Glow,
                    Alpha = fade * (0.82 + 0.18 * fire),
                    Shade = (age / 6.4 > 0.72 ? 1 : 0) + (z / span < -0.35 ? 1 : 0),
                });
            }
        }

        private static void DrawLobe(PixelPainter painter, uint[] fire, Lobe b)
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
                        double glow = b.Glow * (0.82 * dy + 0.3 * nz);
                        if (glow > 0.45)
                        {
                            ink = fire[glow > 0.66 ? 4 : 5];
                            light = 0.1 * b.Glow;
                        }
                        else if (glow > 0.3) ink = fire[6];
                        else if (glow > 0.2) ink = fire[7];
                        else
                        {
                            double s = sky * 0.5 + 0.5;
                            int i = s > 0.8 ? 0 : s > 0.62 ? 1 : s > 0.42 ? 2 : s > 0.22 ? 3 : 4;
                            ink = Smoke[Min(4, i + b.Shade)];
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
