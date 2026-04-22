using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Match3Controller : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private GameConfig config;

    [Header("Scene References")]
    [SerializeField] private UIManager uiManager;
    [SerializeField] private BoardView boardView;
    [SerializeField] private InputHandler inputHandler;
    private Board board;

    private int score;
    private bool isProcessing; // true while the cascade sequence runs

    private void Start()
    {
        uiManager.BindShuffleAction(OnShuffleButtonPressed);

        InitializeGame();
    }

    // --- Initialization ---

    private void InitializeGame()
    {
        // Create the logical board
        board = new Board(config.boardWidth, config.boardHeight, config.TileTypeCount);
        board.GenerateNoMatches();

        // Ensure at least one valid move; reshuffle if needed
        EnsureValidMoves();

        Debug.Log($"[Match3Controller] Board generated ({config.boardWidth}x{config.boardHeight}), " +
                  $"{config.TileTypeCount} tile types.\n{board.DebugString()}");

        boardView.Init(board, config);

        inputHandler.Init(board, boardView);
        inputHandler.OnSwapRequested += OnSwapRequested;

        score = 0;
        uiManager.UpdateScore(score);
        uiManager.SetShuffleInteractable(true);
        UpdatePossibleMovesUI();
    }
   
    // --- Swap handling ---

    private void OnSwapRequested(Vector2Int a, Vector2Int b)
    {
        if (isProcessing) return;
        StartCoroutine(ProcessSwap(a, b));
    }

    private void OnShuffleButtonPressed()
    {
        if (isProcessing) return;
        StartCoroutine(ProcessManualShuffle());
    }

    /// <summary>
    /// Core game loop for a single swap attempt:
    /// 1. Animate swap
    /// 2. Check for matches
    /// 3. If no match → swap back (invalid move)
    /// 4. If match → remove, collapse, fill, cascade
    /// 5. After cascade ends → check for deadlock
    /// </summary>
    private IEnumerator ProcessSwap(Vector2Int a, Vector2Int b)
    {
        isProcessing = true;
        inputHandler.SetInputEnabled(false);
        uiManager.SetShuffleInteractable(false);

        // Step 1: Perform the swap in model and view
        board.Swap(a, b);
        yield return boardView.AnimateSwap(a, b);

        // Step 2: Check for matches
        var matches = MatchFinder.FindAllMatches(board, config.minMatchLength);

        if (matches.Count == 0)
        {
            // No match — swap back
            board.Swap(a, b);
            yield return boardView.AnimateSwap(a, b);
            Debug.Log("[Match3Controller] Invalid swap — no match.");
        }
        else
        {
            // Step 3: Process cascading matches
            int cascadeLevel = 0;

            while (matches.Count > 0)
            {
                // Score this cascade step
                int points = matches.Count * (config.pointsPerTile + cascadeLevel * config.cascadeMultiplierStep);
                score += points;
                uiManager.UpdateScore(score);

                if (cascadeLevel > 0)
                    Debug.Log($"[Match3Controller] Cascade level {cascadeLevel}! +{points} points");

                // Remove matched tiles
                yield return boardView.AnimateRemoveMatches(matches);
                board.ClearCells(new List<Vector2Int>(matches));

                // Gravity: tiles fall down
                var moves = board.CollapseColumns();
                yield return boardView.AnimateFall(moves);

                // Fill empty cells with new tiles
                var spawns = board.FillEmptyCells();
                yield return boardView.AnimateSpawns(spawns);

                // Check for new matches (cascade)
                matches = MatchFinder.FindAllMatches(board, config.minMatchLength);
                cascadeLevel++;
            }

            // Step 4: Check for deadlock after cascade
            if (!MatchFinder.HasValidMove(board, config.minMatchLength))
            {
                Debug.Log("[Match3Controller] No valid moves remaining — reshuffling board.");
                yield return HandleReshuffle();
            }
        }

        isProcessing = false;
        inputHandler.SetInputEnabled(true);
        uiManager.SetShuffleInteractable(true);
        UpdatePossibleMovesUI();
    }

    private IEnumerator ProcessManualShuffle()
    {
        isProcessing = true;
        inputHandler.SetInputEnabled(false);
        uiManager.SetShuffleInteractable(false);

        yield return HandleReshuffle();

        isProcessing = false;
        inputHandler.SetInputEnabled(true);
        uiManager.SetShuffleInteractable(true);
        UpdatePossibleMovesUI();
    }

    // --- Deadlock / Reshuffle ---

    /// <summary>
    /// Reshuffles the board until it has no matches and at least one valid move.
    /// </summary>
    private IEnumerator HandleReshuffle()
    {
        uiManager.ShowMessage("No moves! Reshuffling...");

        yield return new WaitForSeconds(0.8f);

        board.GenerateNoMatches();
        EnsureValidMoves();

        boardView.RebuildAllTiles();

        Debug.Log($"[Match3Controller] Board reshuffled.\n{board.DebugString()}");

        yield return new WaitForSeconds(0.3f);
        uiManager.HideMessage();
        UpdatePossibleMovesUI();
    }

    /// <summary>
    /// Repeatedly regenerates the board until a valid move exists.
    /// This is called during initial generation and reshuffle.
    /// </summary>
    private void EnsureValidMoves()
    {
        int attempts = 0;
        while (!MatchFinder.HasValidMove(board, config.minMatchLength))
        {
            board.GenerateNoMatches();
            attempts++;
            if (attempts == config.maxReshuffleAttempts)
            {
                Debug.LogWarning("[Match3Controller] Finding a playable board is taking longer than expected. " +
                                 "Continuing generation until a valid move is found.");
            }
        }

        if (attempts > 0)
            Debug.Log($"[Match3Controller] Board regenerated {attempts} time(s) to ensure valid moves.");
    }

    private void UpdatePossibleMovesUI()
    {
        if (uiManager == null || board == null) return;

        int possibleMoves = MatchFinder.CountValidMoves(board, config.minMatchLength);
        uiManager.UpdatePossibleMoves(possibleMoves);
    }
}

