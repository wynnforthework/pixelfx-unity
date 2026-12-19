using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/dark-explosion.js and shadow/_lib.js. See NOTICE.txt.
    internal sealed partial class DarkExplosionEffect
    {
        // A wave starts on the first 120 Hz tick at or after its cue. Delayed rings become
        // visible as delay reaches zero, then start losing life on the following tick.
        private readonly struct Wave
        {
            internal readonly double From, To, Thickness;
            internal readonly bool Hot;
            private readonly int first;
            private readonly double[] stages;

            internal Wave(double cue, double delay, double life, double from, double to, double thickness, bool hot)
            {
                From = from;
                To = to;
                Thickness = thickness;
                Hot = hot;
                int birth = (int)Ceiling(cue * 120);
                first = birth - 1;
                for (; delay > 0; delay -= Step) first++;
                stages = new double[(int)Ceiling(life * 120) + 1];
                double left = life;
                for (int i = 0; i < stages.Length; i++, left -= Step)
                    stages[i] = first + i < birth ? 0 : Max(0, left / life);
            }

            internal double Phase(int tick) => tick >= first && tick - first < stages.Length
                ? stages[tick - first] : 0;

            internal double Distance(double q) => From + (To - From) * (1 - q * q * q);
        }

        private static readonly Wave[] Waves =
        {
            new Wave(Release, 0, 0.46, Radius, 104, 3.6, true),
            new Wave(Release, 0.02, 0.3, Radius * 0.8, 62, 1.6, true),
            new Wave(Release, 0.07, 0.62, Radius, 124, 1.2, false),
            new Wave(Pop, 0, 0.28, 2, 40, 2, true)
        };

        // The dust emitter samples the leading wave before the wave update.
        private static double FloorRadius(double t)
        {
            double q = Waves[0].Phase((int)Round(t * 120) - 1);
            return q > 0 ? FloorIntersection(Waves[0].Distance(q)) : 0;
        }

        private static double FloorIntersection(double r) => r > -CenterY ? Sqrt(r * r - CenterY * CenterY) : 0;

        private void DrawFloor(int frame, bool back)
        {
            double q = Waves[0].Phase(frame * 4);
            if (q <= 0) return;
            double r = FloorIntersection(Waves[0].Distance(q));
            if (r <= 0) return;
            double width = Max(1, 3 * q), fade = Min(1, q * 1.5);
            int samples = (int)Ceiling(r * Tau * 1.2);
            for (int i = 0; i < samples; i++)
            {
                double angle = (double)i / samples * Tau, s = Sin(angle);
                if ((s < 0) != back) continue;
                double c = Cos(angle);
                for (double offset = width; offset >= 0; offset -= 0.5)
                {
                    double u = offset / width;
                    uint ink = colors[u < 0.15 ? 6 : u < 0.4 ? 5 : u < 0.7 ? 4 : 3];
                    painter.Dot(c * (r - offset), 0.5 + s * (r - offset) * 0.16,
                        ink, fade * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
            if (back) return;
            painter.Glow(-r, -2, 16, colors[5], 0.4 * q);
            painter.Glow(r, -2, 16, colors[5], 0.4 * q);
        }

        private void ChargeRing(double radius, double q)
        {
            uint ink = colors[q > 0.7 ? 6 : 5];
            painter.Shade(-radius, CenterY - radius, radius, CenterY + radius, (radius, q, ink),
                static (x, y, s) =>
                {
                    double d2 = x * x + Square(y - CenterY);
                    return d2 >= Square(s.radius - 1) && d2 < s.radius * s.radius ? (s.ink, 0.2 + 0.7 * s.q) : default;
                });
        }

        private void DrawAirRings(int frame)
        {
            foreach (var wave in Waves)
            {
                double q = wave.Phase(frame * 4);
                if (q <= 0) continue;
                double r = wave.Distance(q), inside = Max(0, r - Max(1, wave.Thickness * q + 0.4));
                // Visit only the annulus and its four-pixel halo, clipped at the ground.
                double outer = wave.Hot ? r + 4 : r, inner = wave.Hot ? Max(0, Min(r - 4, inside)) : inside;
                for (int row = (int)Floor(-outer); row < Min(Ceiling(outer), 1 - CenterY); row++)
                {
                    double y = row + 0.5, dy2 = y * y;
                    if (dy2 >= outer * outer) continue;
                    int limit = (int)Ceiling(Sqrt(outer * outer - dy2));
                    int skip = dy2 < inner * inner ? (int)Floor(Sqrt(inner * inner - dy2)) : 0;
                    for (int col = -limit; col < limit; col++)
                    {
                        if (skip > 0 && col == -skip) col = skip;
                        double x = col + 0.5, d = Sqrt(x * x + dy2);
                        if (d >= inside && d < r && CenterY + y / d * r <= 0.5)
                        {
                            double v = (d - inside) / (r - inside);
                            uint ink = wave.Hot ? v > 0.6 ? White : colors[v > 0.3 ? 6 : 5] : colors[v > 0.5 ? 5 : 4];
                            painter.Dot(col, CenterY + row, ink, Min(1, q * 1.6));
                        }
                        if (wave.Hot && 0.4 * q > 0.004 && CenterY + y < 0.5 && Abs(d - r) < 4)
                            painter.Light(col, CenterY + row, colors[5], Square(1 - Abs(d - r) / 4) * (0.4 * q));
                    }
                }
            }
        }

        private void Halo(double inner, double outer, uint ink, double strength)
        {
            if (strength <= 0.004) return;
            int extent = (int)Ceiling(outer);
            for (int row = -extent; row < extent; row++)
            for (int col = -extent; col < extent; col++)
            {
                double d2 = Square(col + 0.5) + Square(row + 0.5);
                if (d2 >= outer * outer || d2 < inner * inner) continue;
                double k = 1 - (Sqrt(d2) - inner) / (outer - inner);
                painter.Light(col, CenterY + row, ink, k * k * strength);
            }
        }

        private void DrawLights(int frame)
        {
            Flash(Release, 100, colors[4], 1.25, 0.85);
            Flash(Release, 86, Mix(colors[6], White, 0.5), 1.3, 0.22);
            Flash(Pop, 56, White, 0.9, 0.18);
            Flash(Pop, 120, colors[5], 0.8, 0.5);

            void Flash(double start, double r, uint ink, double power, double life)
            {
                int steps = frame * 4 - (int)Ceiling(start * 120) + 1;
                if (steps <= 0 || steps >= life * 120) return;
                double left = life;
                for (int i = 0; i < steps; i++) left -= Step;
                double q = left / life;
                painter.Glow(0, CenterY, r * (0.55 + 0.45 * q), ink, power * q * q);
            }
        }
    }
}
