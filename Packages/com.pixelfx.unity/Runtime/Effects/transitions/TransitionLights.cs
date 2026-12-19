using System.Collections.Generic;

namespace PixelFx
{
    // Patch PixelFX 5294518 core/sim.js Lights.
    internal sealed class TransitionLights
    {
        private struct Pulse
        {
            internal double X, Y, Radius, Intensity, Life, Duration;
            internal uint Color;
        }

        private readonly List<Pulse> pulses = new List<Pulse>(32);
        internal void Reset() => pulses.Clear();

        internal void Add(double x, double y, double radius, uint color, double intensity, double duration) =>
            pulses.Add(new Pulse { X = x, Y = y, Radius = radius, Color = color, Intensity = intensity,
                Life = duration, Duration = duration });

        internal void Update(double dt)
        {
            for (int i = pulses.Count - 1; i >= 0; i--)
            {
                var pulse = pulses[i];
                pulse.Life -= dt;
                if (pulse.Life <= 0) pulses.RemoveAt(i);
                else pulses[i] = pulse;
            }
        }

        internal void Draw(PixelPainter painter)
        {
            foreach (var pulse in pulses)
            {
                double k = pulse.Life / pulse.Duration;
                painter.Glow(pulse.X, pulse.Y, pulse.Radius * (0.55 + 0.45 * k), pulse.Color, pulse.Intensity * k * k);
            }
        }
    }
}
