using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/snowflake-burst.js and ice/_lib.js. See NOTICE.txt.
    internal sealed partial class SnowflakeBurstEffect
    {
        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            if (!popped)
            {
                double k = time / Pop;
                DrawSnowflake(flakes[0], 1 + 3.2 * k * k, time * 20, k);
                painter.Glow(0, CenterY, 8 + 14 * k, colors[5], 0.3 + 0.4 * k);
            }
            else
            {
                DrawBurst(time - Pop);
                foreach (var f in flakes)
                {
                    if (f.Age >= f.Life) continue;
                    double r = Size(f);
                    if (f.Rest)
                    {
                        int length = Max(1, Round(r * 1.2 * ((f.Life - f.Age) / 0.6)));
                        for (int x = -length; x <= length; x++)
                            painter.Dot(f.X + x, -1, Abs(x) == length ? colors[5] : x == 0 ? White : colors[6]);
                        painter.Glow(f.X, -1, 3 + length, colors[4], 0.3);
                        continue;
                    }
                    double twinkle = f.Age > f.FirstTwinkle
                        ? Pow(Max(0, Sin((f.Age - f.FirstTwinkle) / f.Period * Tau)), 8) : 0;
                    DrawSnowflake(f, r, f.Rotation, Max(twinkle, 1 - Min(1, f.Age / 0.12)));
                    painter.Glow(f.X, f.Y, 6 + r * 1.4, colors[4], 0.12);
                    if (twinkle > 0.5)
                        ExplosionDrawing.Flare(painter, f.X, f.Y, (3 + r * 0.7) * twinkle, twinkle, colors[6], colors[5]);
                }
            }
            if (full) DrawParticles(painter);
            if (flashLife > 0) DrawLight(44, White, 0.8, flashLife / 0.1);
            if (blueLife > 0) DrawLight(72, colors[4], 0.5, blueLife / 0.6);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawLight(double radius, uint ink, double strength, double k) =>
            painter.Glow(0, CenterY, radius * (0.55 + 0.45 * k), ink, strength * k * k);

        private void DrawBurst(double age)
        {
            if (age < 0.4)
            {
                if (age < 0.07) painter.Circle(0, CenterY, 6 * (1 - age / 0.07) + 1, White);
                double flash = Max(0, 1 - age / 0.26);
                ExplosionDrawing.Flare(painter, 0, CenterY, 28 * Pow(flash, 1.5), flash, colors[6], colors[5]);
                double ease = 1 - Pow(1 - age / 0.4, 3), radius = 5 + 34 * ease;
                double inner = radius - Max(1, 2.4 * (1 - ease));
                uint ink = age < 0.08 ? White : age < 0.2 ? colors[6] : colors[5];
                painter.Shade(-radius, CenterY - radius, radius, CenterY + radius,
                    (low: inner * inner, high: radius * radius, ink, alpha: 1.15 - ease), static (x, y, s) =>
                    {
                        double d = x * x + (y - CenterY) * (y - CenterY);
                        return d >= s.low && d <= s.high ? (s.ink, s.alpha) : default;
                    });
                painter.GlowRing(0, CenterY, radius, 5, colors[5], 0.4 * (1 - ease));
            }
            double t = Min(1, age / 1.6);
            painter.Glow(0, CenterY, 46, colors[4], 0.3 * (1 - t * t * (3 - 2 * t)));
        }

        private void DrawSnowflake(in Flake f, double r, double rotation, double hot)
        {
            double x = f.X, y = f.Y;
            if (r < 1.2)
            {
                painter.Dot(x, y, White);
                return;
            }

            // Snap to ten-degree poses so the branches move in distinct pixel steps.
            rotation = Round(rotation / (PI / 18)) * (PI / 18);
            if (r < 2.6)
            {
                bool cross = (int)Floor((rotation % (PI / 3) + PI / 3) / (PI / 6)) % 2 != 0;
                uint tip = hot > 0.5 ? White : colors[5];
                for (int side = -1; side <= 1; side += 2)
                {
                    painter.Dot(x + side, cross ? y : y + side, tip);
                    painter.Dot(cross ? x : x - side, y + side, tip);
                }
                painter.Dot(x, y, White);
                painter.Glow(x, y, 4, colors[5], 0.2);
                return;
            }

            uint arm = hot > 0.5 ? White : colors[6], branch = hot > 0.5 ? colors[6] : colors[5];
            for (int i = 0; i < 6; i++)
            {
                double a = rotation + i * Tau / 6, dx = Cos(a) * r, dy = Sin(a) * r;
                painter.Line(x, y, x + dx, y + dy, arm);
                if (r >= 7)
                {
                    DrawBranch(x, y, a, r, f.First, branch);
                    if (f.Second.Length > 0) DrawBranch(x, y, a, r, f.Second, branch);
                    if (f.Fork && !f.Plate)
                        for (int side = -1; side <= 1; side += 2)
                            painter.Dot(x + dx + Cos(a + side * 0.9) * 1.2, y + dy + Sin(a + side * 0.9) * 1.2, branch);
                }
                else if (r >= 4) DrawBranch(x, y, a, r, (0.58, 0.36), branch);
                painter.Dot(x + dx, y + dy, White);
            }
            if (f.Plate && r >= 7)
            {
                double q = r * 0.34;
                for (int i = 0; i < 6; i++)
                {
                    double a = rotation + PI / 6 + i * Tau / 6, b = a + Tau / 6;
                    painter.Line(x + Cos(a) * q, y + Sin(a) * q, x + Cos(b) * q, y + Sin(b) * q, colors[5]);
                }
            }
            painter.Dot(x, y, White);
            painter.Glow(x, y, 3 + r * 1.2, colors[4], 0.14 + 0.35 * hot);
            if (hot > 0.3) painter.Glow(x, y, 2 + r * 0.5, White, 0.3 * hot);
        }

        private void DrawBranch(double x, double y, double a, double r, (double Position, double Length) branch, uint ink)
        {
            x += Cos(a) * r * branch.Position;
            y += Sin(a) * r * branch.Position;
            double length = Max(1, r * branch.Length);
            for (int side = -1; side <= 1; side += 2)
            {
                double angle = a + side * PI / 3;
                painter.Line(x, y, x + Cos(angle) * length, y + Sin(angle) * length, ink);
            }
        }
    }
}
