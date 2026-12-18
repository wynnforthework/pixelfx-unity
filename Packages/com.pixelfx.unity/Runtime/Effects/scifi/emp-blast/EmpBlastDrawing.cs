using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 scifi/emp-blast.js and core/sim.js band. See NOTICE.txt.
    internal sealed partial class EmpBlastEffect
    {
        private readonly int[] shifts = new int[OriginY + 1];

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            bool visible = popped && !broken && !(time > Strobe &&
                PixelFxRandom.At(effectSeed, Frame) < 0.2 + 0.5 * ((time - Strobe) / (Break - Strobe)));
            double radius = visible ? Radius : 0;
            if (visible && full) PrepareTears(radius);

            // Only the y=0 strip of the floor rim and smoke sit behind the actor.
            // In Combined both passes share the color and light buffers until composition.
            if (pass != PixelFxRenderPass.Front)
            {
                if (visible) DrawFloor(radius, false);
                if (full) DrawParticles(painter, true, haze: colors[5]);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (!popped) DrawCharge();
                if (visible)
                {
                    DrawGlass(radius);
                    DrawFloor(radius, true);
                    if (full) DrawBlocks(radius);
                }
                if (popped) DrawPulse(time - Pop);
                if (full)
                {
                    DrawDebris();
                    DrawParticles(painter, false);
                }
                if (pulseLife > 0) Light(-20, 72, colors[4], 0.9, pulseLife / 0.5);
                if (flashLife > 0) Light(-7, 30, White, 0.9, flashLife / 0.12);
                if (breakLife > 0) Light(-Radius * 0.4, Radius * 1.3, colors[5], 0.8, breakLife / 0.3);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void Light(double y, double radius, uint ink, double strength, double k) =>
            painter.Glow(0, y, radius * (0.55 + 0.45 * k), ink, strength * k * k);

        private void DrawCharge()
        {
            double k = time / Pop, r = 1 + 3.2 * k * k;
            bool tick = Sin(Tau * (2 * time + 10 * time * time)) > 0;
            painter.Circle(0, -7, r + 1, colors[4]);
            painter.Circle(0, -7, r, tick ? White : colors[6]);
            if (full)
            {
                var rng = new PixelFxRandom(unchecked(effectSeed * 97 + Frame));
                for (int i = 0; i < 1 + (int)(k * 3); i++)
                {
                    double a = rng.Range(0, Tau), length = r + 2 + rng.Range(2, 6) * k;
                    chargeArc.Build(ref rng, Cos(a) * r, -7 + Sin(a) * r, Cos(a) * length, -7 + Sin(a) * length, 0.4);
                    chargeArc.Draw(painter, colors[2], colors[5], colors[4], 0.7, 0.5);
                }
            }
            painter.Glow(0, -7, 8 + 16 * k, colors[4], 0.4 + 0.5 * k * (tick ? 1 : 0.6));
        }

        private void PrepareTears(double radius)
        {
            System.Array.Clear(shifts, 0, shifts.Length);
            int slot = Frame;
            for (int i = 0; i < (time > Strobe ? 6 : 2); i++)
            {
                int row = (int)Ceiling(PixelFxRandom.At(effectSeed, slot, i) * radius);
                int sign = PixelFxRandom.At(effectSeed, slot, i, 1) < 0.5 ? -1 : 1;
                shifts[row] = sign * (2 + (int)(PixelFxRandom.At(effectSeed, slot, i, 2) * 4));
            }
        }

        private void DrawFloor(double r, bool near)
        {
            double height = r * 0.16;
            int extent = (int)Ceiling(r), last = near ? (int)Ceiling(height) : 0;
            for (int y = near ? 1 : 0; y <= last; y++)
            {
                int shift = y == 0 ? shifts[0] : 0;
                double dy = (y + 0.5) / height;
                for (int x = -extent; x <= extent; x++)
                {
                    double dx = (x - shift + 0.5) / r;
                    double e = Sqrt(dx * dx + dy * dy);
                    if (e >= 0.92 && e <= 1) painter.Dot(x, y, e > 0.97 ? colors[6] : colors[4]);
                }
            }
        }

        private void DrawGlass(double r)
        {
            int extent = (int)Ceiling(r);
            double roll = (time - Pop) * 40;
            for (int y = -extent; y < 0; y++)
            {
                int shift = shifts[-y];
                bool line = ((y - roll) % 4 + 4) % 4 < 1;
                bool band = ((y - roll * 0.5) % 22 + 22) % 22 < 4;
                uint ink = line ? (band ? colors[6] : colors[5]) : (band ? colors[4] : colors[3]);
                double dy = y + 0.5;
                for (int x = -extent; x <= extent; x++)
                {
                    int sx = x - shift;
                    double dx = sx + 0.5, d = Sqrt(dx * dx + dy * dy) / r;
                    if (d > 1)
                    {
                        if (d < 1 + 1.4 / r && ((x + y) & 1) == 0) painter.Dot(x, y, fringe);
                    }
                    else if (d > 0.965) painter.Dot(x, y, shift != 0 || (-y > r * 0.55 && sx < 0) ? White : colors[6]);
                    else if (d > 0.93) painter.Dot(x, y, colors[4]);
                    else if (shift != 0) painter.Dot(x, y, Abs(sx) > r * 0.8 ? fringe : (x & 1) != 0 ? colors[6] : colors[5]);
                    else
                    {
                        double rim = Pow(d, 6);
                        painter.BlendPixel(x, y, ink, 0.06 + 0.42 * rim + (line ? 0.14 + 0.24 * rim : 0) + (band ? 0.16 : 0));
                    }
                }
                if (shift != 0) painter.GlowLine(-r, y, r, y, 4, colors[5], 0.3);
            }
            for (double a = 0.15; a < PI - 0.1; a += 0.35)
                painter.Glow(Cos(a) * r, -Sin(a) * r, 8, colors[4], 0.12);
        }

        private void DrawBlocks(double r)
        {
            int slot = Frame;
            for (int i = 0; i < 3; i++)
            {
                double k = PixelFxRandom.At(effectSeed, slot, i, 7);
                if (k > 0.5) continue;
                double a = PixelFxRandom.At(effectSeed, slot, i, 8) * PI;
                double d = PixelFxRandom.At(effectSeed, slot, i, 9) * r * 0.85;
                Block(Round(Cos(a) * d), Round(-Sin(a) * d), 2 + (int)(k * 8), 1 + (int)(k * 4), k < 0.2 ? White : colors[5]);
            }
        }

        private void Block(int x, int y, int width, int height, uint ink)
        {
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++) painter.Dot(x + i, y + j, ink);
        }

        private void DrawPulse(double age)
        {
            if (age < 0.06)
            {
                painter.Circle(0, -7, 12 * (1 - age / 0.06) + 3, colors[6]);
                painter.Circle(0, -7, 9 * (1 - age / 0.06) + 1, White);
            }
            if (age < 0.4) DrawRing(age / 0.4);
            if (age < 0.16) ExplosionDrawing.Sparkle(painter, 0, -7, 10 * (1 - age / 0.16), colors[6], colors[5], 0.6);
            if (full && age < 0.26)
                foreach (var arc in star) arc.Draw(painter, colors[3], colors[6], colors[5], 1 - age / 0.3, 1.3);
        }

        private void DrawRing(double k)
        {
            double r = 6 + (maxRadius + 14) * (1 - Pow(1 - k, 3)), thickness = Max(1, 3 * (1 - k));
            int count = (int)Ceiling(r * Tau * 1.2);
            for (int i = 0; i < count; i++)
            {
                double angle = i / (double)count * Tau, x = Cos(angle), y = Sin(angle);
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness;
                    uint ink = u < 0.15 ? White : u < 0.4 ? colors[6] : u < 0.7 ? colors[5] : colors[3];
                    painter.Dot(x * (r - offset), y * (r - offset) * 0.16, ink, (1.2 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void DrawDebris()
        {
            for (int i = 0; i < arcCount; i++)
            {
                var arc = arcs[i];
                arc.Path.Draw(painter, colors[2], colors[5], colors[4], 1 - (time - arc.Start) / (arc.Life + 0.03), 0.8);
            }
            if (!broken) return;
            foreach (var d in fragments)
            {
                if (d.Life <= 0 || (d.Life < 0.6 && Sin(time * 40 + d.Phase) < -0.3)) continue;
                Block(Round(d.X), Round(d.Y), d.Size, d.Size, d.Life > 0.5 ? d.Color : colors[3]);
            }
        }
    }
}
