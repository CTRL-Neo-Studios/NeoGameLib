using NeoGameLib.NeoGO;
using NeoGameLib.NeoGrid;

namespace NeoGameLib.NeoMapping.DurableSpecifications.Primitives;

/// <summary>Adds a <see cref="NeoGridBody"/>, so a prefab stands on its world's grid. Solid = false for pickups and markers that share a cell.</summary>
public sealed record GridBodySpec(
    bool Solid = true,
    float Snappiness = 18f,
    float MoveTime = 0f
) : INeoSpec
{
    public void Apply(NeoObject target)
    {
        target.AddComponent(new NeoGridBody { Solid = Solid, Snappiness = Snappiness, MoveTime = MoveTime });
    }
}
