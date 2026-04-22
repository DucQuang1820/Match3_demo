using System;
using UnityEngine;

/// <summary>
/// Handles player input: tap/click to select a tile, then tap/click an adjacent tile to swap.
/// Normalizes both touch and mouse input into the same selection flow.
/// </summary>
public class InputHandler : MonoBehaviour
{
    private BoardView boardView;
    private Board board;
    private bool inputEnabled = true;

    private Vector2Int? selectedTile = null;

    /// <summary>
    /// Fired when the player completes a swap gesture (selects two adjacent tiles).
    /// </summary>
    public event Action<Vector2Int, Vector2Int> OnSwapRequested;

    private Camera mainCamera;

    public void Init(Board board, BoardView boardView)
    {
        this.board = board;
        this.boardView = boardView;
        mainCamera = Camera.main;
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        if (!enabled)
            ClearSelection();
    }

    private void Update()
    {
        if (!inputEnabled || mainCamera == null) return;

        if (TryGetPointerDownPosition(out Vector3 screenPos))
        {
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(screenPos);
            worldPos.z = 0f;

            Vector2Int gridPos = boardView.WorldToGrid(worldPos);

            if (gridPos.x < 0 || gridPos.y < 0) // clicked outside the board
            {
                ClearSelection();
                return;
            }

            HandleTileClick(gridPos);
        }
    }

    private bool TryGetPointerDownPosition(out Vector3 screenPos)
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                screenPos = touch.position;
                return true;
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            screenPos = Input.mousePosition;
            return true;
        }

        screenPos = default;
        return false;
    }

    private void HandleTileClick(Vector2Int pos)
    {
        if (selectedTile == null)
        {
            // First selection
            selectedTile = pos;
            boardView.SetTileHighlight(pos, true);
        }
        else if (selectedTile.Value == pos)
        {
            // Clicked same tile — deselect
            ClearSelection();
        }
        else if (board.AreAdjacent(selectedTile.Value, pos))
        {
            // Adjacent tile clicked — attempt swap
            Vector2Int from = selectedTile.Value;
            ClearSelection();
            OnSwapRequested?.Invoke(from, pos);
        }
        else
        {
            // Non-adjacent tile — change selection
            boardView.SetTileHighlight(selectedTile.Value, false);
            selectedTile = pos;
            boardView.SetTileHighlight(pos, true);
        }
    }

    private void ClearSelection()
    {
        if (selectedTile != null)
        {
            boardView.SetTileHighlight(selectedTile.Value, false);
            selectedTile = null;
        }
    }
}
