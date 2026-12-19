using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    internal enum ActorReplacementMode { None, SpriteOnly, WithEffect }

    // Only hide a readable sprite after its replacement has been rendered.
    // Multiple players can target the same sprite. The newest active copy wins.
    internal sealed class PixelFxActorReplacement
    {
        private static readonly Dictionary<SpriteRenderer, List<SpriteRenderer>> Copies =
            new Dictionary<SpriteRenderer, List<SpriteRenderer>>();

        private readonly bool spriteOnly;
        private SpriteRenderer source, copy;

        internal PixelFxActorReplacement(ActorReplacementMode mode) =>
            spriteOnly = mode == ActorReplacementMode.SpriteOnly;

        // A suppression owned by this stack is different from a sprite hidden by gameplay.
        internal static bool CanSample(SpriteRenderer actor) =>
            actor != null && actor.enabled && actor.gameObject.activeInHierarchy &&
            (!actor.forceRenderingOff || Copies.ContainsKey(actor));

        internal void Display(SpriteRenderer actor, SpriteRenderer renderer, bool ready)
        {
            if (!ready || !CanSample(actor))
            {
                Release();
                renderer.enabled = !spriteOnly;
                return;
            }

            // A surface containing independent light and particles must keep its own colors.
            if (spriteOnly) renderer.color = actor.color;
            if (source == actor) return;
            Release();
            if (!Copies.TryGetValue(actor, out var stack))
            {
                Copies.Add(actor, stack = new List<SpriteRenderer>(1));
                actor.forceRenderingOff = true;
            }
            if (stack.Count > 0) stack[stack.Count - 1].forceRenderingOff = true;
            stack.Add(renderer);
            source = actor;
            copy = renderer;
            renderer.forceRenderingOff = false;
        }

        internal void Release()
        {
            if (ReferenceEquals(source, null)) return;
            var stack = Copies[source];
            stack.Remove(copy);
            if (copy != null) copy.forceRenderingOff = false;
            if (stack.Count == 0)
            {
                Copies.Remove(source);
                if (source != null) source.forceRenderingOff = false;
            }
            else if (stack[stack.Count - 1] != null)
                stack[stack.Count - 1].forceRenderingOff = false;
            source = copy = null;
        }
    }
}
