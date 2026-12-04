using Microsoft.Xna.Framework.Graphics;
using NeoGameLib.NeoGO;
using NeoGameLib.NeoRendering.Particles;

namespace NeoGameLib.NeoMapping.DurableSpecifications.Primitives;

/// <summary>
/// Adds a NeoParticleEmitter. Every NeoParticleSettings property is a top-level property here, so map overrides can change one value (e.g. just "rate") without replacing the rest.
/// </summary>
/// <remarks>Texture null = white squares, sized by startSize in pixels. Font + texts = text particles.</remarks>
public sealed class ParticleSpec : NeoParticleSettings, INeoSpec
{
    [NeoAsset(typeof(Texture2D))]
    public string Texture { get; set; } = null;

    [NeoAsset(typeof(SpriteFont))]
    public string Font { get; set; } = null;

    public float Depth { get; set; } = 0f;
    public int Order { get; set; } = 0;
    public int Layer { get; set; } = 1;

    /// <summary>Multiplies every particle's color. null = untinted.</summary>
    public NeoColor Tint { get; set; } = null;

    public void Apply(NeoObject target)
    {
        NeoGame game = NeoGame.Singleton;
        Texture2D texture = string.IsNullOrEmpty(Texture) ? null : game.Assets.Load<Texture2D>(Texture);

        // a copy, so emitters built from the same prefab entry don't share one settings object
        NeoParticleEmitter emitter = new(game.RenderBus, texture, Clone())
        {
            Depth = Depth,
            Order = Order,
            Layer = Layer,
        };
        if (!string.IsNullOrEmpty(Font)) emitter.Font = game.Assets.Load<SpriteFont>(Font);
        if (Tint is not null) emitter.Tint = Tint.ToColor();
        target.AddComponent(emitter);
    }
}
