using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the visual grid of tiles. Translates between grid coordinates
/// and world positions, creates/destroys TileView instances, and
/// orchestrates tile animations.
/// </summary>
public class BoardView : MonoBehaviour
{
    [SerializeField] private TileView tilePrefab;

    private GameConfig config;
    private Board board;

    private readonly float cellSize = 1f;
    private Vector3 boardOrigin; // world position of cell (0,0)
    private TileView[,] tileViews;

    public void Init(Board board, GameConfig config)
    {
        this.board = board;
        this.config = config;
        tileViews = new TileView[board.Width, board.Height];

        if (tilePrefab == null)
        {
            Debug.LogWarning("[BoardView] Tile Prefab is not assigned. Board tiles will not be created.", this);
            return;
        }

        // Center the board in the scene
        boardOrigin = new Vector3(
            -(board.Width - 1) * cellSize * 0.5f,
            -(board.Height - 1) * cellSize * 0.5f,
            0f
        );

        CreateAllTiles();
    }

    // --- Coordinate conversion ---

    public Vector3 GridToWorld(int x, int y)
    {
        return boardOrigin + new Vector3(x * cellSize, y * cellSize, 0f);
    }

    public Vector3 GridToWorld(Vector2Int pos) => GridToWorld(pos.x, pos.y);

    /// <summary>
    /// Converts a world position to the nearest grid coordinate.
    /// Returns (-1,-1) if out of bounds.
    /// </summary>
    public Vector2Int WorldToGrid(Vector3 worldPos)
    {
        Vector3 local = worldPos - boardOrigin;
        int x = Mathf.RoundToInt(local.x / cellSize);
        int y = Mathf.RoundToInt(local.y / cellSize);
        if (board.IsInBounds(x, y))
            return new Vector2Int(x, y);
        return new Vector2Int(-1, -1);
    }

    // --- Tile management ---

    private void CreateAllTiles()
    {
        for (int x = 0; x < board.Width; x++)
        {
            for (int y = 0; y < board.Height; y++)
            {
                CreateTileAt(x, y);
            }
        }
    }

    private TileView CreateTileAt(int x, int y)
    {
        TileType type = board.GetTile(x, y);
        if (type == TileType.Empty) return null;

        var view = CreateTileViewInstance($"Tile_{x}_{y}", GridToWorld(x, y));
        view.Init(new Vector2Int(x, y), GetSpriteForType(type), cellSize);
        tileViews[x, y] = view;
        return view;
    }

    public TileView GetTileView(int x, int y) => tileViews[x, y];
    public TileView GetTileView(Vector2Int pos) => tileViews[pos.x, pos.y];

    private Sprite GetSpriteForType(TileType type)
    {
        int index = (int)type;
        if (index >= 0 && index < config.tileSprites.Length)
            return config.tileSprites[index];
        return null;
    }

    // --- Animation sequences ---

    /// <summary>
    /// Animates swapping two tile views. Duration is per the config.
    /// </summary>
    public IEnumerator AnimateSwap(Vector2Int a, Vector2Int b)
    {
        var viewA = tileViews[a.x, a.y];
        var viewB = tileViews[b.x, b.y];

        if (viewA == null || viewB == null) yield break;

        // Bring swapped tiles to front during animation
        viewA.SetSortingOrder(10);
        viewB.SetSortingOrder(10);

        Vector3 posA = GridToWorld(a);
        Vector3 posB = GridToWorld(b);

        viewA.AnimateMoveTo(posB, config.swapDuration);
        viewB.AnimateMoveTo(posA, config.swapDuration);

        yield return new WaitForSeconds(config.swapDuration);

        viewA.SetSortingOrder(0);
        viewB.SetSortingOrder(0);

        // Update the view grid to reflect swapped positions
        viewA.SetGridPosition(b);
        viewB.SetGridPosition(a);
        tileViews[a.x, a.y] = viewB;
        tileViews[b.x, b.y] = viewA;
    }

    /// <summary>
    /// Animates removal of matched tiles (shrink to zero then destroy).
    /// </summary>
    public IEnumerator AnimateRemoveMatches(HashSet<Vector2Int> matched)
    {
        foreach (var pos in matched)
        {
            var view = tileViews[pos.x, pos.y];
            if (view != null)
            {
                view.AnimateRemove(config.matchClearDelay);
                tileViews[pos.x, pos.y] = null;
            }
        }

        yield return new WaitForSeconds(config.matchClearDelay + 0.05f);
    }

    /// <summary>
    /// Animates tiles falling down after matches are cleared.
    /// </summary>
    public IEnumerator AnimateFall(List<TileMove> moves)
    {
        if (moves.Count == 0) yield break;

        float maxDistance = 0f;

        foreach (var move in moves)
        {
            var view = tileViews[move.From.x, move.From.y];
            if (view == null) continue;

            float distance = Mathf.Abs(move.From.y - move.To.y);
            maxDistance = Mathf.Max(maxDistance, distance);

            float duration = distance / config.fallSpeed;
            view.AnimateMoveTo(GridToWorld(move.To), duration);
            view.SetGridPosition(move.To);

            tileViews[move.To.x, move.To.y] = view;
            if (move.From != move.To)
                tileViews[move.From.x, move.From.y] = null;
        }

        float maxDuration = maxDistance / config.fallSpeed;
        yield return new WaitForSeconds(maxDuration + 0.02f);
    }

    /// <summary>
    /// Creates and animates new tiles spawning from above the board.
    /// </summary>
    public IEnumerator AnimateSpawns(List<TileSpawn> spawns)
    {
        if (spawns.Count == 0) yield break;

        float maxDistance = 0f;

        foreach (var spawn in spawns)
        {
            var view = CreateTileViewInstance(
                $"Tile_{spawn.Position.x}_{spawn.Position.y}",
                GridToWorld(spawn.Position.x, spawn.SpawnFromY));
            view.Init(spawn.Position, GetSpriteForType(spawn.Type), cellSize);
            tileViews[spawn.Position.x, spawn.Position.y] = view;

            float distance = spawn.SpawnFromY - spawn.Position.y;
            maxDistance = Mathf.Max(maxDistance, distance);

            float duration = distance / config.fallSpeed;
            view.AnimateMoveTo(GridToWorld(spawn.Position), duration);
        }

        float maxDuration = maxDistance / config.fallSpeed;
        yield return new WaitForSeconds(maxDuration + 0.02f);
    }

    /// <summary>
    /// Highlights a selected tile with a slight scale-up.
    /// </summary>
    public void SetTileHighlight(Vector2Int pos, bool highlighted)
    {
        var view = tileViews[pos.x, pos.y];
        if (view == null) return;

        view.SetHighlight(highlighted);
    }

    /// <summary>
    /// Destroys all existing tile views and recreates them from the board model.
    /// Used after a reshuffle.
    /// </summary>
    public void RebuildAllTiles()
    {
        for (int x = 0; x < board.Width; x++)
        {
            for (int y = 0; y < board.Height; y++)
            {
                if (tileViews[x, y] != null)
                {
                    Destroy(tileViews[x, y].gameObject);
                    tileViews[x, y] = null;
                }
            }
        }

        CreateAllTiles();
    }

    private TileView CreateTileViewInstance(string tileName, Vector3 worldPosition)
    {
        if (tilePrefab == null)
            return null;

        TileView view = Instantiate(tilePrefab, transform);

        view.name = tileName;
        view.transform.position = worldPosition;
        return view;
    }
}
