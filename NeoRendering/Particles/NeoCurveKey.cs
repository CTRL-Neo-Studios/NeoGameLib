namespace NeoGameLib.NeoRendering.Particles;

/// <summary>One point on a curve. Time is 0-1 across the particle's lifetime.</summary>
public sealed record NeoCurveKey(float Time, float Value);