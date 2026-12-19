using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/frog.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FrogEffect : CritterEffect
    {
        internal const int Width = 112, Height = 88, OriginX = 56, OriginY = 80;
        internal const double Period = 2.6;
        private const double Crouch = 0.95, Up = 1.2, Land = 1.62, Snap = 1.4, Return = 1.95;
        private const double Hop = 1000 * ((Land - Up) * (Land - Up)) / 8;
        private readonly CritterSwarm swarm;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FrogEffect(timeline).Render;

        private FrogEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            if (full) swarm = new CritterSwarm();
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            double angle, squash, leg = 0, y = 0;
            bool air = t >= Up && t < Land;
            if (t >= Crouch && t < Up)
            {
                double ease = (1 - Cos(PI * ((t - Crouch) / (Up - Crouch)))) / 2;
                squash = -0.18 * ease;
                angle = -0.12 * ease;
            }
            else if (air)
            {
                double q = (t - Up) / (Land - Up);
                y = -Hop * 4 * q * (1 - q);
                angle = Lerp(0.42, -0.25, q);
                squash = Lerp(0.18, 0.02, Min(1, q * 2));
                leg = q < 0.75 ? 1 : 1 - (q - 0.75) / 0.25;
            }
            else
            {
                double age = Wrap(t - Land, Period);
                squash = -0.24 * Exp(-age * 6.5) * Cos(age * 2.4 * Tau);
                angle = -0.08 * Exp(-age * 6);
            }
            if (pass != PixelFxRenderPass.Front)
            {
                double rise = Unit(-y / Hop);
                CritterShadow.Draw(painter, 0, -0.2, 13 * (1 - 0.35 * rise), 1.6, colors[0], 0.6 - 0.3 * rise);
            }
            if (pass == PixelFxRenderPass.Back) return;
            Pose(t, angle, squash, leg, air);
            grid.Draw(painter, 0, RoundPixel(y));
            Catch(t, y);
            if (!full) return;
            swarm.Begin(t);
            Dust(Wrap(t - Up, Period), 120, 7, 0.6);
            Dust(Wrap(t - Land, Period), 162, 18, 1);
            swarm.Draw(painter);
        }

        private static (double x, double y) Fly(double t)
        {
            double a = t / Period * Tau * 3, x = 16 + 6 * Sin(a), y = -40 + 3 * Sin(2 * a);
            double age = Wrap(t - Return, Period);
            if (age >= 0.45) return (x, y);
            double q = 1 - Pow(1 - age / 0.45, 3);
            return (Lerp(-52, x, q), Lerp(-46, y, q) + Sin(age * 30) * 1.5);
        }

        private void Catch(double t, double y)
        {
            double q = (t - Snap + 0.06) / 0.14;
            if (q > 0 && q < 1)
            {
                var target = Fly(Snap - 0.001);
                double reach = Sin(PI * q), endX = Lerp(11, target.x, reach), endY = Lerp(y - 8, target.y, reach);
                uint tongue = Hex(0xe8607a);
                painter.Line(11, y - 8, endX, endY, tongue);
                painter.Line(11, y - 7, endX, endY + 1, Mix(tongue, colors[0], 0.4));
                painter.Circle(endX, endY, 1.4, tongue);
            }
            if (t > Snap && t < Return) return;
            var fly = Fly(t);
            bool flap = Sin(t * 90) > 0;
            uint wings = Hex(0xc8d0e0);
            painter.Dot(fly.x, fly.y, Hex(0x141018));
            painter.Dot(fly.x + 1, fly.y, Hex(0x141018));
            painter.Dot(fly.x, fly.y - (flap ? 1 : 0), wings, 0.8);
            painter.Dot(fly.x + 1, fly.y - (flap ? 0 : 1), wings, 0.8);
            painter.Glow(fly.x, fly.y, 3, wings, 0.15);
        }

        private void Dust(double age, int stream, int count, double power)
        {
            for (int i = 0; i < count; i++)
            {
                var r = new PixelFxRandom(seed, i, stream);
                double life = r.Range(0.6, 1.1) * power;
                if (age >= life) continue;
                int side = r.Range(0, 1) < 0.5 ? -1 : 1;
                double v = r.Range(24, 70) * power, x = side * (7 + v / 3.5 * (1 - Exp(-age * 3.5)));
                swarm.Smoke(x, -1.5 - r.Range(1, 5) * age, age, life, Hex(0x8a7f92),
                    r.Range(2.2, 4.2) * (0.65 + 0.35 * power));
            }
            if (power != 1 || age >= 0.7) return;
            for (int i = 0; i < 8; i++)
            {
                var r = new PixelFxRandom(seed, i, 909);
                var b = CritterMotion.Toss(r.Range(-8, 8), -1, r.Range(-40, 40), -r.Range(30, 70), age, 700, -0.5);
                painter.Dot(b.x, b.y, i % 2 != 0 ? Hex(0x6a6074) : Hex(0x9a90a4), b.landed ? 1.4 - age * 2 : 1);
            }
        }
    }
}
