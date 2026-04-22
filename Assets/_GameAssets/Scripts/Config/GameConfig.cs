using UnityEngine;

/// <summary>
/// Central configuration for the Match-3 game.
/// Create via Assets > Create > Match3 > GameConfig.
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Match3/GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("Board")]
    [Range(5, 12)] public int boardWidth = 8;
    [Range(5, 12)] public int boardHeight = 8;

    [Header("Tiles")]
    public Sprite[] tileSprites = new Sprite[5];

    [Header("Gameplay")]
    [Min(3)] public int minMatchLength = 3;
    [Min(10)] public int maxReshuffleAttempts = 30;

    [Header("Animation")]
    [Min(0.01f)] public float swapDuration = 0.2f;
    [Min(0.01f)] public float fallSpeed = 8f;
    [Min(0.01f)] public float matchClearDelay = 0.15f;

    [Header("Scoring")]
    public int pointsPerTile = 10;
    public int cascadeMultiplierStep = 5;

    public int TileTypeCount => Mathf.Max(4, tileSprites.Length);
}
