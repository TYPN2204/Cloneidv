using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq; // Thêm using nếu cần log list

public class GameController : MonoBehaviour
{
    [Header("Managers")]
    [SerializeField] private BoardManager boardManager; // Cần bản có InitializeBoard(bool, int)
    [SerializeField] private UIManager uiManager;
    [SerializeField] private AIManager aiManager;
    [SerializeField] private EffectManager effectManager; // Cần bản có Dictionary currentPieces
    [SerializeField] private HistoryManager historyManager; // Cần phiên bản PHỨC TẠP
    [SerializeField] private TurnIndicatorEffect turnIndicatorEffect; // Cần phiên bản có SetInitialRestingState
    [SerializeField] private GameOverManager gameOverManager;

    [Header("UI Panels & Objects")]
    [SerializeField] private GameObject gameplayUIPanel;

    [Header("UI Buttons")]
    [SerializeField] private Button undoButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button backButton;

    [Header("Game Logic Variables")]
    private bool isPlayerTurn = true;
    private bool canClick = false;
    private bool gameOver = false;
    private bool isIntroAnimationComplete = false;
    private bool isAnimating = false; // Cờ animation
    private int currentPlayer;
    private const int playerSide = BoardManager.BLACK;
    private const int aiSide = BoardManager.WHITE;
    private List<Vector2Int> currentValidMoves = new List<Vector2Int>();

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip playerAudioClip;
    [SerializeField] private AudioClip aiAudioClip;

    [Header("Timing Settings")]
    [SerializeField] private float pieceAnimationWaitTime = 0.4f; // Thời gian chờ anim cố định

    void Start()
    {
        if (gameplayUIPanel != null) gameplayUIPanel.SetActive(false);
        else Debug.LogError("GameplayUIPanel not assigned!");

        if (gameOverManager != null) {
             gameOverManager.Initialize();
        } else {
             Debug.LogError("GameOverManager is not assigned in GameController!");
        }

        InitializeGame();

        // Gán Listener
        if (undoButton != null) { undoButton.onClick.AddListener(HandleUndoInput); } else { Debug.LogError("Undo Button not assigned!"); }
        if (restartButton != null) { restartButton.onClick.AddListener(HandleRestartInput); } else { Debug.LogError("Restart Button not assigned!"); }
        if (backButton != null) { backButton.onClick.AddListener(HandleBackInput); } else { Debug.LogError("Back Button not assigned!"); }
        if (turnIndicatorEffect == null) { Debug.LogError("TurnIndicatorEffect not assigned!");}
        if (historyManager == null) { Debug.LogError("HistoryManager not assigned!");}
    }

    void OnDestroy()
    {
        // Hủy Listener
        if (undoButton != null) { undoButton.onClick.RemoveListener(HandleUndoInput); }
        if (restartButton != null) { restartButton.onClick.RemoveListener(HandleRestartInput); }
        if (backButton != null) { backButton.onClick.RemoveListener(HandleBackInput); }
    }

    void InitializeGame()
    {
         Debug.Log("----- Initializing PVE Game Logic -----");
         isIntroAnimationComplete = false;
         gameOver = false;
         canClick = false;
         isAnimating = false; // Reset cờ anim

         // Khởi tạo bàn cờ logic với cấu hình đúng
         int actualStartingPlayer = 0;
         if (GameSettings.Instance != null) {
             aiManager.SetDifficulty(GameSettings.Instance.Difficulty);
             SetTurnBasedOnActualResult(GameSettings.Instance.ActualFirstPlayer);
             actualStartingPlayer = GameSettings.Instance.ActualFirstPlayer;
         } else {
             Debug.LogWarning("GameSettings not found.");
             aiManager.SetDifficulty(0);
             SetTurnBasedOnActualResult(0);
         }
         boardManager.InitializeBoard(true, actualStartingPlayer); // Gọi hàm mới

         historyManager.ClearHistory(); // Xóa history cũ
         currentPlayer = isPlayerTurn ? playerSide : aiSide; // Xác định người chơi lượt đầu
         UpdateScores(); // Tính điểm ban đầu
         effectManager.RedrawBoardFromState(boardManager.GetBoardState()); // Vẽ bàn cờ ban đầu

         // Lưu trạng thái đầu (lưu lượt TRƯỚC lượt đầu tiên) - dùng SaveState phức tạp
         historyManager.SaveState(boardManager.GetBoardState(), !isPlayerTurn, GetScore(BoardManager.WHITE), GetScore(BoardManager.BLACK));

         HideTurnIndicator(); // Ẩn hiệu ứng lượt
         Debug.Log($"PVE Game initialized. Waiting for intro. First turn: {(isPlayerTurn ? "Player (Black)" : "AI (White)")}");
    }

