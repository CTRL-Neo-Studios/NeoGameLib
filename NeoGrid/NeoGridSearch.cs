using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace NeoGameLib.NeoGrid;

public static class NeoGridSearch
{
    
    public static List<Point> FindPath(Point from, Point goal, Func<Point, bool> passable, int maxLength = int.MaxValue, IReadOnlyList<Point> directions = null)
    {
        ArgumentNullException.ThrowIfNull(passable);
        if (from == goal) return new List<Point>();
        directions ??= NeoGridMath.Four;

        Dictionary<Point, Point> cameFrom = new() { [from] = from };
        Queue<(Point Cell, int Length)> open = new();
        open.Enqueue((from, 0));

        while (open.TryDequeue(out (Point Cell, int Length) next))
        {
            if (next.Length >= maxLength) continue;

            foreach (Point step in directions)
            {
                Point cell = next.Cell + step;
                if (cameFrom.ContainsKey(cell)) continue;
                if (cell != goal && !passable(cell)) continue;

                cameFrom[cell] = next.Cell;
                if (cell == goal) return Unwind(cameFrom, from, goal);
                open.Enqueue((cell, next.Length + 1));
            }
        }
        return null;
    }
    
    public static Dictionary<Point, int> Reachable(Point from, Func<Point, bool> passable, int maxSteps = int.MaxValue, IReadOnlyList<Point> directions = null)
    {
        ArgumentNullException.ThrowIfNull(passable);
        directions ??= NeoGridMath.Four;

        Dictionary<Point, int> distance = new() { [from] = 0 };
        Queue<Point> open = new();
        open.Enqueue(from);

        while (open.TryDequeue(out Point cell))
        {
            if (distance[cell] >= maxSteps) continue;
            foreach (Point step in directions)
            {
                Point next = cell + step;
                if (distance.ContainsKey(next) || !passable(next)) continue;
                distance[next] = distance[cell] + 1;
                open.Enqueue(next);
            }
        }
        return distance;
    }

    public static bool LineOfSight(Point a, Point b, Func<Point, bool> clear)
    {
        ArgumentNullException.ThrowIfNull(clear);
        foreach (Point cell in Between(a, b))
            if (!clear(cell)) return false;
        return true;
    }

    /// <summary>The cells on the straight line from a to b, not counting either end (Bresenham).</summary>
    public static IEnumerable<Point> Between(Point a, Point b)
    {
        int dx = Math.Abs(b.X - a.X), dy = -Math.Abs(b.Y - a.Y);
        int sx = Math.Sign(b.X - a.X), sy = Math.Sign(b.Y - a.Y);
        int error = dx + dy;
        Point cell = a;

        while (true)
        {
            int doubled = 2 * error;
            if (doubled >= dy) { error += dy; cell.X += sx; }
            if (doubled <= dx) { error += dx; cell.Y += sy; }
            if (cell == b) yield break;
            yield return cell;
        }
    }

     public static Point ChaseStep(Point from, Point to, Func<Point, bool> passable)
    {
        ArgumentNullException.ThrowIfNull(passable);
        Point d = to - from;
        Point sideways = new(Math.Sign(d.X), 0), upDown = new(0, Math.Sign(d.Y));

        foreach (Point step in Math.Abs(d.X) >= Math.Abs(d.Y) ? new[] { sideways, upDown } : new[] { upDown, sideways })
        {
            Point next = from + step;
            if (step != Point.Zero && (next == to || passable(next))) return next;
        }
        return from;
    }

    private static List<Point> Unwind(Dictionary<Point, Point> cameFrom, Point from, Point goal)
    {
        List<Point> path = new();
        for (Point cell = goal; cell != from; cell = cameFrom[cell]) path.Add(cell);
        path.Reverse();
        return path;
    }
}
