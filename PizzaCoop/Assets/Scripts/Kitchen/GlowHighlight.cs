using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marks the one kitchen object the cook's act button would use: a warm light is added over its whole surface (the
/// Storybook toon shader's emission), so it reads even where its neighbours and the cook hide its edges. The user's
/// request of 2026-12-20, in place of the text prompt; an outline was tried first and did not read. Works through
/// property blocks, so no material is changed; renderers whose material has no emission are left alone. Call
/// <see cref="Show"/> every frame: whatever else sets a property block on the same renderer that frame is written
/// over, and the old target is put back when it changes.
/// </summary>
public class GlowHighlight
{
    private static readonly int GlowId = Shader.PropertyToID("_EmissionColor");

    // Made on first use: Unity refuses one made while a MonoBehaviour that owns this highlight is constructed
    private MaterialPropertyBlock _blockMade;
    private MaterialPropertyBlock _block => _blockMade ??= new MaterialPropertyBlock();
    private readonly List<Renderer> _renderers = new List<Renderer>();
    // Renderers that had no property block before the highlight: they get none back, so they batch as before
    private readonly HashSet<Renderer> _hadNoBlock = new HashSet<Renderer>();

    /// <summary>The object highlighted now, or null.</summary>
    public Transform Target { get; private set; }

    /// <summary>Adds <paramref name="glow"/> to <paramref name="target"/> and everything under it, or highlights nothing when it is null.</summary>
    public void Show(Transform target, Color glow)
    {
        if (target != Target)
        {
            Clear();
            Target = target;
            if (target == null) return;
            target.GetComponentsInChildren(_renderers);
            for (int i = 0; i < _renderers.Count; i++)
                if (!_renderers[i].HasPropertyBlock()) _hadNoBlock.Add(_renderers[i]);
        }
        for (int i = 0; i < _renderers.Count; i++)
        {
            Renderer r = _renderers[i];
            if (!Glows(r)) continue;
            r.GetPropertyBlock(_block);
            _block.SetColor(GlowId, glow);
            r.SetPropertyBlock(_block);
        }
    }

    /// <summary>Puts the highlighted object back as its material draws it.</summary>
    public void Clear()
    {
        for (int i = 0; i < _renderers.Count; i++)
        {
            Renderer r = _renderers[i];
            if (!Glows(r)) continue;
            if (_hadNoBlock.Contains(r))
            {
                r.SetPropertyBlock(null);
                continue;
            }
            // Someone else's block (a tint): keep it, with the material's own emission
            r.GetPropertyBlock(_block);
            _block.SetColor(GlowId, r.sharedMaterial.GetColor(GlowId));
            r.SetPropertyBlock(_block);
        }
        _renderers.Clear();
        _hadNoBlock.Clear();
        Target = null;
    }

    private static bool Glows(Renderer r) => r != null && r.sharedMaterial != null && r.sharedMaterial.HasProperty(GlowId);
}
