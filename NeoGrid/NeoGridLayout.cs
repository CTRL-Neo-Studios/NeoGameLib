using System;
using Microsoft.Xna.Framework;
using NeoGameLib.NeoMapping.DurableMap;

namespace NeoGameLib.NeoGrid;

// note to future self:
// just the coordinate system
public sealed class NeoGridLayout
{
    /// <summary>World pixels per cell.</summary>
    public Point CellSize { get; }
    /// <summary>World position of the center of cell (0, 0).</summary>
    public Vector2 Origin { get; }
    /// <summary>Columns x rows. A zero or negative axis means that axis has no bounds.</summary>
    public Point Size { get; }

    public NeoGridLayout(Point cellSize, Point size = default, Vector2 origin = default)
    {
        if (cellSize.X <= 0 || cellSize.Y <= 0) 
            throw new ArgumentOutOfRangeException(nameof(cellSize), "cells need a positive width and height");
        
        CellSize = cellSize;
        Size = size;
        Origin = origin;
    }

    /// <summary>The layout a NeoMap builds with: its cell size and origin, sized to its widest row and tallest layer.</summary>
    public static NeoGridLayout FromMap(NeoMap map)
    {
        int cols = 0, rows = 0;
        
        foreach (NeoMapLayer layer in map.Layers)
        {
            rows = Math.Max(rows, layer.Rows.Count);
            foreach (string row in layer.Rows)
            {
                cols = Math.Max(cols, row.Length);
            }
        }
        
        return new NeoGridLayout(map.CellSize, new Point(cols, rows), map.Origin);
    }

    public Vector2 CellToWorld(Point cell) => Origin + new Vector2(cell.X * CellSize.X, cell.Y * CellSize.Y);

    public Point WorldToCell(Vector2 world) => new(
        (int)MathF.Floor((world.X - Origin.X) / CellSize.X + 0.5f),
        (int)MathF.Floor((world.Y - Origin.Y) / CellSize.Y + 0.5f)
    );

    public Vector2 Snap(Vector2 world) => CellToWorld(WorldToCell(world));

    public Rectangle CellBounds(Point cell)
    {
        Vector2 center = CellToWorld(cell);
        return new Rectangle((int) MathF.Round(center.X - CellSize.X / 2f), 
            (int) MathF.Round(center.Y - CellSize.Y / 2f), 
            CellSize.X, 
            CellSize.Y
        );
    }

    /// <summary>True if the cell is inside Size (always true on an axis with no bounds).</summary>
    public bool InBounds(Point cell) =>
        (Size.X <= 0 || (cell.X >= 0 && cell.X < Size.X)) &&
        (Size.Y <= 0 || (cell.Y >= 0 && cell.Y < Size.Y));
}
