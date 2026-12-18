using static System.Math;

namespace PixelFx
{
    // Patch PixelFX 5294518 melee/_lib.js. Crescent and trace adapted from
    // Sprite Fusion slash, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class MeleeSlash
    {
        internal readonly double X, Y, Span, Start, Sweep;
        internal readonly (double X, double Y) Tip;
        internal readonly double TipAngle;
        private readonly double radius, squash, lift, cosine, sine, first, direction, width, hold, trail;
        private readonly double halfX, halfY;
        private readonly bool lens;
        internal double Radius => radius;

        internal MeleeSlash(double x, double y, double radius, double squash, double rotation,
            double first, int direction, double span, double width, double start,
            double sweep, double hold, double trail, double lift = 0, bool lens = false, double tipStep = 0.01)
        {
            X = x;
            Y = y;
            this.radius = radius;
            this.squash = squash;
            this.lift = lift;
            this.lens = lens;
            cosine = Cos(rotation);
            sine = Sin(rotation);
            this.first = first;
            this.direction = direction;
            Span = span;
            this.width = width;
            Start = start;
            Sweep = sweep;
            this.hold = hold;
            this.trail = trail;

            double a = radius + 2, b = a * squash + lift * (width + 2);
            halfX = Length(a * cosine, b * sine) + 1;
            halfY = Length(a * sine, b * cosine) + 1;
            Tip = Edge(span);
            var next = Edge(span + tipStep);
            TipAngle = Atan2(next.Y - Tip.Y, next.X - Tip.X);
        }

        // Place a circular stroke so that its tangent at the crossing has the requested angle.
        internal static MeleeSlash Through(double x, double y, double tangent, int direction,
            double radius, double span, double width, double start, double sweep, double hold, double trail,
            double at = 0.55, bool lens = false)
        {
            double normal = tangent - direction * PI / 2;
            return new MeleeSlash(x - Cos(normal) * radius, y - Sin(normal) * radius, radius, 1, 0,
                normal - direction * span * at, direction, span, width, start, sweep, hold, trail, lens: lens);
        }

        private static double Length(double x, double y) => Sqrt(x * x + y * y);

        internal (double X, double Y) Project(double u, double r, double rise)
        {
            double angle = first + direction * u;
            double x = Cos(angle) * r, y = Sin(angle) * r * squash - rise;
            return (X + x * cosine - y * sine, Y + x * sine + y * cosine);
        }

        internal (double X, double Y) Rim(double u) => Project(u, radius, 0);

        // The moving glint follows a smaller rim. Only the body of the blade
        // rises towards the centre of a conical swing.
        private (double X, double Y) Edge(double u) => Project(u, radius - width * 0.3, 0);

        // Split the blade, glow and dotted trail on the same tilted swing plane.
        internal bool IsBack(double u) => Sin(first + direction * u) < 0;

        internal double Head(double elapsed) =>
            elapsed >= Sweep ? Span : Span * (1 - Pow(2, -10 * (elapsed / Sweep)));

        internal (double X, double Y) MovingTip(double elapsed) => Edge(Head(elapsed));

        // Invert the tilted projection at a pixel centre. The inner edge of the
        // finishing cut rises by lift * (radius - r), so r solves a quadratic.
        internal (double Radius, double U) Unproject(double x, double y) => Unproject(x, y, radius);

        // The closure ring in Spin Slash expands on the same plane with a moving rim.
        internal (double Radius, double U) Unproject(double x, double y, double rimRadius)
        {
            double dx = x - X, dy = y - Y;
            double lx = dx * cosine + dy * sine, ly = -dx * sine + dy * cosine;
            double r;
            if (lift == 0)
            {
                ly /= squash;
                r = Length(lx, ly);
            }
            else
            {
                double m = ly + lift * rimRadius, a = squash * squash - lift * lift;
                double b = 2 * m * lift, c = lx * lx * squash * squash + m * m;
                r = (-b + Sqrt(b * b + 4 * a * c)) / (2 * a);
                ly = (m - lift * r) / squash;
            }
            double u = direction * (Atan2(ly, lx) - first) % (2 * PI);
            return (r, u < 0 ? u + 2 * PI : u);
        }

        internal void Draw(PixelPainter painter, uint[] colors, double time, double heat = 0, bool? back = null)
        {
            var (tail, fade) = DrawCrescent(painter, colors, time, heat, back);
            if (tail <= 0.02 || fade <= 0) return;
            for (double u = 0; u <= Span * tail; u += 0.6 / Max(4, radius - 0.5))
            {
                if (back.HasValue && IsBack(u) != back.Value) continue;
                var p = Project(u, radius - 0.5, lift * 0.5);
                painter.Dot(p.X, p.Y, colors[2], fade * (0.4 + 0.6 * u / Span));
            }
        }

        // The crescent and the dotted path share timing, but the path's sampling
        // and palette index differ between melee/_lib.js and sword-slash.js.
        internal (double Tail, double Fade) DrawCrescent(PixelPainter painter, uint[] colors, double time,
            double heat = 0, bool? back = null, double minSpan = 0.01)
        {
            double elapsed = time - Start, life = Sweep + hold + trail;
            if (elapsed < 0 || elapsed >= life + 0.2) return default;
            double t = Clamp((elapsed - (Sweep + hold)) / (life - (Sweep + hold)), 0, 1);
            double tail = t * t * (3 - 2 * t), age = Min(1, elapsed / life);
            double from = Span * tail, to = Head(elapsed), w = width * (1 - tail * 0.55);
            if (to - from > minSpan)
            {
                painter.Shade(X - halfX, Y - halfY, X + halfX, Y + halfY,
                    (slash: this, from, to, age, w, colors, heat, back), static (x, y, s) =>
                    {
                        var (r, u) = s.slash.Unproject(x, y);
                        double depth = s.slash.radius - r;
                        if (u < s.from || u > s.to || depth < 0 || depth > s.w) return default;
                        if (s.back.HasValue && s.slash.IsBack(u) != s.back.Value) return default;
                        double v = (u - s.from) / (s.to - s.from);
                        double thickness = s.w * (s.slash.lens
                            ? Pow(Sin(PI * v), 0.75)
                            : Pow(Sin(PI * Pow(v, 2.2)), 0.6));
                        if (thickness < 0.35 || depth > thickness) return default;
                        double q = depth / thickness;
                        int last = s.colors.Length - 1;
                        int shade = (q < 0.22 && s.age < 0.5) || q < s.heat * 0.7 ? 0 :
                            (int)Floor(q * last * 0.75 + s.age * 2.4 - v * 0.8 + 0.4 - s.heat * 3 + 0.5);
                        return (s.colors[last - Clamp(shade, 0, last)], Min(1, v / (s.slash.lens ? 0.1 : 0.4)));
                    });
                double r = radius - w * 0.4;
                for (double u = from; u <= to; u += 0.3)
                {
                    double glow = (0.22 + heat * 0.3) * (1 - age) * ((u - from) / (to - from));
                    if (glow <= 0.004 || (back.HasValue && IsBack(u) != back.Value)) continue;
                    var p = Project(u, r, lift * (radius - r));
                    painter.Glow(p.X, p.Y, 5 + w, colors[colors.Length - 3], glow);
                }
            }

            double fade = 0.7 * (1 - Clamp((elapsed - Sweep - hold) / (trail + 0.2), 0, 1));
            return (tail, fade);
        }

        internal static void DrawSliver(PixelPainter painter, double x, double y, double angle,
            double radius, double arc, uint ink, double alpha)
        {
            int steps = (int)Ceiling(radius * arc * 2.2);
            for (int j = 0; j <= steps; j++)
            {
                double u = (double)j / steps - 0.5, a = angle + u * arc;
                double halfWidth = 0.7 * (1 - Abs(u) * 2);
                for (double offset = -halfWidth; offset <= halfWidth + 0.01; offset += 0.5)
                    painter.Dot(x + Cos(a) * (radius + offset), y + Sin(a) * (radius + offset), ink, alpha);
            }
        }
    }
}
