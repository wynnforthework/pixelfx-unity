using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 shadow/dark-explosion.js. See NOTICE.txt.
    internal sealed partial class DarkExplosionEffect
    {
        internal const int Width = 280, Height = 248, OriginX = 140, OriginY = 206;
        internal const float Duration = 3.8f;
        private const double CenterY = -54, Radius = 16, Release = 0.52, Burn = 1.62, Pop = 1.84;
        private const double Tau = PI * 2, Step = 1.0 / 120;
        private static readonly double[] Times = FrameTimes();

        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly uint[] colors;
        private readonly DarkExplosionParticles particles;

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, time, strength) => render(pixels, stage, time, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline) =>
            new DarkExplosionEffect(timeline).Render;

        private DarkExplosionEffect(PixelFxTimeline timeline)
        {
            var settings = timeline.Settings;
            painter.LightStrength = settings.glow;
            colors = Array.ConvertAll(settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            if (timeline.Quality == PixelFxQuality.Full)
                particles = new DarkExplosionParticles(settings.seed, colors);
        }

        private static double Clamp(double x) => Max(0, Min(1, x));
        private static double Square(double x) => x * x;

        private static double Smooth(double start, double end, double value)
        {
            double k = Max(0, Min(1, (value - start) / (end - start)));
            return k * k * (3 - 2 * k);
        }

        private static double[] FrameTimes()
        {
            var times = new double[(int)(Duration * 30) + 1];
            double t = 0;
            for (int i = 1; i < times.Length; i++)
            {
                for (int step = 0; step < 4; step++) t += 1.0 / 120;
                times[i] = t;
            }
            return times;
        }

        private static double Burning(double t) => t < Release ? Clamp(t / Release) * 0.7 :
            t < Burn ? 1 : t < Pop ? 1.2 : Max(0, 1 - (t - Pop) / 0.35);

        private static double SphereRadius(double t)
        {
            if (t < Release || t >= Pop) return 0;
            if (t >= Burn) return Radius * 1.08 * (1 - Square((t - Burn) / (Pop - Burn)));
            double u = Clamp((t - Release) / 0.14) - 1;
            double ease = 1 + 3.4 * u * u * u + 2.4 * u * u;
            return Radius * ease * (1 + 0.06 * Smooth(Release + 0.3, Burn, t) + 0.02 * Sin(t * 11));
        }

        private void Render(byte[] pixels, PixelFxStage stage, double seconds, double strength, PixelFxRenderPass pass)
        {
            int frame = Min(Times.Length - 1, (int)Round(seconds * 30));
            double t = Times[frame], flick = 0.88 + 0.12 * Sin(t * 37) * Sin(t * 23);
            double k = Burning(t);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front)
            {
                DrawFloor(frame, true);
                particles?.Render(painter, t, true, k * flick);
                if (k > 0) painter.Glow(0, -3, 74, colors[4], 0.24 * Min(1, k) * flick);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                DrawFloor(frame, false);
                DrawFront(frame, t, flick);
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false, roundRgb: true);
        }

        private void DrawFront(int frame, double t, double flick)
        {
            double core = 0, sphere = SphereRadius(t), age = t - Release;
            if (t < Release)
            {
                double q = t / Release;
                double beat = 1 + 0.3 * Exp(-Square(t - Release * 0.5) / 0.0015)
                    + 0.4 * Exp(-Square(t - Release * 0.8) / 0.0015);
                core = (t < Release - 0.07 ? 1.5 + 5 * Square(q) : 1) * beat;
                ChargeRing(3 + 74 * (1 - q * q), q);
                if (t > Release - 0.07) painter.Circle(0, CenterY, 1.6, White);
                else Sphere(core, t, 0.3 + 0.3 * q);
                Halo(core, core + 14 + 30 * q, colors[5], (0.45 + 0.7 * q) * beat);
                painter.Glow(0, CenterY, 60 + 30 * q, colors[4], 0.12 + 0.3 * q);
            }

            double flash = age / 0.12, r = 0;
            if (flash >= 0 && flash < 1)
            {
                r = 36 * (1 - 0.3 * flash);
                painter.Circle(0, CenterY, r + 1.5, colors[5], 1.2 - flash);
                painter.Circle(0, CenterY, r, flash < 0.35 ? White : colors[6], 1.1 - flash);
                if (flash < 0.6) painter.Circle(0, CenterY, r * 0.62, White);
            }
            DrawAirRings(frame);
            Sphere(sphere, t, t < Burn ? 1 : 1 + 0.5 * Clamp((t - Burn) / (Pop - Burn)));
            double length = age < 0 || age > 0.26 ? 0 : 60 * (1 - Square(Clamp((age - 0.05) / 0.21)));
            if (length > 0) DrawStar(length, 0.32 + age * 2.2, Max(sphere, r > 0 ? r + 1.5 : 0),
                age < 0.1 ? colors[5] : colors[4]);
            particles?.Render(painter, t, false, 0);

            double pop = (t - Pop) / 0.2;
            if (pop >= 0 && pop < 1)
                ExplosionDrawing.Sparkle(painter, 0, CenterY, 12 * (1 - pop), colors[6], colors[5], 0.7 * (1 - pop));
            DrawLights(frame);
            if (sphere > 1)
            {
                double k = flick * Min(1, Burning(t));
                Halo(sphere - 0.5, sphere + 16, colors[6], 0.5 * k);
                painter.Glow(0, CenterY, sphere + 54, colors[4], 0.5 * k);
            }
            // Remove light only after all particles and glows have accumulated.
            double dark = Max(core, sphere);
            if (dark > 1)
            {
                int extent = (int)Ceiling(dark);
                for (int y = -extent; y < extent; y++)
                for (int x = -extent; x < extent; x++)
                    if (Square(x + 0.5) + Square(y + 0.5) < Square(dark - 0.5))
                        painter.ClearLight(x, (int)CenterY + y);
            }
            if (length > 0) ClearStarLight();
        }
    }
}