    // Hàm được gọi bởi Reversi1IntroAnimation khi intro hoàn thành
    public void OnIntroAnimationComplete()
    {
        Debug.Log("GameController notified: Intro Animation Complete.");
        isIntroAnimationComplete = true;

        // Gọi SetInitialRestingState để đọc scale/rotation sau intro
         if (turnIndicatorEffect != null) {
             StartCoroutine(turnIndicatorEffect.SetInitialRestingState()); // <<< Gọi bằng StartCoroutine
         } else {
              Debug.LogError("Cannot set initial resting state - TurnIndicatorEffect is null!");
         }

        // Hiển thị UI Gameplay
        if (gameplayUIPanel != null) {
             gameplayUIPanel.SetActive(true);
             Debug.Log("Gameplay UI Panel Activated.");
        }

        // Bắt đầu lượt chơi đầu tiên sau delay nhỏ để SetInitialRestingState chạy
        if (gameOver) return;
        StartCoroutine(StartFirstTurnAfterDelay());
    }

    // Coroutine chờ SetInitialRestingState rồi bắt đầu lượt
    IEnumerator StartFirstTurnAfterDelay() {
        yield return null; // Chờ 1 frame
        yield return null; // Chờ thêm 1 frame
        Debug.Log("Starting first turn after SetInitialRestingState delay.");
        if (!gameOver) {
            if (isPlayerTurn) { StartFirstPlayerTurn(); }
            else { StartFirstAITurn(); }
        }
    }

    // Hàm bắt đầu lượt ĐẦU TIÊN của Player (sau intro)
    void StartFirstPlayerTurn() {
        Debug.Log("Starting First Player Turn (post-intro).");
        PreparePlayerTurn();
    }

    // Hàm bắt đầu lượt ĐẦU TIÊN của AI (sau intro)
    void StartFirstAITurn() {
        Debug.Log("Starting First AI Turn (post-intro).");
        PrepareAITurn();
        ShowTurnIndicator(); // Hiện indicator AI
        StartCoroutine(AITurn()); // Bắt đầu Coroutine lượt AI
    }

    // Xác định lượt đi đầu dựa trên kết quả thực tế
    void SetTurnBasedOnActualResult(int actualFirstPlayer) { // 0 = Player, 1 = AI
        isPlayerTurn = (actualFirstPlayer == 0); // Player đi trước nếu actual = 0
        // playerSide và aiSide là const, không cần gán lại
        Debug.Log($"SetTurnBasedOnActualResult: First move goes to {(isPlayerTurn ? "Player (Black)" : "AI (White)")}.");
    }

    // Chuẩn bị cho lượt của người chơi
    void PreparePlayerTurn() {
        Debug.Log($"PreparePlayerTurn called.");
        currentPlayer = playerSide; // Luôn là lượt của Player (Đen)
        isPlayerTurn = true; // Đánh dấu là lượt Player

        HideTurnIndicator(); // Ẩn của AI

        currentValidMoves = boardManager.GetValidMoves(playerSide); // Lấy nước đi cho quân Đen
        if (currentValidMoves.Count > 0) { // Nếu Player CÓ nước đi
            effectManager.ShowHints(currentValidMoves);
            if (isIntroAnimationComplete && !isAnimating) { // Chỉ cho click/hiện indicator sau intro và khi không anim
                 canClick = true;
                 ShowTurnIndicator(); // Hiện của Player
                 Debug.Log($"Player Turn Prepared: {currentValidMoves.Count} moves. canClick=TRUE.");
            } else {
                 Debug.Log($"Player Turn Prepared: {currentValidMoves.Count} moves. CANNOT click yet (Intro/Animating).");
            }
        } else { // Nếu Player KHÔNG CÓ nước đi
             Debug.Log("Player has no valid moves. Skipping turn.");
             canClick = false;
             if (isIntroAnimationComplete && !isAnimating) StartCoroutine(SkipTurn("Player")); // Chỉ skip nếu intro đã xong và không anim
             else Debug.Log("SkipTurn deferred.");
        }
    }

