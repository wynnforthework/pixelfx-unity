using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 ice/icicle-fall.js and core/sim.js. See NOTICE.txt.
    internal sealed partial class IcicleFallEffect
    {
        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor();
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawRime();
                if (landed) DrawImpact();
                else DrawIcicle();
                DrawPanes();
                if (full)
                {
                    DrawFragments();
                    DrawParticles(painter, false);
                }
                foreach (var light in lights)
                {
                    double f = light.Life / light.Duration;
                    painter.Glow(light.X, light.Y, light.Radius * (0.55 + 0.45 * f), light.Ink, light.Power * f * f);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFloor()
        {
            if (time > Tremble && time < Impact + 0.05)
            {
                double k = time < Free ? Clamp((time - Tremble) / (Free - Tremble)) * 0.35
                    : 0.35 + 0.65 * Clamp((time - Free) / (Impact - Free));
                double radius = 3 + 7 * k;
                for (int x = (int)Floor(-radius); x <= radius; x++)
                {
                    double u = x / radius, f = 1 - u * u;
                    painter.BlendPixel(x + 0.5, 0, colors[0], 0.7 * k * f);
                    if (Abs(x) < radius * 0.7) painter.BlendPixel(x + 0.5, 1, colors[0], 0.45 * k * f);
                }
            }
            if (!landed) return;
            double spread = 1 - Pow(1 - Clamp((time - Impact) / 0.25), 3);
            double fade = 1 - Smooth(Impact + 0.8, Impact + 1.5, time);
            for (int x = -26; x <= 26; x++)
            {
                double d = Abs(x + 0.5) / 26, alpha = fade * Clamp((spread * 1.15 - d) / 0.15);
                if (alpha <= 0) continue;
                double h = PixelFxRandom.At(x, 23);
                painter.Dot(x, 0, h < 0.35 || d > spread - 0.12 ? White : colors[6], alpha);
                if (h < 0.4)
                {
                    int rise = Round((1 + PixelFxRandom.At(x, 3) * 2.5) * (1 - d));
                    for (int j = 1; j <= rise; j++)
                        painter.Dot(x + (j > 1 ? Sign(x) : 0), -j, j > 1 ? White : colors[5], alpha);
                }
                int depth = Round((2 + PixelFxRandom.At(x, 7) * 3) * (1 - d * 0.6));
                for (int j = 1; j <= depth; j++)
                    painter.Dot(x, j, colors[j < 2 ? 5 : 4], alpha * (1.1 - j / 6.0));
            }
            DrawRing(false);
        }

        private void DrawRing(bool front)
        {
            double k = Clamp((time - Impact) / 0.35);
            if (k >= 1) return;
            double r = 6 + 34 * (1 - Pow(1 - k, 3)), width = Max(1, 4 * (1 - k));
            int count = (int)Ceiling(r * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, sa = Sin(angle);
                if ((sa >= 0) != front) continue;
                double ca = Cos(angle);
                for (double offset = width; offset >= 0; offset -= 0.5)
                {
                    double u = offset / width;
                    uint ink = u < 0.15 ? (front && k < 0.15 ? White : colors[6]) : colors[u < 0.4 ? 5 : u < 0.7 ? 4 : 3];
                    painter.Dot(ca * (r - offset), 0.5 + sa * (r - offset) * 0.18, ink, (1.1 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void DrawImpact()
        {
            DrawRing(true);
            double age = time - Impact;
            if (age >= 0.22) return;
            double u = Min(1, age / 0.05) - 1;
            double scale = 1 + 2.70158 * u * u * u + 1.70158 * u * u;
            ExplosionDrawing.Sparkle(painter, 0.5, -3, 10 * scale * (1 - age / 0.22), colors[6], colors[4], 0.7);
        }

        private void DrawRime()
        {
            double alpha = 1 - Smooth(2.6 - 0.7, 2.6 - 0.2, time);
            for (int x = -18; x <= 18; x++)
            {
                var r = rime[x + 18];
                for (int j = 0; j <= r.Height; j++)
                    painter.Dot(x, Root - 1 - j, j == r.Height ? White : colors[j == r.Height - 1 ? 6 : j == 0 ? 3 : 5], alpha);
                for (int j = 0; j < r.Stub; j++)
                    painter.Dot(x, Root + j, j == r.Stub - 1 ? White : colors[j == 0 ? 5 : 4], alpha);
                if (r.Stub > 4) painter.Dot(x + 1, Root, colors[3], alpha);
            }
            if (snapped)
            {
                for (int x = 1 - HalfWidth; x < HalfWidth; x++)
                {
                    int length = 1 + Round(PixelFxRandom.At(x, 77) * 2.5);
                    for (int j = 0; j < length; j++)
                        painter.Dot(x, Root + j, j == length - 1 ? (time < Snap + 0.15 ? White : colors[6]) : colors[x < 0 ? 5 : 3], alpha);
                }
            }
            painter.Glow(0, Root, 18, colors[4], 0.3 * alpha);
        }

        private void DrawIcicle()
        {
            double top = Top, center = 0.5;
            if (time > Tremble && time < Snap && (int)Floor(time * 36) % 2 == 1)
                center += Round((time - Tremble) / (Snap - Tremble) * 1.4 + 0.4);
            if (time >= Free)
            {
                double length = Min(30, Gravity * (time - Free) * 0.07);
                DrawStreak(-3, top, length * 0.7);
                DrawStreak(0.5, top, length);
                DrawStreak(4, top, length * 0.6);
            }

            double glint = (time - 0.04) / 0.3;
            bool flash = time >= Impact - 0.025 || (snapped && time < Snap + 0.03);
            painter.Shade(center - HalfWidth - 4, top - 1, center + HalfWidth + 4, top + Length + 1,
                (center, top, glint, flash, colors), static (px, py, s) =>
                {
                    double u = (py - s.top) / Length;
                    if (u < 0 || u > 1) return default;
                    double offset = px - (s.center + 0.7 * Sin(u * 6 + 1)), ripple = Sin(u * 13 + 0.5);
                    double half = HalfWidth * Pow(1 - u, 0.75) * (1 + 0.14 * ripple) * (u < 0.08 ? 1.15 : 1) + 0.3;
                    if (Abs(offset) > half + 1) return default;
                    if (Abs(offset) > half) return (s.colors[1], 1);
                    double q = offset / half;
                    if (s.flash || u > 0.88 || (s.glint >= 0 && s.glint <= 1 && q < 0.25 && Abs(u - s.glint) < 0.06))
                        return (White, 1);
                    int tone = q < -0.72 ? 6 : q < -0.2 ? (ripple > 0.7 ? 7 : 5) : q < 0.18 ? (u < 0.72 ? 7 : 6)
                        : q > 0.8 ? 2 : Abs(q - 0.45) < 0.1 && u > 0.15 && u < 0.6 ? 5 : q < 0.6 ? 4 : 3;
                    return (s.colors[tone], 1);
                });
            if (snapped && time < Snap + 0.12) painter.Line(-HalfWidth - 1, Root + 1, HalfWidth + 1, Root + 1, White);
            painter.Glow(0.5, top + Length * 0.5, 20, colors[4], 0.28);
            if (time < Drip)
            {
                double progress = time / Drip;
                painter.Dot(0.5, Root + Length + 1, colors[6], progress);
                if (progress > 0.6) painter.Dot(0.5, Root + Length + 2, White);
            }
        }

        private void DrawStreak(double x, double top, double length)
        {
            if (length > 2)
                painter.Line(x, top - length, x, top + 3, colors, static (u, palette) => (palette[u > 0.75 ? 6 : u > 0.4 ? 4 : 3], 1));
        }

        private void DrawFragments()
        {
            foreach (var b in fragments)
            {
                double alpha = Min(1, b.Life / 0.4), ca = Cos(b.Turn), sa = Sin(b.Turn);
                if (b.Drop)
                {
                    painter.Dot(b.X, b.Y, b.Ink, alpha);
                    painter.Dot(b.X, b.Y - 1, b.Ink, alpha * 0.5);
                    continue;
                }
                if (!b.Chunk)
                {
                    double half = b.Size / 2;
                    for (double d = -half; d <= half; d += 0.5)
                        painter.Dot(b.X + ca * d, b.Y + sa * d, d > half - 0.6 ? White : b.Ink, alpha);
                    continue;
                }
                int x = Round(b.X), y = Round(b.Y), radius = (int)Ceiling(b.Size) + 1;
                for (int py = -radius; py <= radius; py++)
                for (int px = -radius; px <= radius; px++)
                {
                    double u = (px + 0.5) * ca + (py + 0.5) * sa, v = -(px + 0.5) * sa + (py + 0.5) * ca;
                    double d = Abs(u) / b.Size + Abs(v) / (b.Size * 0.62);
                    if (d > 1.3) continue;
                    painter.Dot(x + px, y + py, colors[d > 1 ? 1 : v < 0 ? (u < 0 ? 7 : 6) : u < 0 ? 4 : 3], alpha);
                }
            }
        }
    }
}
