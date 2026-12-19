using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 critters/flying-skull.js and critters/_lib.js.
    // MIT License, copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FlyingSkullEffect : CritterEffect
    {
        internal const int Width = 96, Height = 132, OriginX = 48, OriginY = 120;
        internal const double Period = 2.4;
        internal const float DefaultHover = 40, MinHover = 30, MaxHover = 50;
        private readonly double hover;
        private readonly bool floor;
        private readonly uint[] heat = new uint[9];
        private readonly CritterSwarm swarm;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new FlyingSkullEffect(timeline).Render;

        private FlyingSkullEffect(PixelFxTimeline timeline) : base(timeline, Period)
        {
            hover = timeline.Settings.skullHover;
            floor = timeline.Settings.skullFloor;
            for (int i = 0; i < heat.Length; i++) heat[i] = colors[8 - i];
            if (full) swarm = new CritterSwarm((colors[7], colors[6], colors[4], colors[2]));
            BuildCrown();
        }

        private (double x, double y) At(double t)
        {
            double a = t / Period * Tau;
            return (3 * Sin(a), -hover + 3 * Sin(2 * a + 0.5));
        }

        protected override void Draw(double t, PixelFxRenderPass pass)
        {
            var pos = At(t);
            double a = t / Period * Tau, k = 0.74 + 0.16 * Noise(t, 18, 0, 1) + 0.1 * Noise(t, 46, 0, 2);
            uint warm = Mix(colors[4], colors[5], 0.5);
            if (floor && pass != PixelFxRenderPass.Front)
            {
                CritterShadow.Draw(painter, pos.x, 0, 9, 1.6, Hex(0x0d0a12), 0.6);
                for (int dx = -30; dx <= 30; dx += 6)
                    painter.Glow(pos.x + dx, -1, 20, warm, 0.15 * k * (1 - Abs(dx) / 40.0));
            }
            if (pass == PixelFxRenderPass.Back) return;

            double lean = Max(-0.8, Min(0.8, -(3 * Tau * Cos(a) / Period) / 60));
            double stretch = Max(-0.3, Min(0.45, 6 * Tau * Cos(2 * a + 0.5) / Period / 90));
            int x = RoundPixel(pos.x), y = RoundPixel(pos.y), open = Jaw(t);
            Crown(t, x, y, k, lean, stretch, false);
            if (full) Smoke(t);
            Bones(open);
            skull.Draw(painter, x, y);
            for (int side = -1; side <= 1; side += 2)
            {
                double ex = x + side * 5.1 - 0.5, ey = y - 2.4, flicker = 0.75 + 0.25 * Noise(t, 30, side * 9, 12);
                painter.Dot(ex, ey, heat[0]);
                painter.Dot(ex + 1, ey, heat[1]);
                painter.Dot(ex, ey + 1, heat[2]);
                painter.Dot(ex + 1, ey + 1, heat[3]);
                if (flicker > 0.8)
                {
                    painter.Dot(ex, ey - 1, heat[3]);
                    painter.Dot(ex + 1, ey - 1, heat[5]);
                }
                painter.Glow(ex + 1, ey + 1, 6, colors[5], 0.45 * flicker);
                painter.Glow(ex + 1, ey + 0.5, 3, colors[7], 0.5 * flicker);
            }
            if (open > 0) painter.Glow(x, y + 8 + open * 0.5, 4 + open * 2, colors[5], 0.25 * open);
            Breath(t);
            Crown(t, x, y, k, lean, stretch, true);
            if (full)
            {
                Puffs(t);
                Embers(t);
            }
            double brightness = 0.92 + 0.08 * Sin(a * 2);
            painter.Glow(x + lean * 4, y - 20, 74 * brightness * (0.9 + 0.1 * k), warm, 0.48 * k);
            painter.Glow(x, y - 21, 24, colors[6], 0.3 * k);
            painter.Glow(x, y - 15, 9, colors[8], 0.16 * k);
        }
    }
}