    // Chuẩn bị cho lượt của AI
    void PrepareAITurn() {
         Debug.Log($"PrepareAITurn called.");
         currentPlayer = aiSide; // Luôn là lượt của AI (Trắng)
         isPlayerTurn = false; // Đánh dấu là lượt AI
         canClick = false; // Player không click được
         effectManager.ClearHints(); // AI không cần hint

         HideTurnIndicator(); // Ẩn của Player
         Debug.Log("PrepareAITurn finished.");
    }

    // Xử lý khi người chơi click vào ô
    public void OnCellClicked(string cellName) {
        if (!CanPlayerClick()) { // Đã bao gồm check isAnimating
             return;
        }
        // Parse tên ô
        int x = int.Parse(cellName[0].ToString()) - 1;
        int y_val = 0;
        if (!int.TryParse(cellName.Substring(2), out y_val)) { Debug.LogError("Parse Y failed: " + cellName); return; }
        int y = y_val - 1;
        Vector2Int clickedPos = new Vector2Int(x, y);
        // Kiểm tra nước đi hợp lệ
        if (currentValidMoves.Contains(clickedPos)) {
            Debug.Log($"Valid move {clickedPos} processing...");
            canClick = false; // Khóa click
            effectManager.ClearHints();
            effectManager.ShowSelection(x,y);
            StartCoroutine(PlayerTurnProcess(clickedPos)); // Bắt đầu xử lý lượt
        } else {
            Debug.Log($"Invalid move {clickedPos} clicked.");
        }
    }

    // Hàm kiểm tra xem người chơi có thể click không
    public bool CanPlayerClick() {
        // Thêm kiểm tra isAnimating
        return isIntroAnimationComplete && isPlayerTurn && canClick && !gameOver && !isAnimating;
    }

    // Coroutine xử lý lượt đi của người chơi
    IEnumerator PlayerTurnProcess(Vector2Int move) {
        isAnimating = true; // <<< Bắt đầu animation
        Debug.Log($"PlayerTurnProcess: {move}"); HideTurnIndicator();
        List<Vector2Int> flipped = boardManager.PlacePieceAndGetFlips(move.x, move.y, playerSide);
        effectManager.PlaceNewPieceAnimated(move.x, move.y, playerSide); PlayPlayerSound();

        // Chờ đợi animation
        float waitTime = pieceAnimationWaitTime; // Thời gian chờ cơ bản
        if (flipped != null && flipped.Count > 0) {
             float flipDelay = 0.05f;
             foreach(Vector2Int pos in flipped) {
                 effectManager.FlipPieceAnimated(pos.x, pos.y, playerSide);
                 yield return new WaitForSeconds(flipDelay); // Chờ giữa các lần lật
             }
             // Chờ thêm cho animation lật cuối + đặt quân
             waitTime = Mathf.Max(waitTime, flipDelay * flipped.Count + 0.1f);
        }
        yield return new WaitForSeconds(waitTime); // Chờ đợi tổng thời gian

        UpdateScores();
        // Gọi SaveState phức tạp
        historyManager.SaveState(boardManager.GetBoardState(), true, GetScore(BoardManager.WHITE), GetScore(BoardManager.BLACK));
        isAnimating = false; // <<< Kết thúc animation
        if (CheckGameOver()) { EndGame(); yield break; }
        PrepareAITurn(); yield return new WaitForSeconds(0.5f); ShowTurnIndicator(); StartCoroutine(AITurn());
    }

