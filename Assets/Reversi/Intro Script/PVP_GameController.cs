using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PVP_GameController : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField] private BoardManager boardManager; // <<< Dùng BoardManager mới
    [SerializeField] private UIManager uiManager;
    [SerializeField] private EffectManager effectManager;
    // <<< Xóa HistoryManager >>>
    [SerializeField] private GameOverManager gameOverManager;
    [SerializeField] private TurnIndicatorEffect turnIndicatorEffect; // <<< Dùng bản có SetInitialRestingState

    [Header("UI Panels & Objects")]
    [SerializeField] private GameObject gameplayUIPanel;

    [Header("UI Buttons")]
    // <<< Xóa undoButton >>>
    [SerializeField] private Button restartButton;
    [SerializeField] private Button backButton;

    [Header("Game Logic Variables")]
    private int currentPlayer = BoardManager.BLACK; private bool canClick = false; private bool gameOver = false; private bool isIntroAnimationComplete = false; private List<Vector2Int> currentValidMoves = new List<Vector2Int>();
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource; [SerializeField] private AudioClip placeSoundBlack; [SerializeField] private AudioClip placeSoundWhite;

    void Start()
    {
        if (gameplayUIPanel != null) gameplayUIPanel.SetActive(false); else Debug.LogError("GameplayUIPanel missing!");
        if (gameOverManager != null) { gameOverManager.Initialize(); } else { Debug.LogError("GameOverManager missing!"); }
        InitializeGame();
        // <<< Xóa listener Undo >>>
        if (restartButton != null) { restartButton.onClick.AddListener(HandleRestartInput); } else { Debug.LogError("Restart Button missing!"); }
        if (backButton != null) { backButton.onClick.AddListener(HandleBackButton); } else { Debug.LogError("Back Button missing!"); }
        if (turnIndicatorEffect == null) { Debug.LogError("TurnIndicatorEffect missing!");}
    }

     void OnDestroy() { /* ... Hủy listener Restart, Back ... */ if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestartInput); if (backButton != null) backButton.onClick.RemoveListener(HandleBackButton); }


    void InitializeGame() {
         Debug.Log("----- Initializing PVP Game Logic -----"); isIntroAnimationComplete = false; gameOver = false; canClick = false;
         // <<< Gọi InitializeBoard với tham số cho PVP >>>
         boardManager.InitializeBoard(false, 0); // isPVE=false, startingPlayer=0 (Black)
         // <<< Xóa HistoryManager >>>
         currentPlayer = BoardManager.BLACK; UpdateScores(); effectManager.RedrawBoardFromState(boardManager.GetBoardState());
         HideTurnIndicator(); Debug.Log("PVP Game initialized. Waiting for intro animation.");
    }

    // Hàm được gọi bởi PVP_IntroAnimation
    public void OnIntroAnimationComplete() {
        Debug.Log("PVP_GameController notified: Intro Complete."); isIntroAnimationComplete = true;
        // <<< Vẫn gọi SetInitialRestingState >>>
         if (turnIndicatorEffect != null) { StartCoroutine(turnIndicatorEffect.SetInitialRestingState()); } else { Debug.LogError("Cannot set initial resting state!"); }
        if (gameplayUIPanel != null) { gameplayUIPanel.SetActive(true); Debug.Log("Gameplay UI Panel Activated."); }
        if (gameOver) return;
        StartCoroutine(StartFirstTurnAfterDelayPVP()); // <<< Chờ state được đọc
    }

    IEnumerator StartFirstTurnAfterDelayPVP() { yield return null; yield return null; if (!gameOver) { PrepareTurn(); } } // Chờ

    // ... (PrepareTurn, CanPlayerClick, OnCellClicked giữ nguyên như Response #83) ...
     void PrepareTurn() { if (gameOver) return; string playerColor = (currentPlayer == BoardManager.BLACK) ? "Black" : "White"; Debug.Log($"Preparing turn for Player: {playerColor}"); if (isIntroAnimationComplete) { ShowTurnIndicator(); } currentValidMoves = boardManager.GetValidMoves(currentPlayer); if (currentValidMoves.Count > 0) { effectManager.ShowHints(currentValidMoves); if (isIntroAnimationComplete) { canClick = true; Debug.Log($"Player {playerColor} has {currentValidMoves.Count} moves. canClick=TRUE."); } } else { Debug.Log($"Player {playerColor} has no valid moves. Skipping turn."); canClick = false; if (isIntroAnimationComplete) StartCoroutine(SkipTurn()); } }
     public bool CanPlayerClick() { return isIntroAnimationComplete && canClick && !gameOver; }
     public void OnCellClicked(string cellName) { if (!CanPlayerClick()) return; int x = int.Parse(cellName[0].ToString()) - 1; int y_val = 0; if (!int.TryParse(cellName.Substring(2), out y_val)) return; int y = y_val - 1; Vector2Int clickedPos = new Vector2Int(x, y); if (currentValidMoves.Contains(clickedPos)) { canClick = false; effectManager.ClearHints(); effectManager.ShowSelection(x,y); StartCoroutine(PlayerTurnProcess(clickedPos)); } else { Debug.Log($"Invalid move {clickedPos}."); } }

    // PlayerTurnProcess (Bỏ SaveState)
    IEnumerator PlayerTurnProcess(Vector2Int move) {
        string playerColor = (currentPlayer == BoardManager.BLACK) ? "Black" : "White"; Debug.Log($"Player {playerColor} plays {move}"); HideTurnIndicator(); List<Vector2Int> flipped = boardManager.PlacePieceAndGetFlips(move.x, move.y, currentPlayer); effectManager.PlaceNewPieceAnimated(move.x, move.y, currentPlayer); PlayPlaceSound(currentPlayer); yield return new WaitForSeconds(0.2f); if (flipped != null && flipped.Count > 0) { foreach(Vector2Int pos in flipped) { effectManager.FlipPieceAnimated(pos.x, pos.y, currentPlayer); yield return new WaitForSeconds(0.05f); } } UpdateScores();
        // <<< Xóa SaveState >>>
        if (CheckGameOver()) { EndGame(); yield break; } SwitchPlayerTurn(); PrepareTurn();
    }

    // ... (SkipTurn, SwitchPlayerTurn, Show/HideTurnIndicator, CheckGameOver, EndGame, UpdateScores, PlayPlaceSound giữ nguyên như Response #83) ...
    IEnumerator SkipTurn() { string skippedPlayerName = (currentPlayer == BoardManager.BLACK) ? "Black" : "White"; Debug.Log($"{skippedPlayerName} turn skipped."); HideTurnIndicator(); yield return new WaitForSeconds(1.5f); SwitchPlayerTurn(); if (CheckGameOver()) { EndGame(); yield break; } PrepareTurn(); }
    void SwitchPlayerTurn() { currentPlayer = (currentPlayer == BoardManager.BLACK) ? BoardManager.WHITE : BoardManager.BLACK; Debug.Log($"--- Turn Switched."); }
    void ShowTurnIndicator() { if (turnIndicatorEffect != null) { if (currentPlayer == BoardManager.BLACK) { turnIndicatorEffect.ShowPlayerTurnIndicator(); } else { turnIndicatorEffect.ShowAITurnIndicator(); } } }
    void HideTurnIndicator() { if (turnIndicatorEffect != null) { turnIndicatorEffect.HidePlayerTurnIndicator(); turnIndicatorEffect.HideAITurnIndicator(); } }
    bool CheckGameOver() { bool bM = boardManager.GetValidMoves(BoardManager.BLACK).Count > 0; bool wM = boardManager.GetValidMoves(BoardManager.WHITE).Count > 0; if (!bM && !wM) return true; int[] sc = boardManager.CountPieces(); return sc[0] + sc[1] >= 64; }
    void EndGame() { if (gameOver) return; gameOver = true; canClick = false; effectManager.ClearHints(); effectManager.ClearSelection(); HideTurnIndicator(); Debug.Log("----- GAME OVER (PVP) -----"); int[] scores = boardManager.CountPieces(); Debug.Log($"Final Score - Black: {scores[0]}, White: {scores[1]}"); if (gameOverManager != null) { gameOverManager.ShowGameOverScreen(scores[0] > scores[1], scores[0] == scores[1], scores[0], scores[1]); } else { Debug.LogError("GameOverManager not assigned!"); } }
    void UpdateScores() { if (uiManager != null) { int[] s = boardManager.CountPieces(); uiManager.UpdateScoreUI(s[0], s[1]); } }
    void PlayPlaceSound(int player) { AudioClip c=null; if(player==BoardManager.BLACK)c=placeSoundBlack; else c=placeSoundWhite; if(c==null) c=placeSoundBlack??placeSoundWhite; if(audioSource!=null && c!=null) audioSource.PlayOneShot(c); }

    // <<< XÓA HOÀN TOÀN HÀM HandleUndoInput >>>

    // HandleRestartInput, HandleBackButton (Gọi SceneFader)
    public void HandleRestartInput() { Debug.Log("Restart button clicked. Fading scene..."); SceneFader.Instance.FadeAndReloadScene(); }
    public void HandleBackButton() { Debug.Log("Back button clicked. Fading scene..."); SceneFader.Instance.FadeAndLoadScene("Reversi Main Menu"); } // <<< Sửa tên Scene Menu nếu cần
}