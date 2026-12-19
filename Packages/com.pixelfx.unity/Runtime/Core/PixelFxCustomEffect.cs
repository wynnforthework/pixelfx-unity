using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    /// <summary>A named slider. Keys are persisted in variants, labels can be translated or changed.</summary>
    public sealed class PixelFxParameter
    {
        public string Key { get; }
        public string Label { get; }
        public float Min { get; }
        public float Max { get; }
        public float Default { get; }
        public bool Integer { get; }
        internal Func<PixelFxSettings, float> LegacyValue { get; }

        public PixelFxParameter(string key, string label, float initial, float min, float max,
            bool integer = false, Func<PixelFxSettings, float> legacyValue = null)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(label) ||
                !(min < max && initial >= min && initial <= max) || float.IsInfinity(min) || float.IsInfinity(max) ||
                (integer && (min != Mathf.RoundToInt(min) || max != Mathf.RoundToInt(max) || initial != Mathf.RoundToInt(initial))))
                throw new ArgumentException("Invalid PixelFX parameter: " + key);
            Key = key;
            Label = label;
            Default = initial;
            Min = min;
            Max = max;
            Integer = integer;
            LegacyValue = legacyValue;
        }

        internal float Clamp(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return Default;
            value = Mathf.Clamp(value, Min, Max);
            return Integer ? Mathf.RoundToInt(value) : value;
        }
    }

    /// <summary>One instance per playing surface. Render samples local seconds and must support backward seeks.</summary>
    public abstract class PixelFxCustomEffect
    {
        public abstract string Id { get; }
        public abstract string DisplayName { get; }
        public abstract string Category { get; }
        public abstract (int Width, int Height, int OriginX, int OriginY) Canvas { get; }
        public abstract float Duration { get; }
        public virtual float ThumbnailTime => Duration * 0.35f;
        public virtual int Seed => 1;
        public virtual uint[] Colors => new uint[] { 0x3399ef, 0x95edff, 0xffffff };
        public virtual PixelFxParameter[] Parameters => Array.Empty<PixelFxParameter>();

        protected PixelPainter Painter { get; private set; }
        protected PixelFxSettings Settings { get; private set; }
        protected uint[] Palette { get; private set; }
        protected bool Full { get; private set; }
        protected abstract void Render(double time);

        internal static PixelFxDefinition Describe(Func<PixelFxCustomEffect> create)
        {
            var fx = create();
            var canvas = fx.Canvas;
            var specs = fx.Parameters;
            var colors = fx.Colors;
            if (fx.Id == null || !System.Text.RegularExpressions.Regex.IsMatch(fx.Id, @"\Aoriginal/[a-z][a-z0-9]*(?:-[a-z0-9]+)*\z") ||
                string.IsNullOrWhiteSpace(fx.DisplayName) || string.IsNullOrWhiteSpace(fx.Category) ||
                !(fx.Duration > 0 && !float.IsInfinity(fx.Duration) && fx.ThumbnailTime >= 0 && fx.ThumbnailTime < fx.Duration) ||
                canvas.Width < 1 || canvas.Width > 2048 || canvas.Height < 1 || canvas.Height > 2048 ||
                canvas.OriginX < 0 || canvas.OriginX > canvas.Width || canvas.OriginY < 0 || canvas.OriginY > canvas.Height ||
                colors == null || colors.Length == 0 || specs == null)
                throw new ArgumentException("Invalid PixelFX effect settings: " + fx.Id);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var spec in specs)
                if (spec == null || !keys.Add(spec.Key)) throw new ArgumentException("Invalid or repeated parameter in " + fx.Id);

            return new PixelFxDefinition(fx.Id, fx.DisplayName, fx.Category, fx.Seed, fx.ThumbnailTime,
                fx.Duration, canvas, timeline => create().Prepare(timeline), colors)
            {
                CustomType = fx.GetType(),
                Parameters = specs,
            };
        }

        private PixelFxFrameRenderer Prepare(PixelFxTimeline timeline)
        {
            var c = timeline.Definition.Canvas;
            Settings = timeline.Settings;
            Full = timeline.Quality == PixelFxQuality.Full;
            Painter = new PixelPainter(c.Width, c.Height, c.OriginX, c.OriginY) { LightStrength = Settings.glow };
            Palette = Array.ConvertAll(Settings.palette, color => PixelPainter.Hex(PixelFxLibrary.Pack(color)));
            return (pixels, _, time, _) =>
            {
                Painter.Clear();
                Render(time);
                Painter.Composite(pixels, true, true);
            };
        }
    }
}
