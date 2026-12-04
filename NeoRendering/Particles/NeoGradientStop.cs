using NeoGameLib.NeoMapping.DurableSpecifications;

namespace NeoGameLib.NeoRendering.Particles;

/// <summary>One color on a gradient. Time is 0-1 across the particle's lifetime.</summary>
public sealed record NeoGradientStop(float Time, NeoColor Color);