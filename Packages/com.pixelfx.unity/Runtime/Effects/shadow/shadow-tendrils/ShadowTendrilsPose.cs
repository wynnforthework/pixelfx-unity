using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/shadow-tendrils.js. See NOTICE.txt.
    internal sealed partial class ShadowTendrilsEffect
    {
        private const double Sink = 0.5;
        private struct Tendril
        {
            internal double X, Y, Length, Width, Lean, Curl, Wavelength, Frequency, Phase, Wave, Hook;
            internal double Start, Retract, WhipTime, Whip;
            internal bool Up, Down;
        }

        private struct Section
        {
            internal double X, Y, Nx, Ny, Width, U;
        }

        private readonly Tendril[] tendrils = new Tendril[7];
        // The longest tendril is 62 pixels, sampled every half pixel including the root.
        private readonly Section[] spine = new Section[125];

        private Tendril CreateTendril(int x, double y, int order, int last)
        {
            int side = Sign(x);
            var t = new Tendril
            {
                X = x + random.Range(-3, 3), Y = y,
                Length = y < 0 ? random.Range(46, 62) : random.Range(32, 46),
                Width = y < 0 ? random.Range(3.2, 4) : random.Range(3.8, 4.6),
                Lean = side * (0.06 + Abs(x) / 120.0) + random.Range(-0.06, 0.06),
                Curl = Chance(0.75) ? -side : side,
                Wavelength = random.Range(36, 50), Frequency = random.Range(4.5, 7) * Side(),
                Phase = random.Range(0, Tau), Wave = random.Range(0.06, 0.085), Hook = random.Range(0.15, 0.32),
                Start = 0.3 + order * 0.045 + random.Range(0, 0.03),
                Retract = 1.5 + last * 0.1 + random.Range(0, 0.05)
            };
            if (Chance(0.45))
            {
                t.WhipTime = random.Range(0.9, 1.5);
                t.Whip = random.Range(0.28, 0.45) * Side();
            }
            return t;
        }

        private static double Smooth(double x)
        {
            x = Clamp(x);
            return x * x * (3 - 2 * x);
        }

        private static double OutBack(double x, double amount) =>
            x <= 0 ? 0 : x >= 1 ? 1 : 1 + (amount + 1) * Pow(x - 1, 3) + amount * Square(x - 1);

        private int BuildSpine(in Tendril t)
        {
            double age = time - t.Start, emerge = Clamp(age / 0.2), sink = Clamp((time - t.Retract) / Sink);
            if (emerge <= 0 || sink >= 1) return 0;
            double lift = 0.07 * Sin(PI * Clamp(sink / 0.3));
            double u = Clamp((sink - 0.12) / 0.88);
            double down = u < 0.5 ? 4 * u * u * u : 1 - Pow(-2 * u + 2, 3) / 2;
            double rise = OutBack(emerge, 1.8) * (1 + lift) * (1 - down);
            double hidden = (1 - rise) * t.Length;
            double wave = t.Wave * (0.25 + 0.75 * Smooth((age - 0.08) / 0.42));
            double hook = (0.04 + t.Hook * OutBack(Clamp((age - 0.1) / 0.32), 2.5))
                * (1 + 0.5 * sink) * (1 + 0.18 * Sin(time * 2.3 + t.Phase));
            double lean = t.Lean + 0.12 * Sin(time * 1.6 + t.Phase);
            if (t.Whip != 0) lean += t.Whip * Exp(-Square((time - t.WhipTime) / 0.14));
            double angle = -PI / 2 + lean;
            double x = t.X - Cos(angle) * hidden, y = t.Y - Sin(angle) * hidden;
            int count = (int)Ceiling(t.Length * 2) + 1;
            for (int i = 0; i < count; i++)
            {
                double s = i * 0.5;
                u = s / t.Length;
                spine[i] = new Section
                {
                    X = x, Y = y, Nx = -Sin(angle), Ny = Cos(angle), U = u,
                    Width = u > 1 ? 0 : t.Width * Pow(1 - u, 0.75) + 0.45
                };
                angle += 0.5 * (wave * Sin(s / t.Wavelength * Tau - t.Frequency * time + t.Phase)
                    + t.Curl * hook * Smooth((u - 0.58) / 0.42));
                x += Cos(angle) * 0.5;
                y += Sin(angle) * 0.5;
            }
            return count;
        }

        private void DrawRow(bool back, uint[] palette)
        {
            foreach (var t in tendrils)
            {
                if ((t.Y < 0) != back) continue;
                int count = BuildSpine(t);
                if (count > 0) DrawTendril(t, count, palette);
            }
        }

        private static double Facing(in Section q) => -0.6 * q.Nx - 0.8 * q.Ny;

        private void DrawTendril(in Tendril t, int count, uint[] palette)
        {
            int root = -1;
            for (int i = 0; i < count; i++)
            {
                ref readonly var q = ref spine[i];
                if (q.Y > t.Y) continue;
                if (root < 0) root = i;
                if (q.Width == 0) continue;
                double side = Facing(q) >= 0 ? 1 : -1;
                for (double v = -q.Width; v <= q.Width; v += 0.5)
                {
                    double y = q.Y + q.Ny * v;
                    if (y > t.Y) continue;
                    double shade = v / q.Width * side;
                    painter.Dot(q.X + q.Nx * v, y, palette[shade > 0.55 ? 2 : shade > -0.45 ? 1 : 0]);
                }
            }
            if (root < 0) return;

            // Draw both rims after the body so a bend cannot paint over the highlights.
            double pulse = (time - t.Start) * 150, slow = (time - t.Start) * 55 % (t.Length * 1.8) - 4;
            for (int i = root; i < count; i++)
            {
                ref readonly var q = ref spine[i];
                if (q.Y > t.Y) continue;
                if (q.Width > 0)
                {
                    double f = Facing(q), lit = f >= 0 ? q.Width : -q.Width;
                    double dx = q.Nx * lit, dy = q.Ny * lit;
                    if (q.Y - dy <= t.Y) painter.Dot(q.X - dx, q.Y - dy, palette[3]);
                    if (q.Y + dy <= t.Y)
                        painter.Dot(q.X + dx, q.Y + dy, palette[Abs(f) > 0.8 && q.U > 0.15 ? 7 :
                            q.U > 0.85 || Abs(f) > 0.3 ? 6 : 5]);
                    if (q.U > 0.62 && q.U < 0.93 && i % 6 == 0)
                        painter.Dot(q.X + q.Nx * t.Curl * q.Width * 0.45, q.Y + q.Ny * t.Curl * q.Width * 0.45, palette[4]);
                }
                double distance = Min(Abs(i * 0.5 - pulse), Abs(i * 0.5 - slow) * 1.6);
                if (distance < 2.5) painter.Dot(q.X, q.Y, palette[distance < 1 ? 7 : 5]);
            }

            var tip = spine[count - 1];
            if (tip.Y <= t.Y)
            {
                painter.Dot(tip.X, tip.Y, White);
                painter.Glow(tip.X, tip.Y, 6, palette[6], 0.25);
            }
            for (int i = 0; i < count; i += 8)
                if (spine[i].Y < t.Y) painter.Glow(spine[i].X, spine[i].Y, 9, palette[4], 0.1);
            var point = spine[Min(count - 1, Max(0, Round(pulse * 2)))];
            if (pulse < t.Length && point.Y < t.Y) painter.Glow(point.X, point.Y, 10, palette[6], 0.45);
            var first = spine[root];
            if (first.Width == 0) return;
            double w = first.Width + 1.5;
            painter.Line(first.X - w, t.Y, first.X + w, t.Y, palette[5]);
            painter.Dot(first.X - w - 1, t.Y + 0.5, palette[3]);
            painter.Dot(first.X + w + 1, t.Y + 0.5, palette[3]);
        }
    }
}
