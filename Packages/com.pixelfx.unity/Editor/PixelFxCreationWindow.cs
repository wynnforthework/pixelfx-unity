using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace PixelFx.Editor
{
    internal sealed class PixelFxCreationWindow : EditorWindow
    {
        private const string Pending = "Library/PixelFX/PendingOriginal.txt";
        private string displayName = "Storm Pulse";
        private string id = "original/storm-pulse";
        private string category = "Magic";
        private Vector2Int size = new Vector2Int(96, 96);
        private Vector2Int pivot = new Vector2Int(48, 48);
        private float duration = 1.2f;

        [MenuItem("Tools/PixelFX/New Effect")]
        internal static void Open()
        {
            var window = GetWindow<PixelFxCreationWindow>(true, "New PixelFX Effect");
            window.minSize = new Vector2(390, 300);
            window.ShowUtility();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space();
            displayName = EditorGUILayout.TextField("Display Name", displayName);
            id = EditorGUILayout.TextField("Effect ID", id);
            category = EditorGUILayout.TextField("Category", category);
            size = EditorGUILayout.Vector2IntField("Canvas (px)", size);
            pivot = EditorGUILayout.Vector2IntField("Pivot (px)", pivot);
            duration = EditorGUILayout.FloatField("Duration (s)", duration);
            string problem = Validate(id, displayName, category, size, pivot, duration);
            if (problem == null)
                EditorGUILayout.HelpBox("Create a C# script and asset in " + PixelFxProjectPaths.Folder(id), MessageType.Info);
            else EditorGUILayout.HelpBox(problem, MessageType.Warning);
            if (File.Exists(Pending))
            {
                if (GUILayout.Button("Cancel Pending Creation (keep files)")) File.Delete(Pending);
                return;
            }
            using (new EditorGUI.DisabledScope(problem != null || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Create Effect"))
                {
                    Create(id, displayName.Trim(), category.Trim(), size, pivot, duration);
                    Close();
                }
            }
        }

        internal static string Validate(string key, string name, string group, Vector2Int dimensions, Vector2Int origin, float seconds)
        {
            if (File.Exists(Pending)) return "Waiting for compilation. Fix Console errors to finish creating the previous effect.";
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(group)) return "Enter the name and category.";
            if (key == null || !Regex.IsMatch(key, @"\Aoriginal/[a-z][a-z0-9]*(?:-[a-z0-9]+)*\z"))
                return "Use original/ followed by a lowercase ID, e.g. original/storm-pulse.";
            if (dimensions.x < 1 || dimensions.y < 1 || dimensions.x > 2048 || dimensions.y > 2048 ||
                origin.x < 0 || origin.y < 0 || origin.x > dimensions.x || origin.y > dimensions.y)
                return "Use a 1–2048 px canvas and a pivot inside its bounds.";
            if (!(seconds >= 1f / 30) || float.IsInfinity(seconds)) return "Duration must be at least one frame (1/30 second).";
            string folder = PixelFxProjectPaths.Folder(key);
            if (Regex.IsMatch(PixelFxProjectPaths.ClassStem(key), @"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])$", RegexOptions.IgnoreCase))
                return "Choose a different ID. This folder name is reserved.";
            if (PixelFxLibrary.Contains(key) || Directory.Exists(folder) || File.Exists(folder) || File.Exists(folder + ".meta"))
                return "This ID or folder already exists. Choose a new ID.";
            return null;
        }

        internal static void Create(string key, string name, string group, Vector2Int dimensions, Vector2Int origin, float seconds)
        {
            var error = Validate(key, name, group, dimensions, origin, seconds);
            if (error != null) throw new ArgumentException(error);
            string script = PixelFxProjectPaths.Script(key);
            var source = Template(key, name, group, dimensions, origin, seconds);
            Directory.CreateDirectory(PixelFxProjectPaths.Folder(key));
            Directory.CreateDirectory(Path.GetDirectoryName(Pending));
            using (var stream = new FileStream(script, FileMode.CreateNew, FileAccess.Write))
            using (var output = new StreamWriter(stream, new UTF8Encoding(false))) output.Write(source);
            File.WriteAllText(Pending, key);
            AssetDatabase.Refresh();
        }

        [InitializeOnLoadMethod]
        private static void OnReload()
        {
            if (File.Exists(Pending)) EditorApplication.delayCall += Finish;
        }

        internal static void Finish()
        {
            if (!File.Exists(Pending)) return;
            if (EditorApplication.isUpdating || EditorApplication.isCompiling)
            {
                EditorApplication.delayCall += Finish;
                return;
            }
            string key = File.ReadAllText(Pending);
            if (!PixelFxLibrary.Contains(key) || !PixelFxLibrary.Get(key).IsOriginal)
            {
                Debug.LogWarning("PixelFX is waiting for " + key + " to compile and register. Check the Console or cancel in New Effect.");
                return;
            }
            string path = PixelFxProjectPaths.Asset(key);
            if (!File.Exists(PixelFxProjectPaths.Script(key)))
                throw new FileNotFoundException("Cannot find the generated script for " + key);
            var asset = AssetDatabase.LoadAssetAtPath<PixelFxVariant>(path);
            if (asset == null && !File.Exists(path) && !File.Exists(path + ".meta"))
            {
                asset = CreateInstance<PixelFxVariant>();
                asset.ConfigureDefault(key);
                AssetDatabase.CreateAsset(asset, path);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
            if (asset == null || !asset.UseLibraryDefaults || asset.EffectId != key || !AssetDatabase.Contains(asset))
                throw new IOException("PixelFX could not create " + path + " without overwriting another asset.");
            File.Delete(Pending);
            if (!Application.isBatchMode) EffectLibraryWindow.ShowOriginal(key);
        }

        private static string Literal(string text) => "\"" + Regex.Replace(text, @"[\\\""\p{Cc}\p{Zl}\p{Zp}]",
            m => "\\u" + ((int)m.Value[0]).ToString("x4", CultureInfo.InvariantCulture)) + "\"";

        private static string Template(string key, string name, string group, Vector2Int size, Vector2Int origin, float duration)
        {
            string type = PixelFxProjectPaths.ClassStem(key) + "Effect";
            string seconds = duration.ToString("R", CultureInfo.InvariantCulture);
            return $@"using System;
using PixelFx;
using UnityEngine;

namespace PixelFx.Project
{{
    public sealed class {type} : PixelFxCustomEffect
    {{
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => PixelFxLibrary.Register<{type}>();

        public override string Id => {Literal(key)};
        public override string DisplayName => {Literal(name)};
        public override string Category => {Literal(group)};
        public override (int Width, int Height, int OriginX, int OriginY) Canvas => ({size.x}, {size.y}, {origin.x}, {origin.y});
        public override float Duration => {seconds}f;
        public override PixelFxParameter[] Parameters => new[]
        {{
            new PixelFxParameter(""radius"", ""Radius (px)"", 24, 1, 100),
            new PixelFxParameter(""sparks"", ""Sparks"", 18, 0, 100, integer: true)
        }};

        // Sample local seconds directly so the library can scrub in both directions.
        protected override void Render(double time)
        {{
            double t = time / Duration;
            double fade = 1 - t;
            double radius = Settings.GetParameter(""radius"") * (1 - fade * fade);
            Painter.Glow(0, 0, 15, Palette[0], fade);
            Painter.Circle(0, 0, 4 * fade, Palette[2], fade);
            Painter.GlowRing(0, 0, radius, 1.5, Palette[1], fade);
            if (!Full) return;

            int count = (int)Settings.GetParameter(""sparks"");
            for (int i = 0; i < count; i++)
            {{
                var random = new PixelFxRandom(Settings.seed, i);
                double angle = random.Range(0, Math.PI * 2);
                double distance = radius * random.Range(0.65, 1.35);
                double x = Math.Cos(angle) * distance, y = Math.Sin(angle) * distance;
                Painter.Line(x * 0.88, y * 0.88, x, y, Palette[1], fade);
                Painter.Dot(x, y, Palette[2], fade);
            }}
        }}
    }}
}}
";
        }
    }
}