    // Coroutine xử lý lượt đi của AI
    IEnumerator AITurn() {
        isAnimating = true; // <<< Bắt đầu animation
        Debug.Log("AITurn coroutine started."); currentValidMoves = boardManager.GetValidMoves(aiSide);
        if (currentValidMoves.Count == 0) { Debug.Log("AI skips turn."); isAnimating = false; StartCoroutine(SkipTurn("AI")); yield break; }
        Debug.Log("AI calculating..."); Vector2Int aiMove = aiManager.CalculateMove(aiSide, boardManager.GetBoardState()); Debug.Log($"AI calculated: {aiMove}");
        yield return new WaitForSeconds(Random.Range(0.3f, 0.7f)); effectManager.ShowSelection(aiMove.x, aiMove.y); yield return new WaitForSeconds(0.3f);
        List<Vector2Int> flipped = boardManager.PlacePieceAndGetFlips(aiMove.x, aiMove.y, aiSide);
        effectManager.PlaceNewPieceAnimated(aiMove.x, aiMove.y, aiSide); PlayAISound();

        // Chờ đợi animation
        float waitTime = pieceAnimationWaitTime;
        if (flipped != null && flipped.Count > 0) {
            float flipDelay = 0.05f;
            foreach(Vector2Int pos in flipped) {
                effectManager.FlipPieceAnimated(pos.x, pos.y, aiSide);
                yield return new WaitForSeconds(flipDelay);
            }
             waitTime = Mathf.Max(waitTime, flipDelay * flipped.Count + 0.1f);
        }
         yield return new WaitForSeconds(waitTime);

        UpdateScores();
        // Gọi SaveState phức tạp
        historyManager.SaveState(boardManager.GetBoardState(), false, GetScore(BoardManager.WHITE), GetScore(BoardManager.BLACK));
        isAnimating = false; // <<< Kết thúc animation
        if (CheckGameOver()) { EndGame(); yield break; }
        PreparePlayerTurn();
    }

    // Coroutine xử lý bỏ lượt
    IEnumerator SkipTurn(string skippedPlayerName) {
        Debug.Log($"{skippedPlayerName} turn skipped."); HideTurnIndicator();
        yield return new WaitForSeconds(1.0f);
        isPlayerTurn = !isPlayerTurn; // Đổi lượt
        currentPlayer = isPlayerTurn ? playerSide : aiSide; // Cập nhật người chơi
        Debug.Log($"Turn skipped. Now {(isPlayerTurn ? "Player (Black)" : "AI (White)")}'s turn.");
        if (CheckGameOver()) { EndGame(); yield break; } // Kiểm tra lại game over
        // Chuẩn bị cho người chơi tiếp theo
        if (isPlayerTurn) { PreparePlayerTurn(); }
        else { PrepareAITurn(); ShowTurnIndicator(); StartCoroutine(AITurn()); }
    }

    // Hàm trợ giúp Hiện Indicator
    void ShowTurnIndicator() {
        if (turnIndicatorEffect != null) {
            if (isPlayerTurn) turnIndicatorEffect.ShowPlayerTurnIndicator(); else turnIndicatorEffect.ShowAITurnIndicator();
        }
    }
    // Hàm trợ giúp Ẩn Indicator
    void HideTurnIndicator() {
        if (turnIndicatorEffect != null) {
            turnIndicatorEffect.HidePlayerTurnIndicator();
            turnIndicatorEffect.HideAITurnIndicator();
        }
    }

    // Kiểm tra Game Over
    bool CheckGameOver() {
        bool playerCanMove = boardManager.GetValidMoves(playerSide).Count > 0;
        bool aiCanMove = boardManager.GetValidMoves(aiSide).Count > 0;
        if (!playerCanMove && !aiCanMove) { Debug.Log("Game Over: No moves left."); return true; }
        int[] scores = boardManager.CountPieces();
        if (scores[0] + scores[1] >= 64) { Debug.Log("Game Over: Board full."); return true; }
        return false;
    }

