using UnityEngine;
using UnityEngine.UI;

public class UIController : MonoBehaviour
{
    [Header("Player Side")]
    [SerializeField] private Text _playerScoreText;
    [SerializeField] private Button _undoButton;

    [Header("AI Side")]
    [SerializeField] private Text _aiScoreText;
    [SerializeField] private GameObject _gameOverPanel;
    [SerializeField] private Text _resultText;

    void Start() => _undoButton.onClick.AddListener(OnUndoClicked);

    public void UpdateScores(int playerScore, int aiScore)
    {
        _playerScoreText.text = playerScore.ToString();
        _aiScoreText.text = aiScore.ToString();
    }

    public void ShowGameOver(bool playerWins)
    {
        _gameOverPanel.SetActive(true);
        _resultText.text = playerWins ? "Player Wins!" : "AI Wins!";
    }

    private void OnUndoClicked()
    {
        // Thêm logic undo tại đây
        Debug.Log("Undo button clicked");
    }
}