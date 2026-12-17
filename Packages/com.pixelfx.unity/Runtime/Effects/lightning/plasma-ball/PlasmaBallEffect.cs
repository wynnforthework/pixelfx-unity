using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/plasma-ball.js. Filaments, shell and core
    // adapted from Sprite Fusion energy, MIT, (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class PlasmaBallEffect
    {
        internal const int Width = 112, Height = 104, OriginX = 56, OriginY = 96;
        internal const float Duration = 3;
        internal const int DefaultTendrils = 9, MaxTendrils = 24;
        private const int Fps = 30, Frames = (int)Duration * Fps;
        private const double Tau = 2 * PI, CenterY = -55, Radius = 24;
        private static readonly uint[] Stand =
        {
            Hex(0x0d0b12), Hex(0x17131f), Hex(0x231d2d), Hex(0x342b43), Hex(0x4b3f60), Hex(0x6b5c87)
        };

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly int seed;
        private readonly bool full;
        private readonly (double Angle, double Reach, bool Front)[] tendrils;
        // At most round((24 - 4.5) / 2.2) = 9 segments. Reuse the path for each filament.
        private readonly (double X, double Y)[] path = new (double, double)[10];
        private readonly (double MidX, double MidY, double EndX, double EndY)[] fingers =
            new (double, double, double, double)[3];

        private PlasmaBallEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            seed = settings.seed;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            tendrils = new (double, double, bool)[settings.tendrils];
            full = timeline.Quality == PixelFxQuality.Full;
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline) =>
            new PlasmaBallEffect(timeline).Render;

        private void Render(byte[] pixels, PixelFxStage stage, double sample, double strength)
        {
            int frame = (int)Round(sample * Fps) % Frames;
            double angle = frame / (double)Frames * Tau;
            var phase = (Cos(angle), Sin(angle));
            var random = new PixelFxRandom(seed, 3, frame);
            double pulse = 0.85 + 0.15 * Sin(angle * 6) + 0.1 * random.Range(-0.5, 0.5);

            painter.Clear();
            painter.Glow(0, -6, 52, colors[3], 0.22 * pulse);
            DrawPedestal(pulse);
            TintGlass(pulse);

            // The far and near faces surround the electrode, all inside one prop.
            for (int i = 0; i < tendrils.Length; i++)
            {
                int stream = unchecked(seed + i * 7);
                double a = (i + 0.5) / tendrils.Length * Tau + 0.9 * LoopNoise(phase, 0.9, stream);
                double z = LoopNoise(phase, 0.7, stream + 3);
                double reach = Radius * (0.72 + 0.28 * Sqrt(1 - Min(1, z * z * 1.6)));
                tendrils[i] = (a, reach, z > -0.15);
                if (!tendrils[i].Front) DrawTendril(i, frame, phase);
            }

            double core = 3.6 + 0.5 * pulse;
            painter.Circle(0, CenterY, core + 1.3, colors[3]);
            painter.Circle(0, CenterY, core, colors[5]);
            painter.Circle(-0.6, CenterY - 0.6, core * 0.55, colors[6]);
            painter.Circle(-0.8, CenterY - 0.8, core * 0.25, White);
            painter.Glow(0, CenterY, 16, colors[5], 0.65 * pulse);
            for (int i = 0; i < tendrils.Length; i++)
                if (tendrils[i].Front) DrawTendril(i, frame, phase);

            DrawShell();
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        // Sample the upstream 2D value noise around a circle so seeking needs no history.
        private static double LoopNoise((double X, double Y) phase, double radius, int stream)
        {
            double x = phase.X * radius + 50, y = phase.Y * radius + 50;
            int ix = (int)Floor(x), iy = (int)Floor(y);
            double fx = x - ix, fy = y - iy;
            double u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
            double a = PixelFxRandom.At(ix, iy, stream), b = PixelFxRandom.At(ix + 1, iy, stream);
            double c = PixelFxRandom.At(ix, iy + 1, stream), d = PixelFxRandom.At(ix + 1, iy + 1, stream);
            double top = a + (b - a) * u, bottom = c + (d - c) * u;
            return (top + (bottom - top) * v) * 2 - 1;
        }

        private void DrawPedestal(double pulse)
        {
            // Upstream includes the row at y = 0.5 along the foot of the stand.
            painter.Shade(-18, -32, 18, 1, (rim: colors[4], pulse), static (x, y, state) =>
            {
                double half = y < -27 ? 7 : y < -2 ? 9 + (y + 27) / 25 * 6 : 16;
                if (Abs(x) > half) return default;
                double u = (x / half + 1) / 2;
                if (y < -30) return (u < 0.6 ? state.rim : Stand[5], 1);
                if (y < -27) return (Stand[u < 0.3 ? 5 : u < 0.75 ? 3 : 1], 1);
                if (y >= -2) return (Stand[y < -1 ? (u < 0.55 ? 4 : 2) : 1], 1);

                int band = u < 0.1 ? 2 : u < 0.2 ? 3 : u < 0.3 ? 5 : u < 0.42 ? 4 :
                    u < 0.6 ? 3 : u < 0.8 ? 2 : u < 0.92 ? 1 : 0;
                if (y < -24 && u < 0.5) return (Mix(Stand[band], state.rim, 0.3 * state.pulse), 1);
                return (Stand[y > -5 ? Max(0, band - 1) : band], 1);
            });
            painter.Dot(9, -9, colors[5]);
            painter.Glow(9, -9, 3, colors[5], 0.5);
        }

        private void TintGlass(double pulse)
        {
            painter.Shade(-Radius, CenterY - Radius, Radius, CenterY + Radius, this, static (x, y, ball) =>
            {
                double dy = y - CenterY, d2 = x * x + dy * dy;
                if (d2 < (Radius - 0.5) * (Radius - 0.5))
                {
                    double t = d2 / (Radius * Radius);
                    ball.painter.BlendPixel(x, y, ball.colors[d2 > (Radius - 4) * (Radius - 4) ? 1 : 0],
                        0.22 + 0.4 * t * t);
                }
                return default;
            });
            painter.Glow(0, CenterY, Radius + 14, colors[3], 0.32 * pulse);
            painter.GlowRing(0, CenterY, Radius - 1, 5, colors[3], 0.22 * pulse);
        }

        private void DrawTendril(int index, int frame, (double X, double Y) phase)
        {
            var (angle, reach, front) = tendrils[index];
            double cos = Cos(angle), sin = Sin(angle);
            double sx = cos * 4.5, sy = CenterY + sin * 4.5, ex = cos * reach, ey = CenterY + sin * reach;
            double dx = ex - sx, dy = ey - sy, length = Sqrt(dx * dx + dy * dy);
            double nx = -dy / length, ny = dx / length;
            int stream = unchecked(seed + index * 7);
            double w1 = LoopNoise(phase, 1.1, stream + 5), w2 = LoopNoise(phase, 1.3, stream + 6);
            var random = new PixelFxRandom(seed, 17, index, frame);
            int segments = Max(4, (int)Floor(length / 2.2 + 0.5));
            for (int j = 0; j <= segments; j++)
            {
                double u = j / (double)segments;
                double offset = 3.2 * w1 * Sin(PI * u) + 1.6 * w2 * Sin(Tau * u + index);
                if (j > 0 && j < segments) offset += random.Range(-0.7, 0.7);
                path[j] = (sx + dx * u + nx * offset, sy + dy * u + ny * offset);
            }

            // The brightness draw follows all three branches in the original random stream.
            var root = path[segments - 2];
            for (int k = 0; k < fingers.Length; k++)
            {
                double a = angle + (k - 1) * random.Range(0.25, 0.45), size = random.Range(2.5, 5);
                double jitterX = random.Range(-0.6, 0.6), jitterY = random.Range(-0.6, 0.6);
                if (!full) continue;
                double x = Cos(a) * size, y = Sin(a) * size;
                fingers[k] = (root.X + x * 0.5 + jitterX, root.Y + y * 0.5 + jitterY, root.X + x, root.Y + y);
            }
            bool hot = random.Range(0, 1) < 0.2;
            for (int j = 0; j < segments; j++)
            {
                var a = path[j];
                var b = path[j + 1];
                double u = j / (double)segments;
                if (front) painter.Line(a.X + 1, a.Y + 1, b.X + 1, b.Y + 1, colors[3]);
                uint ink = !front ? colors[3] : hot || u > 0.75 || u < 0.2 ? colors[6] : colors[5];
                painter.Line(a.X, a.Y, b.X, b.Y, ink);
                if (full && j % 3 == 0)
                    painter.Glow(a.X, a.Y, front ? 6 : 4, colors[4], front ? (hot ? 0.4 : 0.24) : 0.12);
            }
            if (full)
            {
                uint ink = front ? colors[6] : colors[2];
                foreach (var finger in fingers)
                {
                    painter.Line(root.X, root.Y, finger.MidX, finger.MidY, ink);
                    painter.Line(finger.MidX, finger.MidY, finger.EndX, finger.EndY, ink);
                }
            }

            if (!front)
            {
                painter.Glow(ex, ey, 6, colors[4], 0.25);
                return;
            }
            painter.Circle(ex, ey, 1.6, colors[6]);
            painter.Dot(ex, ey, White);
            painter.Glow(ex, ey, 9, colors[5], 0.55);
            if (reach > Radius * 0.93)
                for (int side = -1; side <= 1; side += 2)
                {
                    double a = angle + side * 0.09;
                    painter.Dot(Cos(a) * (Radius - 0.5), CenterY + Sin(a) * (Radius - 0.5), colors[6]);
                }
        }

        private void DrawShell()
        {
            const double outer = Radius + 1.6, rim = Radius + 0.6, arc = Radius - 1.6;
            painter.Shade(-outer, CenterY - outer, outer, CenterY + outer, colors, static (x, y, palette) =>
            {
                double dy = y - CenterY, d = Sqrt(x * x + dy * dy);
                if (d > outer || d < arc - 1.3) return default;
                if (d > rim) return (palette[1], 1);
                double angle = Atan2(dy, x);
                if (d >= rim - 1.1)
                    return (palette[angle > 2.2 && angle < 3.3 ? 5 : angle > 0.3 && angle < 1.3 ? 4 : 3], 1);
                double u = angle + Tau - 3.55;
                if (d > arc || u < 0 || u > 1) return default;
                return (u > 0.25 && u < 0.7 ? White : palette[6], 1);
            });
            for (double a = 0.35; a < 1.15; a += 0.045)
                painter.Dot(Cos(a) * (Radius - 2.6), CenterY + Sin(a) * (Radius - 2.6), colors[4], 0.85);
            painter.Dot(-Radius * 0.42, CenterY - Radius * 0.62, White);
        }
    }
}
