using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/arcane-orb.js and arcane/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class ArcaneOrbEffect : ArcaneEffect
    {
        internal const int Width = 136, Height = 112, OriginX = 68, OriginY = 104;
        internal const double Period = 2.4;
        private const int Radius = 17, RestY = -52;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new ArcaneOrbEffect(timeline).Render;

        private ArcaneOrbEffect(PixelFxTimeline timeline) : base(timeline, false)
        {
        }

        protected override void Draw(double seconds, PixelFxRenderPass pass)
        {
            double phase = seconds % Period / Period, y = RestY + Sin(phase * Tau) * 2;
            if (pass != PixelFxRenderPass.Front)
            {
                double lift = (y - RestY) / 2;
                painter.Glow(0, -1, 36, colors[4], 0.26 - 0.04 * lift);
                for (int x = -20; x <= 20; x++)
                {
                    double u = Abs(x + 0.5) / 20;
                    painter.Dot(x, 0, u < 0.3 ? colors[6] : colors[5], (1.1 - u) * (0.9 - 0.15 * lift));
                }
                painter.Glow(0, y, 60, colors[4], 0.36);
                Orbits(phase, y, false);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Glass(phase, y);
            Orbits(phase, y, true);
            ExplosionDrawing.Sparkle(painter, -Radius * 0.42, y - Radius * 0.5,
                1.5 + Max(0, Sin(phase * Tau * 2)) * 2, colors[6], colors[5], 0.3);
        }

        private void Orbits(double phase, double y, bool near)
        {
            Orbit(phase, y, near, 31, 0.24, 0.36 + 0.12 * Sin(phase * Tau), 3, 2);
            Orbit(phase, y, near, 27, 0.3, -0.55 + 0.12 * Sin(phase * Tau + 1), 2, -3);
            if (!full) return;
            for (int i = 0; i < 8; i++)
            {
                int direction = i % 2 == 1 ? 1 : -1;
                double angle = (i * 2.4 + seed) % Tau + phase * Tau * direction * (1 + i % 3);
                double radius = Radius + 5 + i * 0.37 % 1 * 12, tilt = (i * 0.71 % 1 - 0.5) * 1.4;
                double dx = Cos(angle) * radius, z = Sin(angle);
                if ((z > 0) != near) continue;
                double px = dx * Cos(tilt), py = y + dx * Sin(tilt) + z * radius * 0.28;
                painter.Dot(px, py, near ? White : colors[5]);
                painter.Dot(px - direction, py, near ? colors[6] : colors[4], near ? 1 : 0.6);
                if (!near) continue;
                painter.Dot(px - 2 * direction, py, colors[4], 0.6);
                painter.Glow(px, py, 5, colors[6], 0.35);
            }
            if (!near) return;
            int key = unchecked(seed * 3 + 1);
            for (int i = 0; i < 10; i++)
            {
                var timing = new PixelFxRandom(key, i, 911);
                double age = CycleAge(phase * Period, Period, ref timing), life = timing.Range(0.6, 1);
                if (age >= life) continue;
                var random = new PixelFxRandom(key, i);
                double angle = random.Range(0, Tau), q = age / life, d = Radius + 1 + q * random.Range(8, 18);
                Mote(Cos(angle) * d, y + Sin(angle) * d - q * 10, Cos(angle) * 25, Sin(angle) * 25 - 12,
                    colors[random.Range(0, 1) < 0.5 ? 6 : 5], 0.6, 1 - q, 0.3);
            }
        }

        private void Orbit(double phase, double y, bool near, double radius, double tilt, double rotation, int beads, int turns)
        {
            double cr = Cos(rotation), sr = Sin(rotation);
            (double x, double y) Project(double angle)
            {
                double dx = Cos(angle) * radius, dy = Sin(angle) * radius * tilt;
                return (dx * cr - dy * sr, y + dx * sr + dy * cr);
            }

            int n = (int)Ceiling(radius * Tau * 1.5);
            for (int i = 0; i < n; i++)
            {
                double angle = (double)i / n * Tau;
                if ((Sin(angle) > 0) != near) continue;
                var pos = Project(angle);
                painter.Dot(pos.x, pos.y, near ? colors[5] : colors[4], near ? 0.7 : 0.4);
            }
            for (int b = 0; b < beads; b++)
            for (int k = 0; k < 7; k++)
            {
                double angle = phase * Tau * turns + b * Tau / beads - Sign(turns) * k * 0.07;
                if ((Sin(angle) > 0) != near) continue;
                var pos = Project(angle);
                painter.Dot(pos.x, pos.y, k == 0 ? White : k < 3 ? colors[6] : colors[5], k < 4 ? 1 : 1 - (k - 3) / 4.0);
                if (k == 0) painter.Glow(pos.x, pos.y, near ? 7 : 5, colors[6], near ? 0.5 : 0.25);
            }
        }

        private void Glass(double phase, double y)
        {
            // The glass uses continuous source-over opacity, including over the rear orbit.
            for (int py = (int)Floor(y - Radius); py <= y + Radius; py++)
            for (int px = -Radius; px < Radius; px++)
            {
                double dx = px + 0.5, dy = py + 0.5 - y;
                double d = Sqrt(dx * dx + dy * dy) / Radius;
                if (d <= 1) painter.BlendPixel(px, py, colors[d > 0.82 ? 2 : 1], 0.32 + 0.5 * d * d);
            }
            for (int arm = 0; arm < 4; arm++)
            for (double u = 0.08; u <= 0.85; u += 0.012)
            {
                double start = arm < 2 ? arm * PI : (arm * 2 - 3) * PI / 2;
                double a = phase * Tau * 2 + start + u * 3.4, r = u * Radius * 0.92;
                double fade = u < 0.6 ? 1 : 1 - (u - 0.6) / 0.25;
                if (arm >= 2)
                {
                    painter.Dot(Cos(a) * r, y + Sin(a) * r, colors[4], fade * 0.8);
                    continue;
                }
                painter.Dot(Cos(a - 0.16) * r, y + Sin(a - 0.16) * r, u < 0.4 ? colors[6] : colors[5], fade);
                painter.Dot(Cos(a) * r, y + Sin(a) * r, u < 0.3 ? White : u < 0.55 ? colors[6] : colors[5], fade);
            }
            double pulse = 0.85 + 0.15 * Sin(phase * Tau * 3);
            painter.Circle(0, y, 3.6 * pulse + 1, colors[5]);
            painter.Circle(0, y, 2.8 * pulse, colors[6]);
            painter.Circle(0, y, 1.7 * pulse, White);
            Ring(0, y, Radius + 0.4, 1, colors[5], 1);
            Ring(0, y, Radius + 1.3, 1, colors[2], 0.8);
            for (double a = 3.5; a < 4.7; a += 0.03)
                painter.Dot(Cos(a) * (Radius - 2.4), y + Sin(a) * (Radius - 2.4), a > 3.85 && a < 4.35 ? White : colors[6]);
            painter.Circle(-Radius * 0.42, y - Radius * 0.5, 1.3, White);
            painter.Dot(Radius * 0.52, y + Radius * 0.55, colors[6]);
            painter.Glow(0, y, 20, colors[6], 0.26 * pulse);
            painter.GlowRing(0, y, Radius, 6, colors[5], 0.25);
        }
    }
}
