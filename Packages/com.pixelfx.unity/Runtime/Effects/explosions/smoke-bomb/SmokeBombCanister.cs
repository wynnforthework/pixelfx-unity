using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/smoke-bomb.js. See NOTICE.txt.
    internal struct SmokeBombCanister
    {
        private const double Radius = 4;
        private static readonly uint[] Metal =
            { Hex(0x16121e), Hex(0x2a2434), Hex(0x443c52), Hex(0x686078), Hex(0x9c94ac) };
        private static readonly uint[] Band = { Hex(0x3a1418), Hex(0x7a2a24), Hex(0xb84a34) };
        private static readonly uint Outline = Hex(0x1a1422), FuseInk = Hex(0x8a6a48);

        internal double X, Y;
        private double vx, vy, angle, spin;
        private bool resting;
        internal (double X, double Y) Fuse => (X + Sin(angle) * 6.5, Y - Cos(angle) * 6.5);

        // Upstream calibrates the resting point at 240 Hz, then plays the throw at 120 Hz.
        internal static SmokeBombCanister Launch()
        {
            var start = new SmokeBombCanister { X = -70, Y = -60, vx = 125, vy = -80, spin = 7 };
            var trial = start;
            for (int i = 0; i < 2400 && !trial.resting; i++) trial.Advance(1.0 / 240);
            start.X -= trial.X;
            return start;
        }

        internal void Kick(double horizontalSpeed, int direction)
        {
            vy = -95;
            vx = horizontalSpeed;
            spin = direction * 9;
            resting = false;
        }

        internal bool Advance(double dt)
        {
            if (resting) return false;
            bool bounced = false;
            vy += 900 * dt;
            X += vx * dt;
            Y += vy * dt;
            if (Y >= -Radius && vy > 0)
            {
                Y = -Radius;
                if (vy > 80)
                {
                    bounced = true;
                    vy *= -0.38;
                    vx *= 0.78;
                }
                else vy = 0;
            }
            if (vy == 0 && Y >= -Radius - 0.01)
            {
                vx -= vx * 3 * dt;
                if (Abs(vx) < 2)
                {
                    vx = 0;
                    resting = true;
                }
            }
            angle += (vy == 0 ? vx / Radius : spin) * dt;
            return bounced;
        }

        internal void Draw(PixelPainter p, bool live, double fade)
        {
            double ca = Cos(angle), sa = Sin(angle);
            p.Shade(X - 6, Y - 6, X + 6, Y + 6, (X, Y, ca, sa, fade), static (px, py, s) =>
            {
                double dx = px - s.X, dy = py - s.Y, d = Sqrt(dx * dx + dy * dy);
                if (d > Radius + 1) return default;
                if (d > Radius) return (Outline, s.fade);
                double v = -dx * s.sa + dy * s.ca, lit = -(dx * 0.6 + dy * 0.8) / Radius;
                if (Abs(v) < 0.9) return (Band[lit > 0.3 ? 2 : lit > -0.4 ? 1 : 0], s.fade);
                if (d < Radius * 0.5 && lit > 0.45) return (Metal[4], s.fade);
                return (Metal[lit > 0.5 ? 3 : lit > 0 ? 2 : lit > -0.5 ? 1 : 0], s.fade);
            });
            double x = X + sa * Radius, y = Y - ca * Radius;
            if (live) p.Line(x, y, x + sa * 2.5, y - ca * 2.5, FuseInk, fade);
            else p.Dot(x, y, Metal[0], fade);
        }
    }
}
