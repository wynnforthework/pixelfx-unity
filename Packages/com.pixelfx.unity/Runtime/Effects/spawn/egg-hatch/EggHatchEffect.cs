using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 spawn/egg-hatch.js. Crack stages and tumbling pieces
    // adapted from Sprite Fusion ice shatter, MIT (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class EggHatchEffect : ExplosionParticles
    {
        internal const int Width = 120, Height = 96, OriginX = 60, OriginY = 84;
        internal const float Duration = 3.1f;
        private const double Pop = 1.98, Crumble = 3.1 - 0.55;
        private const int ShellWidth = 16, ShellHeight = 20, Split = 11;
        private static readonly (double Start, double Amplitude)[] Wobbles =
            { (0.3, 0.11), (0.85, 0.19), (1.4, 0.28) };
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors, glow;
        private readonly uint speckle;
        private readonly bool full;
        private readonly PixelFxRandom afterCracks;
        private int opened;
        private bool popped, crumbled;
        private double cupAngle, cupSpeed;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new EggHatchEffect(timeline, Array.ConvertAll(timeline.Settings.glowPalette, c => Hex(PixelFxLibrary.Pack(c)))).Render;

        private EggHatchEffect(PixelFxTimeline timeline, uint[] glow)
            : base(timeline.Settings.seed, default, 0, (White, glow[2], glow[1], glow[0]))
        {
            this.glow = glow;
            var settings = timeline.Settings;
            full = timeline.Quality == PixelFxQuality.Full;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            speckle = Hex(PixelFxLibrary.Pack(settings.speckle));
            painter.LightStrength = settings.glow;
            BuildShell();
            afterCracks = random;
        }

        protected override void ResetEmission()
        {
            // Reuse immutable shell geometry and resume from the first draw after the crack walks.
            random = afterCracks;
            opened = chipCount = pieceCount = flashCount = 0;
            popped = crumbled = false;
            cupAngle = cupSpeed = 0;
            Array.Clear(map, 0, map.Length);
        }

        protected override void Emit()
        {
            while (opened < Wobbles.Length && time >= Wobbles[opened].Start + 0.05)
                CrackFlash(opened++);
            if (!popped && time >= Pop) OpenShell();
            if (!popped) { UpdateChips(); return; }
            if (time < Pop + 0.6 && Chance(0.35))
            {
                double x = random.Range(-4, 4), vx = random.Range(-8, 8), vy = -random.Range(40, 80);
                double life = Min(random.Range(0.4, 0.8), 3 - time);
                int pick = (int)random.Range(0, 3);
                Decorate(Kind.Mote, x, -Split - 1, vx, vy, life, pick == 2 ? White : glow[2 - pick], 0.7);
            }
            if (!crumbled && time >= Crumble)
            {
                crumbled = true;
                BreakUp(false);
                for (int i = 0; i < 3; i++)
                    Decorate(Kind.Dust, random.Range(-6, 6), -1, Side() * random.Range(10, 25),
                        -random.Range(2, 6), random.Range(0.15, 0.25), colors[5], random.Range(1, 1.6));
            }
            cupSpeed += (-cupAngle * 90 - cupSpeed * 4) * Step;
            cupAngle += cupSpeed * Step;
            AdvancePieces();
            UpdateChips();
        }

        private double Angle()
        {
            double angle = 0;
            foreach (var wobble in Wobbles)
            {
                double age = time - wobble.Start;
                if (age > 0 && age < 0.55) angle += wobble.Amplitude * Sin(age * 22) * Exp(-age * 5);
            }
            if (time > Pop - 0.14 && time < Pop) angle += 0.05 * Sin(time * 120);
            return angle;
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            Advance(seconds);
            painter.Clear();
            int cracks = 0;
            while (cracks < Wobbles.Length && time > Wobbles[cracks].Start + 0.05) cracks++;
            double age = time - Pop, level = cracks / 3.0;
            double light = popped ? 1.6 * Exp(-age * 2.6) : level + 0.25 * Max(0, Sin(time * 9)) * level;
            double angle = popped ? cupAngle * 0.03 : Angle();
            if (pass != PixelFxRenderPass.Front)
            {
                if (!crumbled) DrawShadow(popped ? 0 : -angle * 8);
                if (light > 0.05) painter.Glow(0, -3, 22, glow[0], 0.18 * Min(1.2, light));
                if (full) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (!crumbled) DrawShell(angle, cracks, light);
                if (popped && !crumbled && light > 0.22) DrawOpening(age, light);
                if (!popped && light > 0) painter.Glow(0, -ShellHeight * 0.55, 7 + 2 * cracks, glow[1], 0.05 * light);
                DrawPieces();
                DrawChips();
                if (popped && age < 0.9)
                    ExplosionDrawing.Sparkle(painter, -3, -Split - 6, 4 * (1 - age / 0.9), White, glow[1], 0.4);
                if (full) DrawParticles(painter, false);
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawShadow(double offset)
        {
            double u = Max(0, Min(1, (time - Pop) / (Crumble - Pop)));
            double fade = 1 - u * u * (3 - 2 * u) * 0.4;
            for (int y = -1; y <= 1; y++)
            for (int x = -10; x <= 10; x++)
            {
                double dx = (x + 0.5 - offset) / 9.5, dy = (y + 0.5) / 1.8, d = dx * dx + dy * dy;
                if (d < 1) painter.BlendPixel(x, y, colors[0], 0.5 * fade * (1 - d));
            }
        }

        private void DrawOpening(double age, double light)
        {
            const double y0 = -Split + 0.5;
            for (int y = -2; y <= 2; y++)
            for (int x = -7; x <= 7; x++)
            {
                double dx = (x + 0.5) / 7, dy = (y + 0.5) / 2.2, d = Sqrt(dx * dx + dy * dy);
                if (d > 1 || (light < 0.6 && d > 0.75)) continue;
                painter.Dot(x, y0 + y, light > 1 ? (d < 0.7 ? White : glow[2]) :
                    light > 0.6 ? glow[d < 0.5 ? 2 : 1] : glow[d < 0.45 ? 1 : 0]);
            }
            painter.Glow(0, y0, 16, glow[1], 0.6 * light);
            if (age < 0.65)
            {
                double k = age / 0.65;
                double length = 36 * (1 - Pow(1 - Min(1, age / 0.1), 3)) * (1 - k * 0.6);
                for (int i = 0; i < 7; i++)
                {
                    double angle = -PI / 2 + (i - 3) * 0.24 + 0.05 * Sin(time * 6 + i);
                    double size = length * (i % 2 == 1 ? 0.65 : 1);
                    double x1 = Cos(angle) * size, y1 = y0 + Sin(angle) * size;
                    for (int j = 0; j < (i % 2 == 1 ? 1 : 2); j++)
                        painter.Line(j * 0.8 - 0.4, y0 - 1, x1 + j * 0.8 - 0.4, y1, (glow, k),
                            static (u, s) => (u < 0.3 ? White : s.glow[u < 0.65 ? 2 : 1], (1 - u * u) * (1.1 - s.k)));
                    painter.GlowLine(0, y0, x1, y1, 5, glow[1], 0.35 * (1 - k));
                }
            }
            if (age < 0.1) painter.Glow(0, y0 - 4, 30, White, 0.6 * (1 - age / 0.1));
            painter.GlowLine(0, y0, 0, y0 - 26, 8, glow[1], 0.25 * light);
        }
    }
}
