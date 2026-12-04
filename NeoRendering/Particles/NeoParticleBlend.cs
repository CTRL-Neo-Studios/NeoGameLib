namespace NeoGameLib.NeoRendering.Particles;

public enum NeoParticleBlend
{
    /// <summary>Normal see-through blending, same as sprites.</summary>
    Alpha,
    /// <summary>Colors add onto what's behind them, so overlaps glow. Fire, sparks, magic. Black adds nothing.</summary>
    Additive,
}