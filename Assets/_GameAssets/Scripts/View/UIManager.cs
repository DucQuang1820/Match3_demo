using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("HUD References")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text possibleMovesText;
    [SerializeField] private Button shuffleButton;
    [SerializeField] private TMP_Text messageText;

    private Action onShuffleRequested;

    private void Awake()
    {
        if (shuffleButton != null)
            shuffleButton.onClick.AddListener(HandleShuffleClicked);

        if (messageText != null)
            messageText.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (shuffleButton != null)
            shuffleButton.onClick.RemoveListener(HandleShuffleClicked);
    }

    public void BindShuffleAction(Action callback)
    {
        onShuffleRequested = callback;
    }

    public void UpdateScore(int score)
    {
        if (scoreText != null)
            scoreText.text = $"Score: {score}";
    }

    public void UpdatePossibleMoves(int moves)
    {
        if (possibleMovesText != null)
            possibleMovesText.text = $"Possible Moves: {moves}";
    }

    public void SetShuffleInteractable(bool interactable)
    {
        if (shuffleButton != null)
            shuffleButton.interactable = interactable;
    }

    public void ShowMessage(string text)
    {
        if (messageText == null) return;

        messageText.gameObject.SetActive(true);
        messageText.text = text;
    }

    public void HideMessage()
    {
        if (messageText != null)
            messageText.gameObject.SetActive(false);
    }

    private void HandleShuffleClicked()
    {
        onShuffleRequested?.Invoke();
    }
}
