using System;
using System.Collections.Generic;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Dithered ramp and approaching-side color shift adapted from Sprite Fusion black hole,
    // MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class BlackHoleEffect
    {
        private static readonly (double Inner, double Outer, int Turns, double Heat, double Offset)[] Bands =
        {
            (18, 24, 5, 1.35, 0.3), (26, 34, 3, 0.92, 1.9),
            (35.5, 46, 2, 0.64, 3.7), (47.5, 60, 1, 0.42, 5.2)
        };

        private struct Ray
        {
            internal int X, Y, Band;
            internal double Radius, Angle, Doppler, Lane, Distance, Azimuth;
            internal bool Occluded;
        }

        // The disk projection is fixed. Only the bands' brightness changes as they rotate.
        // Lazy initialization keeps this table independent of partial class field ordering.
        private static class Projection
        {
            internal static readonly Ray[] Rays = BuildRays();
            internal static readonly byte[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            internal static readonly uint Ice = Hex(0xe4f7ff);
        }

        private static bool ProjectBand(ref Ray ray, double x, double z)
        {
            double rho = Sqrt(x * x + z * z);
            for (int i = 0; i < Bands.Length; i++)
            {
                var band = Bands[i];
                if (rho < band.Inner || rho > band.Outer) continue;
                double w = (rho - band.Inner) / (band.Outer - band.Inner);
                double edge = Smooth(0, 0.18, w) * (1 - Smooth(0.78, 1, w));
                ray.Band = i;
                ray.Angle = Atan2(z, x);
                ray.Radius = rho;
                ray.Doppler = -x / rho;
                ray.Lane = (0.72 + 0.28 * Cos(rho * 2.3 + band.Offset)) * (0.35 + 0.65 * edge);
                return true;
            }
            return false;
        }

        private static Ray[] BuildRays()
        {
            var rays = new List<Ray>(4096);
            for (int row = -42; row <= 42; row++)
            for (int col = -62; col <= 62; col++)
            {
                double x = col + 0.5, y = row + 0.5;
                double u = x * CosTilt + y * SinTilt, v = -x * SinTilt + y * CosTilt;
                double d2 = u * u + v * v, r = Sqrt(d2);
                var ray = new Ray { X = col, Y = CenterY + row, Band = -1, Distance = r, Azimuth = Atan2(v, u) };
                // Look for a straight path to the near disk before tracing its lensed far side.
                bool near = v > 0 && ProjectBand(ref ray, u, -v / Inclination);
                ray.Occluded = !near && d2 < (Shadow - 0.6) * (Shadow - 0.6);
                if (!near && r > Shadow)
                {
                    double bend = 1 - Bend * Bend / (r * r);
                    double z = -v * bend / (bend > 0 ? 0.46 : Inclination);
                    if (z > 0) ProjectBand(ref ray, u * bend, z);
                }
                if (ray.Band >= 0 || r < Shadow + 4) rays.Add(ray);
            }
            return rays.ToArray();
        }

        private void DrawDisk(double t, double phase, double pulse)
        {
            foreach (ref readonly var ray in Projection.Rays.AsSpan())
            {
                double intensity = 0;
                if (ray.Band >= 0)
                {
                    var b = Bands[ray.Band];
                    double angle = ray.Angle - Tau * b.Turns * t / Period;
                    double streak = 0.62 + 0.22 * Cos(7 * angle + ray.Radius * 0.8 + b.Offset)
                        + 0.16 * Cos(13 * angle - ray.Radius * 1.6 + b.Offset * 2);
                    intensity = b.Heat * streak * ray.Lane;
                }

                if (intensity < 0.06)
                {
                    if (ray.Distance < Shadow - 0.4) painter.Dot(ray.X, ray.Y, colors[0]);
                    else if (ray.Distance < Shadow + 0.7)
                    {
                        double k = 0.5 + 0.5 * Cos(3 * ray.Azimuth + phase) + pulse * 0.4;
                        uint ring = k > 0.55 ? White : colors[7];
                        painter.Dot(ray.X, ray.Y, ring);
                        painter.Light(ray.X, ray.Y, ring, 0.3);
                    }
                    continue;
                }

                double brightness = intensity * 1.3 * (1 + 0.55 * ray.Doppler) * (1 + 0.25 * pulse);
                double f = Min(1, brightness) * 7;
                int level = (int)Floor(f);
                int cell = ((ray.Y & 3) << 2) | (ray.X & 3);
                if (f - level > (Projection.Bayer[cell] + 0.5) / 16) level++;
                if (level == 0 && brightness < 0.12) continue;
                uint ink = level == 7 ? White : colors[level + 1];
                if (ray.Doppler > 0.35 && level >= 5)
                    ink = Mix(ink, Projection.Ice, Min(1, (ray.Doppler - 0.35) * 2));
                if (ray.Doppler < -0.4 && level >= 2 && level < 6) ink = Mix(ink, colors[3], 0.35);
                painter.Dot(ray.X, ray.Y, ink);
                if (level >= 4 && ((ray.X + ray.Y) & 1) == 0)
                    painter.Light(ray.X, ray.Y, ink, 0.3 * Min(1, brightness - 0.35));
            }
        }

        private void FinishShadow(double pulse)
        {
            // Clear light last, including glow from passing debris. Keep the near bands across the core.
            foreach (ref readonly var ray in Projection.Rays.AsSpan())
            {
                if (ray.Occluded) painter.ClearLight(ray.X, ray.Y);
                else if (ray.Distance >= Shadow - 0.4 && ray.Distance < Shadow + 4)
                {
                    double f = 1 - (ray.Distance - (Shadow - 0.4)) / ((Shadow + 4) - (Shadow - 0.4));
                    painter.Light(ray.X, ray.Y, colors[6], f * f * (0.35 + 0.3 * pulse));
                }
            }
        }
    }
}
