using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PixelFx.Editor
{
    // Grid entries live until the filter or project changes. Only visible entries
    // pay for an asset fingerprint, and no texture is generated inside OnGUI.
    internal sealed class EffectTile
    {
        internal readonly PixelFxDefinition Definition;
        internal readonly PixelFxVariant Variant;
        internal readonly GUIContent Button;
        internal readonly string Name;
        internal string Fingerprint;
        internal int DirtyCount;

        internal EffectTile(PixelFxDefinition effect, PixelFxVariant variant)
        {
            Definition = effect;
            Variant = variant;
            Name = variant == null ? effect.Name : variant.name;
            Button = new GUIContent("", Name + " / " + effect.Category);
        }
    }

    internal sealed class EffectThumbnailCache : IDisposable
    {
        private const string DirectoryName = "Library/PixelFX/Thumbnails";
        private const int Capacity = 96;
        private const double Budget = 0.004;
        private static readonly string CodeVersion = typeof(PixelFxLibrary).Module.ModuleVersionId.ToString()
            + typeof(Preview).Module.ModuleVersionId;

        private readonly Dictionary<string, LinkedListNode<(string Key, Texture2D Texture)>> cached = new();
        private readonly LinkedList<(string Key, Texture2D Texture)> recent = new();
        private readonly List<EffectTile> queue = new();
        private int cursor;
        private bool diskDisabled;

        internal void ResetQueue()
        {
            queue.Clear();
            cursor = 0;
        }

        internal Texture2D Request(EffectTile tile)
        {
            if (tile.Variant != null && EditorUtility.GetDirtyCount(tile.Variant) != tile.DirtyCount)
                tile.Fingerprint = null;
            if (tile.Fingerprint != null && cached.TryGetValue(tile.Fingerprint, out var node))
            {
                recent.Remove(node);
                recent.AddFirst(node);
                return node.Value.Texture;
            }
            queue.Add(tile);
            return null;
        }

        // A single effect may take more than one budget. Do not start another
        // until the next tick, and discard any stale requests on the next repaint.
        internal bool Process()
        {
            if (cursor >= queue.Count) return false;
            double deadline = EditorApplication.timeSinceStartup + Budget;
            for (int i = 0; i < 2 && cursor < queue.Count; ++i)
            {
                var tile = queue[cursor++];
                if (!ReferenceEquals(tile.Variant, null) && tile.Variant == null) continue;
                string path;
                try { path = PathFor(tile); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    tile.Fingerprint = tile.Definition.Id + "/invalid";
                    path = null;
                }
                if (cached.TryGetValue(tile.Fingerprint, out var hit))
                {
                    recent.Remove(hit);
                    recent.AddFirst(hit);
                }
                else
                {
                    Texture2D texture = null;
                    try { if (path != null) texture = LoadOrRender(tile, path); }
                    catch (Exception ex) { Debug.LogException(ex); }
                    // Cache failures as empty cells too. A faulty custom effect must
                    // not keep rethrowing on every frame or block the rest of the grid.
                    cached.Add(tile.Fingerprint, recent.AddFirst((tile.Fingerprint, texture)));
                    if (cached.Count > Capacity)
                    {
                        var evicted = recent.Last.Value;
                        if (evicted.Texture != null) UnityEngine.Object.DestroyImmediate(evicted.Texture);
                        cached.Remove(evicted.Key);
                        recent.RemoveLast();
                    }
                }
                if (EditorApplication.timeSinceStartup >= deadline) break;
            }
            return true;
        }

        private static string PathFor(EffectTile tile)
        {
            var effect = tile.Definition;
            string asset = tile.Variant != null ? AssetDatabase.GetAssetPath(tile.Variant)
                : EffectLibraryWindow.DefaultAssetPath(effect);
            string guid = AssetDatabase.AssetPathToGUID(asset);
            string key = effect.Id + "/" + guid;
            string dependencies = string.IsNullOrEmpty(guid) ? "" : AssetDatabase.GetAssetDependencyHash(asset).ToString();
            if (tile.Variant != null) tile.DirtyCount = EditorUtility.GetDirtyCount(tile.Variant);
            var settings = tile.Variant == null ? effect.Defaults() : tile.Variant.Settings;
            tile.Fingerprint = Hash128.Compute(key + CodeVersion + effect.CustomType?.Module.ModuleVersionId
                + dependencies + JsonUtility.ToJson(settings)).ToString();
            // One file per asset so successive edits replace the old entry.
            return Path.Combine(DirectoryName, Hash128.Compute(key) + ".rgba");
        }

        private Texture2D LoadOrRender(EffectTile tile, string path)
        {
            var effect = tile.Definition;
            if (!diskDisabled && File.Exists(path))
            {
                try
                {
                    using var reader = new BinaryReader(File.OpenRead(path));
                    int bytes = effect.Canvas.Width * effect.Canvas.Height * 4;
                    if (reader.ReadString() == tile.Fingerprint &&
                        reader.BaseStream.Length - reader.BaseStream.Position == bytes)
                    {
                        var pixels = reader.ReadBytes(bytes);
                        if (pixels.Length == bytes)
                            return Preview.ThumbnailTexture(effect.Canvas.Width, effect.Canvas.Height, pixels);
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is FormatException)
                {
                    // A truncated or inaccessible cache file can be regenerated.
                }
            }
            float distance = effect.Id == PixelFxLibrary.IceLanceThrow ? IceLanceThrowTimeline.Distance
                : effect.Id == PixelFxLibrary.ArrowShot ? ArrowShotTimeline.Distance : 156.4f / 32;
            using var source = new Preview(effect.Id, tile.Variant == null ? null : tile.Variant.Settings,
                distance, false, PixelFxQuality.Full);
            var texture = source.CaptureThumbnail(effect.ThumbnailTime, out var raw);
            if (!diskDisabled)
            {
                try
                {
                    Directory.CreateDirectory(DirectoryName);
                    using var writer = new BinaryWriter(File.Create(path));
                    writer.Write(tile.Fingerprint);
                    writer.Write(raw);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    diskDisabled = true;
                    Debug.LogWarning("PixelFX will cache thumbnails in memory only. " + ex.Message);
                }
            }
            return texture;
        }

        public void Dispose()
        {
            ResetQueue();
            foreach (var entry in recent)
                if (entry.Texture != null) UnityEngine.Object.DestroyImmediate(entry.Texture);
            recent.Clear();
            cached.Clear();
        }
    }
}
