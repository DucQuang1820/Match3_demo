using System.Collections;
using UnityEngine;

/// <summary>
/// Visual representation of a single tile. Handles its own animations
/// (move, scale, fade). Created and managed by BoardView.
/// Uses coroutines for animation to avoid external dependencies.
/// </summary>
public class TileView : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Vector2Int gridPosition;
    private Vector3 baseScale;

    public Vector2Int GridPosition => gridPosition;
    public Vector3 BaseScale => baseScale;

    public void Init(Vector2Int pos, Sprite sprite, float cellSize)
    {
        gridPosition = pos;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
            spriteRenderer = gameObject.AddComponent<SpriteRenderer>();

        // Use the assigned sprite, or fall back to a generated square
        spriteRenderer.sprite = sprite != null ? sprite : CreateSquareSprite();
        spriteRenderer.color = Color.white;

        // Scale so the sprite fits the cell with a small gap.
        // Divides by the sprite's world-size so any resolution works.
        float pixelsPerUnit = spriteRenderer.sprite.pixelsPerUnit;
        float spriteWorldSize = spriteRenderer.sprite.rect.width / pixelsPerUnit;
        float scale = (cellSize * 0.9f) / spriteWorldSize;
        baseScale = new Vector3(scale, scale, 1f);
        transform.localScale = baseScale;
    }

    public void SetGridPosition(Vector2Int pos) => gridPosition = pos;

    public void SetSortingOrder(int order)
    {
        if (spriteRenderer != null)
            spriteRenderer.sortingOrder = order;
    }

    public void SetHighlight(bool highlighted)
    {
        float multiplier = highlighted ? 1.15f : 1f;
        transform.localScale = baseScale * multiplier;
    }

    // --- Animations (coroutine-based) ---

    /// <summary>
    /// Smoothly moves the tile to a world position with ease-out.
    /// </summary>
    public Coroutine AnimateMoveTo(Vector3 targetPos, float duration)
    {
        return StartCoroutine(MoveRoutine(targetPos, duration));
    }

    private IEnumerator MoveRoutine(Vector3 target, float duration)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Ease out quad: t * (2 - t)
            float eased = t * (2f - t);
            transform.position = Vector3.Lerp(start, target, eased);
            yield return null;
        }
        transform.position = target;
    }

    /// <summary>
    /// Plays a shrink removal animation, then destroys the GameObject.
    /// </summary>
    public Coroutine AnimateRemove(float duration)
    {
        return StartCoroutine(RemoveRoutine(duration));
    }

    private IEnumerator RemoveRoutine(float duration)
    {
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Ease in: accelerate the shrink
            float eased = t * t;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, eased);
            yield return null;
        }
        Destroy(gameObject);
    }

    /// <summary>
    /// Pop-in spawn animation (scale from 0 to target with overshoot).
    /// </summary>
    public Coroutine AnimateSpawn(float duration)
    {
        return StartCoroutine(SpawnRoutine(duration));
    }

    private IEnumerator SpawnRoutine(float duration)
    {
        Vector3 targetScale = baseScale == Vector3.zero ? transform.localScale : baseScale;
        transform.localScale = Vector3.zero;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Ease out back: slight overshoot for a "pop" feel
            float overshoot = 1.7f;
            float eased = 1f + (t - 1f) * (t - 1f) * ((overshoot + 1f) * (t - 1f) + overshoot);
            transform.localScale = targetScale * eased;
            yield return null;
        }
        transform.localScale = targetScale;
    }

    // --- Sprite creation ---

    /// <summary>
    /// Creates a simple white rounded-square sprite at runtime.
    /// Cached statically so only one texture is ever created.
    /// </summary>
    private static Sprite cachedSquareSprite;

    private static Sprite CreateSquareSprite()
    {
        if (cachedSquareSprite != null) return cachedSquareSprite;

        int size = 64;
        var pixels = new Color[size * size];

        // Fill white, then carve rounded corners
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = Color.white;

        int r = 10; // corner radius
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                int cx = px < r ? r - px : (px >= size - r ? px - (size - r - 1) : 0);
                int cy = py < r ? r - py : (py >= size - r ? py - (size - r - 1) : 0);
                if (cx * cx + cy * cy > r * r)
                    pixels[py * size + px] = Color.clear;
            }
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;

        cachedSquareSprite = Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        return cachedSquareSprite;
    }
}
