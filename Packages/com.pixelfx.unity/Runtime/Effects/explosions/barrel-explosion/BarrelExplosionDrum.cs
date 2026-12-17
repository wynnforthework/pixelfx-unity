using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/barrel-explosion.js. See NOTICE.txt.
    internal static class BarrelExplosionDrum
    {
        internal const double Height = 22;
        private const double HalfWidth = 8;
        private static readonly uint Outline = Hex(0x1a1422);
        private static readonly uint[] Paint =
            { Hex(0x1c0a0e), Hex(0x4a1218), Hex(0x7c1a1e), Hex(0xb02a26), Hex(0xd8483a), Hex(0xf08a70) };

        internal static void Draw(PixelPainter p, double time, uint glow)
        {
            double k = time / BarrelExplosionEffect.Rupture;
            double x = Sin(time * 70) * k * k * 1.4, y = -Abs(Sin(time * 53)) * k * k * 0.8;
            double bulge = Floor(k * k * 2 + 0.5);
            p.Shade(x - HalfWidth - 1, y - Height - 3, x + HalfWidth + 1, y + 0.5,
                (x, y), static (px, py, s) =>
                {
                    double dx = (px - s.x) / HalfWidth, v = (s.y - py) / Height;
                    if (Abs(dx) > 1.1 || v < 0 || v > 1.05) return default;
                    if (Abs(dx) > 0.92 || v > 0.97 || v < 0.04) return (Outline, 1);
                    double lit = -dx;
                    if (v > 0.44 && v < 0.56)
                        return (Hex(lit > 0.3 ? 0xe8d8b0u : lit > -0.4 ? 0xb8a888u : 0x6e6050u), 1);
                    int shade = lit > 0.55 ? 5 : lit > 0.15 ? 4 : lit > -0.35 ? 3 : lit > -0.75 ? 2 : 1;
                    if (Abs(v - 0.33) < 0.035 || Abs(v - 0.67) < 0.035) shade = Max(1, shade - 2);
                    else if (Abs(v - 0.31) < 0.03 || Abs(v - 0.65) < 0.03) shade = Min(5, shade + 1);
                    return (Paint[shade], 1);
                });
            Ellipse(p, x, y - Height - bulge * 0.5, HalfWidth - 0.5, 2.2 + bulge * 0.4, Paint[1], 0.7, 1);
            p.Glow(0, -Height, 10 + 8 * k, glow, 0.25 + 0.35 * k * k * (0.6 + 0.4 * Sin(time * 40)));
        }

        private static void Ellipse(PixelPainter p, double x, double y, double rx, double ry, uint fill, double rim, double fade)
        {
            p.Shade(x - rx, y - ry, x + rx, y + ry, (x, y, rx, ry, fill, rim, fade), static (px, py, s) =>
            {
                double dx = (px - s.x) / s.rx, dy = (py - s.y) / s.ry;
                double distance = dx * dx + dy * dy;
                if (distance > 1) return default;
                return (distance > s.rim * s.rim ? Paint[dy < 0 ? 4 : 2] : s.fill, s.fade);
            });
        }

        internal static void DrawPlate(PixelPainter p, uint[] fire, double x, double y, double angle,
            double length, double heat, double life)
        {
            double fade = Min(1, life / 0.5), dx = Cos(angle), dy = Sin(angle);
            bool face = Cos(angle * 1.7) > 0;
            for (double d = -length / 2; d <= length / 2; d += 0.5)
            {
                double u = 2 * d / length, bow = (1 - u * u) * 1.2;
                double px = x + dx * d - dy * bow, py = y + dy * d + dx * bow;
                bool hot = heat > 0.3 && Abs(d) > length / 2 - 1;
                p.Dot(px + dy, py - dx, Outline, fade);
                p.Dot(px, py, hot ? fire[heat > 0.6 ? 3 : 5] : Paint[face ? 4 : 1], fade);
                p.Dot(px - dy, py + dx, face ? Paint[2] : Outline, fade);
            }
            if (heat > 0.3) p.Glow(x, y, 6, fire[4], 0.25 * heat * fade);
        }

        internal struct Lid
        {
            private double x, y, vx, vy, angle, spin;
            private bool atRest;
            internal double X => x;

            internal static Lid Launch(ref PixelFxRandom random) => new Lid
            {
                y = -Height, vx = random.Range(-40, 40), vy = -random.Range(430, 480),
                spin = (random.Range(0, 1) < 0.5 ? -1 : 1) * random.Range(10, 14),
            };

            internal bool Step()
            {
                if (atRest) return false;
                const double dt = ImpactParticles.Step;
                vy += 950 * dt;
                vx -= vx * 0.4 * dt;
                x += vx * dt;
                y += vy * dt;
                angle += spin * dt;
                if (y < -1 || vy <= 0) return false;
                y = -1;
                if (vy > 160)
                {
                    vy *= -0.3;
                    vx *= 0.5;
                    spin *= 0.5;
                }
                else atRest = true;
                return true;
            }

            internal void Draw(PixelPainter p, double fade)
            {
                double rx = atRest ? 7.5 : Max(0.8, Abs(Cos(angle)) * 7.5);
                double ry = atRest ? 1.6 : Max(1.2, Abs(Sin(angle)) * 7.5);
                double cy = atRest ? y - 0.5 : y;
                Ellipse(p, x, cy, rx + 0.8, ry + 0.8, Outline, 1, fade);
                Ellipse(p, x, cy, rx, ry, Paint[3], 0.65, fade);
            }
        }
    }
}
