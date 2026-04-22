using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pure data model for the Match-3 board. No Unity-specific rendering —
/// only grid state and manipulation. Coordinates: (0,0) is bottom-left.
/// </summary>
public class Board
{
    public int Width { get; }
    public int Height { get; }
    public int TileTypeCount { get; }

    private readonly TileType[,] grid;

    public Board(int width, int height, int tileTypeCount)
    {
        Width = width;
        Height = height;
        TileTypeCount = Mathf.Max(4, tileTypeCount);
        grid = new TileType[width, height];
    }

    // --- Accessors ---

    public TileType GetTile(int x, int y) => IsInBounds(x, y) ? grid[x, y] : TileType.Empty;

    public void SetTile(int x, int y, TileType type)
    {
        if (IsInBounds(x, y))
            grid[x, y] = type;
    }

    public bool IsInBounds(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    // --- Swap ---

    public void Swap(Vector2Int a, Vector2Int b)
    {
        (grid[a.x, a.y], grid[b.x, b.y]) = (grid[b.x, b.y], grid[a.x, a.y]);
    }

    public bool AreAdjacent(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return (dx + dy) == 1;
    }

    // --- Board generation ---

    /// <summary>
    /// Fills the board with random tiles, guaranteeing no pre-existing matches.
    /// Uses a constraint-based approach: for each cell, exclude types that would
    /// create a horizontal or vertical match of 3.
    /// </summary>
    public void GenerateNoMatches()
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                var forbidden = new HashSet<TileType>();

                // Check two tiles to the left
                if (x >= 2 && grid[x - 1, y] == grid[x - 2, y])
                    forbidden.Add(grid[x - 1, y]);

                // Check two tiles below
                if (y >= 2 && grid[x, y - 1] == grid[x, y - 2])
                    forbidden.Add(grid[x, y - 1]);

                grid[x, y] = RandomTypeExcluding(forbidden);
            }
        }
    }

    /// <summary>
    /// Picks a random tile type not in the forbidden set.
    /// </summary>
    private TileType RandomTypeExcluding(HashSet<TileType> forbidden)
    {
        // Build list of allowed types
        var allowed = new List<TileType>();
        for (int i = 0; i < TileTypeCount; i++)
        {
            var t = (TileType)i;
            if (!forbidden.Contains(t))
                allowed.Add(t);
        }

        return allowed[Random.Range(0, allowed.Count)];
    }

    /// <summary>
    /// Returns a random valid tile type for this board.
    /// </summary>
    public TileType RandomType() => (TileType)Random.Range(0, TileTypeCount);

    // --- Gravity / Collapse ---

    /// <summary>
    /// Collapses empty cells by moving tiles down. Returns a list of moves
    /// (from -> to) so the view layer can animate them.
    /// </summary>
    public List<TileMove> CollapseColumns()
    {
        var moves = new List<TileMove>();

        for (int x = 0; x < Width; x++)
        {
            int writeY = 0;
            for (int readY = 0; readY < Height; readY++)
            {
                if (grid[x, readY] != TileType.Empty)
                {
                    if (readY != writeY)
                    {
                        grid[x, writeY] = grid[x, readY];
                        grid[x, readY] = TileType.Empty;
                        moves.Add(new TileMove(new Vector2Int(x, readY), new Vector2Int(x, writeY)));
                    }
                    writeY++;
                }
            }
        }

        return moves;
    }

    /// <summary>
    /// Fills empty cells at the top of each column with new random tiles.
    /// Returns spawn info so the view can create and animate new tiles.
    /// </summary>
    public List<TileSpawn> FillEmptyCells()
    {
        var spawns = new List<TileSpawn>();

        for (int x = 0; x < Width; x++)
        {
            // Count empty cells from top to determine spawn offset
            int emptyCount = 0;
            for (int y = Height - 1; y >= 0; y--)
            {
                if (grid[x, y] == TileType.Empty)
                    emptyCount++;
            }

            // Fill from bottom-most empty going up
            int spawnIndex = 0;
            for (int y = 0; y < Height; y++)
            {
                if (grid[x, y] == TileType.Empty)
                {
                    TileType newType = RandomType();
                    grid[x, y] = newType;
                    // spawnFromY: the position above the board the tile "falls from"
                    int spawnFromY = Height + (emptyCount - 1 - spawnIndex);
                    spawns.Add(new TileSpawn(new Vector2Int(x, y), newType, spawnFromY));
                    spawnIndex++;
                }
            }
        }

        return spawns;
    }

    /// <summary>
    /// Creates a deep copy of the current board state.
    /// </summary>
    public Board Clone()
    {
        var clone = new Board(Width, Height, TileTypeCount);
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                clone.grid[x, y] = grid[x, y];
        return clone;
    }

    public void ClearCells(List<Vector2Int> cells)
    {
        foreach (var pos in cells)
            grid[pos.x, pos.y] = TileType.Empty;
    }

    // --- Debug ---

    public string DebugString()
    {
        var sb = new System.Text.StringBuilder();
        for (int y = Height - 1; y >= 0; y--)
        {
            for (int x = 0; x < Width; x++)
            {
                int val = (int)grid[x, y];
                sb.Append(val >= 0 ? val.ToString() : ".");
                sb.Append(" ");
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }
}

/// <summary>
/// Describes a tile moving from one cell to another (used for gravity).
/// </summary>
public struct TileMove
{
    public Vector2Int From;
    public Vector2Int To;
    public TileMove(Vector2Int from, Vector2Int to) { From = from; To = to; }
}

/// <summary>
/// Describes a new tile spawned to fill an empty cell.
/// </summary>
public struct TileSpawn
{
    public Vector2Int Position;
    public TileType Type;
    public int SpawnFromY; // Y position above the board to animate falling from
    public TileSpawn(Vector2Int pos, TileType type, int spawnFromY)
    {
        Position = pos;
        Type = type;
        SpawnFromY = spawnFromY;
    }
}
