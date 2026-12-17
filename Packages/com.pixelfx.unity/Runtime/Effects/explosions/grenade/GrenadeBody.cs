using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/grenade.js. See NOTICE.txt.
    internal sealed class GrenadeBody
    {
        private const double Radius = 6.2, Step = ImpactParticles.Step;
        private static readonly uint[] Green =
            { Hex(0x141a10), Hex(0x2c3a1e), Hex(0x4a5c30), Hex(0x6e8446), Hex(0x9ab06a) };
        private static readonly uint[] Metal =
            { Hex(0x2a2c36), Hex(0x5e6270), Hex(0x9a9eac), Hex(0xd0d4de) };
        private static readonly uint Outline = Hex(0x1a1422);

        private double y, vx, vy, angle, spin;
        private bool atRest;
        internal double X { get; private set; }
        internal (double X, double Y) Fuse => (X + Sin(angle) * 10.4, y - Cos(angle) * 10.4);

        internal GrenadeBody() => Reset();

        internal void Reset()
        {
            X = -140;
            y = -70;
            vx = 168;
            vy = -150;
            angle = 0;
            spin = -9;
            atRest = false;
        }

        internal bool Advance()
        {
            if (atRest) return false;
            bool bounced = false;
            vy += 900 * Step;
            X += vx * Step;
            y += vy * Step;
            if (y >= -Radius && vy > 0)
            {
                y = -Radius;
                if (vy > 90)
                {
                    bounced = true;
                    vy *= -0.36;
                    vx *= 0.8;
                }
                else vy = 0;
            }
            if (y >= -Radius - 0.01 && vy == 0)
            {
                vx -= vx * 2.4 * Step;
                spin = -vx / Radius;
                if (Abs(vx) < 3) atRest = true;
            }
            angle += spin * Step;
            return bounced;
        }

        internal void Draw(PixelPainter p, double time, uint[] colors)
        {
            double shake = GrenadeEffect.Smooth(GrenadeEffect.Blow - 0.45, GrenadeEffect.Blow, time);
            double offset = shake * Sin(time * 90) * 0.8, x = X + offset;
            p.Shade(x - 13, y - 13, x + 13, y + 13, (x, y, ca: Cos(angle), sa: Sin(angle)), static (px, py, s) =>
            {
                double dx = px - s.x, dy = py - s.y;
                double u = dx * s.ca + dy * s.sa, v = -dx * s.sa + dy * s.ca;
                if (v < -5 && v > -10.2 && Abs(u) < 2.4)
                    return (Metal[v < -9.4 || Abs(u) > 1.7 ? 0 : u < -0.6 ? 3 : 2], 1);
                double ring = (u + 3.4) * (u + 3.4) + (v + 8) * (v + 8);
                if (ring < 1.9 * 1.9 && ring > 0.9 * 0.9) return (Metal[2], 1);
                if (u > 2.2 && u < 3.6 && v > -8.6 && v < 2) return (Metal[u > 3 ? 0 : 1], 1);
                double ax = u / 5.1, ay = (v - 0.6) / 6.4, edge = ax * ax + ay * ay;
                if (edge > 1.2) return default;
                if (edge > 1) return (Outline, 1);
                // Grooves turn with the casing. The light stays in world space.
                double light = -(dx * 0.6 + dy * 0.8) / 6;
                bool groove = Abs((v + 30) % 3.1 - 1.55) < 0.45 || Abs((u + 30) % 3.4 - 1.7) < 0.45;
                double shade = 2 + light * 1.7 - (groove ? 1 : 0) + (edge < 0.3 && light > 0.3 ? 1 : 0);
                return (Green[Max(0, Min(4, (int)Floor(shade + 0.5)))], 1);
            });
            var tip = Fuse;
            p.Dot(tip.X + offset, tip.Y, colors[Sin(time * 50) > 0 ? 6 : 5]);
            p.Glow(tip.X + offset, tip.Y, 6 + 3 * shake, colors[4], 0.5 + 0.3 * Sin(time * 37));
        }
    }
}
