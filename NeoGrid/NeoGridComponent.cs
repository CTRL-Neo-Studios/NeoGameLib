using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NeoGameLib.NeoGO;
using NeoGameLib.NeoMapping.DurableMap;
using NeoGameLib.NeoMapping.DurablePrefabs;

namespace NeoGameLib.NeoGrid;

public class NeoGridComponent : NeoComponent
{
    public const string DefaultSolidTag = "solid";

    private readonly HashSet<Point> _blocked = new();
    private readonly Dictionary<Point, NeoGridBody> _solidBodies = new();
    private readonly List<NeoGridBody> _bodies = new();

    public NeoGridLayout Layout { get; }

    /// <summary>Objects with this tag block their cell when tracked. Defaults to "solid".</summary>
    public string SolidTag { get; init; } = DefaultSolidTag;
    /// <summary>An extra wall rule checked on top of the solid cells, e.g. <c>cell => doors.IsClosed(cell)</c>. null = none.</summary>
    public Func<Point, bool> Blocks { get; set; }
    /// <summary>A body moved: (body, from, to). Fires right after the move is applied, before the sprite has slid over.</summary>
    public Action<NeoGridBody, Point, Point> OnEntered;
    /// <summary>A body tried to move into a cell it can't enter: (body, that cell).</summary>
    public Action<NeoGridBody, Point> OnBumped;
    /// <summary>Every body on this grid.</summary>
    public IReadOnlyList<NeoGridBody> Bodies => _bodies;

    public NeoGridComponent(NeoGridLayout layout)
    {
        Layout = layout ?? throw new ArgumentNullException(nameof(layout));
    }

    public static NeoGridComponent Of(NeoWorld world) => world?.FindComponent<NeoGridComponent>();

    public static NeoGridComponent FromMap(NeoWorld world, NeoMap map, IEnumerable<NeoObject> built = null, string solidTag = DefaultSolidTag)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(map);

        built ??= map.Build(world);
        NeoGridComponent grid = world.Instantiate("Grid", new Transform())
            .AddComponent(new NeoGridComponent(NeoGridLayout.FromMap(map)) { SolidTag = solidTag });
        
        foreach (NeoObject obj in built)
        {
            grid.Track(obj);
        }
        
        return grid;
    }

    public Vector2 CellToWorld(Point cell) => Layout.CellToWorld(cell);
    public Point WorldToCell(Vector2 world) => Layout.WorldToCell(world);
    public bool InBounds(Point cell) => Layout.InBounds(cell);
    
    /// <summary>Reads an object into the grid: if it has <see cref="SolidTag"/>, its cell becomes a wall. Returns its cell.</summary>
    /// <remarks>Map objects are tracked by <see cref="FromMap"/>; call this for walls spawned later. Bodies don't need it, they join by themselves.</remarks>
    public Point Track(NeoObject obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        Point cell = WorldToCell(obj.Transform.Position);
        
        if (!string.IsNullOrEmpty(SolidTag) && obj.Tags.Contains(SolidTag)) 
            _blocked.Add(cell);
        
        return cell;
    }

    /// <summary>Turns a cell into a wall or back (doors, breakable walls).</summary>
    public void SetBlocked(Point cell, bool blocked)
    {
        if (blocked) _blocked.Add(cell);
        else _blocked.Remove(cell);
    }

    public bool IsBlocked(Point cell) => !InBounds(cell) || _blocked.Contains(cell) || (Blocks?.Invoke(cell) ?? false);

    public NeoGridBody GetOccupant(Point cell) => _solidBodies.GetValueOrDefault(cell);

    /// <summary>Every body on a cell, solid or not (a pickup and whoever is standing on it).</summary>
    public IEnumerable<NeoGridBody> BodiesAt(Point cell)
    {
        foreach (NeoGridBody body in _bodies)
        {
            if (body.Cell == cell)
                yield return body;
        }
    }

    /// <summary>
    /// True if <paramref name="mover"/> could stand on the cell: no wall (or the mover's own <see cref="NeoGridBody.Passable"/> allows it)
    /// </summary>
    public bool CanEnter(Point cell, NeoGridBody mover = null)
    {
        bool open = (mover?.Passable is { } passable) ? (InBounds(cell) && passable(cell)) : !IsBlocked(cell);
        if (!open) return false;
        if (mover is { Solid: false }) return true;

        NeoGridBody occupant = GetOccupant(cell);
        return occupant is null || occupant == mover;
    }

    /// <summary>Moves a body to any cell it can enter (it doesn't have to be next to it). Raises <see cref="OnEntered"/> or <see cref="OnBumped"/>.</summary>
    public bool TryMove(NeoGridBody body, Point to)
    {
        ArgumentNullException.ThrowIfNull(body);
        
        if (body.Grid != this) 
            throw new InvalidOperationException($"'{body.ParentObject?.Name}' belongs to a different grid");

        if (!CanEnter(to, body))
        {
            body.OnBumped?.Invoke(to);
            OnBumped?.Invoke(body, to);
            return false;
        }

        Point from = body.Cell;
        Place(body, to);
        body.StartGlide();
        body.OnMoved?.Invoke(from, to);
        OnEntered?.Invoke(body, from, to);
        return true;
    }

    internal void Join(NeoGridBody body)
    {
        if (body.Solid && 
            _solidBodies.TryGetValue(body.Cell, out NeoGridBody other) && 
            other != body)
            throw new InvalidOperationException($"'{body.ParentObject.Name}' and '{other.ParentObject.Name}' both start on cell {body.Cell}");

        if (!_bodies.Contains(body)) _bodies.Add(body);
        if (body.Solid) _solidBodies[body.Cell] = body;
    }

    internal void Remove(NeoGridBody body)
    {
        _bodies.Remove(body);
        if (_solidBodies.TryGetValue(body.Cell, out NeoGridBody current) && current == body) _solidBodies.Remove(body.Cell);
    }

    // swaps the body's cell in the occupancy table; no checks, no events (TryMove and Teleport do those)
    internal void Place(NeoGridBody body, Point to)
    {
        if (body.Solid && _solidBodies.TryGetValue(body.Cell, out NeoGridBody current) && current == body) _solidBodies.Remove(body.Cell);
        body.SetCell(to);
        if (body.Solid) _solidBodies[to] = body;
    }


    public List<Point> FindPath(Point from, Point goal, int maxLength = int.MaxValue, NeoGridBody mover = null, IReadOnlyList<Point> directions = null) =>
        NeoGridSearch.FindPath(from, goal, cell => CanEnter(cell, mover), maxLength, directions);

    public Dictionary<Point, int> Reachable(Point from, int maxSteps = int.MaxValue, NeoGridBody mover = null, IReadOnlyList<Point> directions = null) =>
        NeoGridSearch.Reachable(from, cell => CanEnter(cell, mover), maxSteps, directions);

    public bool LineOfSight(Point a, Point b) => NeoGridSearch.LineOfSight(a, b, cell => !IsBlocked(cell));

    public Point ChaseStep(Point from, Point to, NeoGridBody mover = null) =>
        NeoGridSearch.ChaseStep(from, to, cell => CanEnter(cell, mover));

    /// <summary>Spawns a prefab centered on a cell and tracks it (so a spawned wall blocks right away).</summary>
    public NeoObject Spawn(NeoPrefabLibrary library, string prefab, Point cell)
    {
        ArgumentNullException.ThrowIfNull(library);
        NeoObject spawned = library.Spawn(ParentWorld, prefab, CellToWorld(cell));
        Track(spawned);
        return spawned;
    }
}
