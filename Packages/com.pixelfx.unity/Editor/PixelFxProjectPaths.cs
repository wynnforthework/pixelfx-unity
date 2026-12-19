using System.Text;

namespace PixelFx.Editor
{
    internal static class PixelFxProjectPaths
    {
        internal const string Originals = "Assets/PixelFX/Originals";
        internal const string Variants = "Assets/PixelFX/Variants";

        internal static string ClassStem(string id)
        {
            var name = new StringBuilder();
            foreach (string part in id.Substring("original/".Length).Split('-'))
                name.Append(char.ToUpperInvariant(part[0])).Append(part, 1, part.Length - 1);
            return name.ToString();
        }

        internal static string Folder(string id) => Originals + "/" + ClassStem(id);
        internal static string Script(string id) => Folder(id) + "/" + ClassStem(id) + "Effect.cs";
        internal static string Asset(string id) => Folder(id) + "/" + id.Substring("original/".Length) + ".asset";
    }
}
