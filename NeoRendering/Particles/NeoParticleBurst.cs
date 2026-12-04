namespace NeoGameLib.NeoRendering.Particles;

/// <summary>
/// A burst of particles at a set time in each emitter cycle.
/// </summary>
/// <param name="Count">How many particles. A range picks a random count per burst.</param>
/// <param name="Time">Seconds into the cycle.</param>
/// <param name="Cycles">How many times it repeats in one cycle.</param>
/// <param name="Interval">Seconds between repeats.</param>
public sealed record NeoParticleBurst(NeoRange Count, float Time = 0f, int Cycles = 1, float Interval = 0.1f);