    // Xử lý kết thúc Game
    void EndGame() {
        if (gameOver) return; gameOver = true; canClick = false; isAnimating = false; // Đặt lại cờ anim
        effectManager.ClearHints(); effectManager.ClearSelection();
        Debug.Log("----- GAME OVER -----");
        HideTurnIndicator(); // Ẩn indicator
        int[] scores = boardManager.CountPieces(); int blackScore = scores[0]; int whiteScore = scores[1]; Debug.Log($"Final Score - Black: {blackScore}, White: {whiteScore}");
        bool playerWins = (playerSide == BoardManager.BLACK && blackScore > whiteScore) || (playerSide == BoardManager.WHITE && whiteScore > blackScore);
        bool isDraw = (blackScore == whiteScore);
        if (gameOverManager != null) { gameOverManager.ShowGameOverScreen(playerWins, isDraw, blackScore, whiteScore); }
        else { string result = isDraw ? "Draw!" : (playerWins ? "Player Wins!" : "AI Wins!"); Debug.LogError("GameOverManager not assigned! Result: " + result); }
    }

    // Cập nhật điểm
    void UpdateScores() { int[] scores = boardManager.CountPieces(); if (uiManager != null) { uiManager.UpdateScoreUI(scores[0], scores[1]); } }
    // Lấy điểm
    int GetScore(int player) { int[] scores = boardManager.CountPieces(); return (player == BoardManager.BLACK) ? scores[0] : scores[1]; }
    // Phát âm thanh
    void PlayPlayerSound() { if (audioSource != null && playerAudioClip != null) { audioSource.PlayOneShot(playerAudioClip); } }
    void PlayAISound() { if (audioSource != null && aiAudioClip != null) { audioSource.PlayOneShot(aiAudioClip); } }

    // HÀM Undo 2 bước
    public void HandleUndoInput() {
        if (gameOver || !isIntroAnimationComplete || isAnimating) { Debug.Log($"Undo ignored."); return; } // Thêm check isAnimating
        if (!historyManager.CanUndo()) { Debug.Log("Cannot undo further."); return; }
        Debug.Log("Performing Undo..."); canClick = false; effectManager.ClearHints(); effectManager.ClearSelection(); HideTurnIndicator();
        historyManager.PopState(); // Pop Player
        bool poppedAIState = false;
        if (historyManager.CanUndo()) {
             GameState stateBeforePlayer = historyManager.PeekCurrentState();
             if (stateBeforePlayer.isPlayerTurnBeforeState) { historyManager.PopState(); poppedAIState = true; Debug.Log("Undo popped AI's move."); }
             else { Debug.Log("Undo only popped Player's move."); } }
        if (historyManager.GetHistoryCount() >= 1) {
             GameState targetState = historyManager.PeekCurrentState();
             boardManager.RestoreBoardState(targetState.boardState); effectManager.RedrawBoardFromState(targetState.boardState);
             if (uiManager != null) { uiManager.UpdateScoreUI(targetState.blackScore, targetState.whiteScore); }
             isPlayerTurn = true; // Luôn về lượt Player
             StartCoroutine(PreparePlayerTurnAfterDelay(0.1f)); Debug.Log($"Board restored via Undo. Preparing Player turn.");
        } else { Debug.LogError("Undo failed!"); InitializeGame(); }
    }
    IEnumerator PreparePlayerTurnAfterDelay(float delay) { yield return new WaitForSeconds(delay); if (!gameOver) { PreparePlayerTurn(); } }

    // Hàm Restart
    public void HandleRestartInput() {
        Debug.Log("Restart button clicked. Fading scene...");
        SceneFader.Instance.FadeAndReloadScene();
    }
    // Hàm Back
    public void HandleBackInput() {
        Debug.Log("Back button clicked - Forfeit.");
        if (gameOver) { SceneFader.Instance.FadeAndLoadScene("Scene 1"); return; } // Sửa tên Scene Menu nếu cần
        gameOver = true; canClick = false; isAnimating = false;
        effectManager.ClearHints(); effectManager.ClearSelection(); HideTurnIndicator();
        int[] scores = boardManager.CountPieces();
        if (gameOverManager != null) { gameOverManager.ShowGameOverScreen(false, false, scores[0], scores[1]); } // Player luôn thua
        else { Debug.LogError("GameOverManager missing!"); }
    }
}