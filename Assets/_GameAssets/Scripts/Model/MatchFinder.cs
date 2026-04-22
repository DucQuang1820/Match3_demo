using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stateless utility that detects matches and valid moves on a Board.
/// Separated from Board to keep responsibilities clear.
/// </summary>
public static class MatchFinder
{
    /// <summary>
    /// Finds all horizontal and vertical matches of minLength or more.
    /// Returns a set of all matched cell positions.
    /// </summary>
    public static HashSet<Vector2Int> FindAllMatches(Board board, int minLength = 3)
    {
        var matched = new HashSet<Vector2Int>();

        // Horizontal matches
        for (int y = 0; y < board.Height; y++)
        {
            int runStart = 0;
            for (int x = 1; x <= board.Width; x++)
            {
                bool sameType = x < board.Width
                    && board.GetTile(x, y) != TileType.Empty
                    && board.GetTile(x, y) == board.GetTile(runStart, y);

                if (!sameType)
                {
                    int runLength = x - runStart;
                    if (runLength >= minLength && board.GetTile(runStart, y) != TileType.Empty)
                    {
                        for (int i = runStart; i < x; i++)
                            matched.Add(new Vector2Int(i, y));
                    }
                    runStart = x;
                }
            }
        }

        // Vertical matches
        for (int x = 0; x < board.Width; x++)
        {
            int runStart = 0;
            for (int y = 1; y <= board.Height; y++)
            {
                bool sameType = y < board.Height
                    && board.GetTile(x, y) != TileType.Empty
                    && board.GetTile(x, y) == board.GetTile(x, runStart);

                if (!sameType)
                {
                    int runLength = y - runStart;
                    if (runLength >= minLength && board.GetTile(x, runStart) != TileType.Empty)
                    {
                        for (int i = runStart; i < y; i++)
                            matched.Add(new Vector2Int(x, i));
                    }
                    runStart = y;
                }
            }
        }

        return matched;
    }

    /// <summary>
    /// Checks whether any valid swap exists that produces a match.
    /// Operates on a clone to avoid mutating the real board.
    /// </summary>
    public static bool HasValidMove(Board board, int minLength = 3)
    {
        // Only need to check swaps to the right and upward to cover all pairs
        for (int y = 0; y < board.Height; y++)
        {
            for (int x = 0; x < board.Width; x++)
            {
                // Swap right
                if (x + 1 < board.Width)
                {
                    var a = new Vector2Int(x, y);
                    var b = new Vector2Int(x + 1, y);
                    if (SwapCreatesMatch(board, a, b, minLength))
                        return true;
                }

                // Swap up
                if (y + 1 < board.Height)
                {
                    var a = new Vector2Int(x, y);
                    var b = new Vector2Int(x, y + 1);
                    if (SwapCreatesMatch(board, a, b, minLength))
                        return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Counts all valid adjacent swaps that would create a match.
    /// </summary>
    public static int CountValidMoves(Board board, int minLength = 3)
    {
        int count = 0;

        for (int y = 0; y < board.Height; y++)
        {
            for (int x = 0; x < board.Width; x++)
            {
                if (x + 1 < board.Width)
                {
                    var a = new Vector2Int(x, y);
                    var b = new Vector2Int(x + 1, y);
                    if (SwapCreatesMatch(board, a, b, minLength))
                        count++;
                }

                if (y + 1 < board.Height)
                {
                    var a = new Vector2Int(x, y);
                    var b = new Vector2Int(x, y + 1);
                    if (SwapCreatesMatch(board, a, b, minLength))
                        count++;
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Returns true if swapping positions a and b produces at least one match.
    /// Does not mutate the board — swaps in place and reverts.
    /// </summary>
    public static bool SwapCreatesMatch(Board board, Vector2Int a, Vector2Int b, int minLength = 3)
    {
        board.Swap(a, b);
        bool hasMatch = HasMatchAt(board, a, minLength) || HasMatchAt(board, b, minLength);
        board.Swap(a, b); // revert
        return hasMatch;
    }

    /// <summary>
    /// Checks if the tile at 'pos' participates in a match (horizontal or vertical).
    /// More efficient than FindAllMatches when checking a single position.
    /// </summary>
    private static bool HasMatchAt(Board board, Vector2Int pos, int minLength)
    {
        TileType type = board.GetTile(pos.x, pos.y);
        if (type == TileType.Empty) return false;

        // Count horizontal run through pos
        int hCount = 1;
        for (int x = pos.x - 1; x >= 0 && board.GetTile(x, pos.y) == type; x--) hCount++;
        for (int x = pos.x + 1; x < board.Width && board.GetTile(x, pos.y) == type; x++) hCount++;
        if (hCount >= minLength) return true;

        // Count vertical run through pos
        int vCount = 1;
        for (int y = pos.y - 1; y >= 0 && board.GetTile(pos.x, y) == type; y--) vCount++;
        for (int y = pos.y + 1; y < board.Height && board.GetTile(pos.x, y) == type; y++) vCount++;
        return vCount >= minLength;
    }
}
