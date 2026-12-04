namespace NeoGameLib.NeoRendering.Particles;

public enum NeoParticleSpace
{
    /// <summary>Particles stay where they spawned when the emitter moves. Smoke trails, sparks, footstep dust.</summary>
    World,
    /// <summary>Particles move, rotate and scale with the emitter. Gravity and velocity are in the emitter's space too. Auras, engine glow.</summary>
    Local,
}