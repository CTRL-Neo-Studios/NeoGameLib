namespace NeoGameLib.NeoRendering.Particles;

public enum NeoEmissionShapeKind
{
    /// <summary>Every particle spawns on the emitter.</summary>
    Point,
    /// <summary>Particles spawn inside (or on the edge of) a circle and fly away from its center.</summary>
    Circle,
    /// <summary>Particles spawn inside (or on the edge of) a box and fly in Direction ± Spread / 2.</summary>
    Box,
}