using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    // Only hide a readable sprite after its replacement has been rendered.
    // Multiple players can target the same sprite. The newest active copy wins.
    internal sealed class GlitchReplacement
    {
        private static readonly Dictionary<SpriteRenderer, List<SpriteRenderer>> Copies =
            new Dictionary<SpriteRenderer, List<SpriteRenderer>>();

        private SpriteRenderer source, copy;

        internal void Display(SpriteRenderer actor, SpriteRenderer renderer, bool ready)
        {
            if (!ready || actor == null || !actor.enabled || !actor.gameObject.activeInHierarchy)
            {
                Release();
                renderer.enabled = false;
                return;
            }

            renderer.color = actor.color;
            if (source == actor) return;
            Release();
            if (!Copies.TryGetValue(actor, out var stack))
            {
                // Respect visibility already controlled by gameplay.
                if (actor.forceRenderingOff)
                {
                    renderer.enabled = false;
                    return;
                }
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
