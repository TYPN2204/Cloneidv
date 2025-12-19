using UnityEngine;
using UnityEngine.UI; // Cần cho Text và Button
using DG.Tweening; // Cần cho DOFade
using UnityEngine.SceneManagement; // Cần cho nút Back/Restart

public class GameOverManager : MonoBehaviour
{
    [Header("Visual Elements")]
    [SerializeField] private SpriteRenderer winSpriteRenderer;   // Kéo SpriteRenderer của ảnh Win vào
    [SerializeField] private SpriteRenderer loseSpriteRenderer;  // Kéo SpriteRenderer của ảnh Lose vào
    // Có thể thêm Draw SpriteRenderer nếu muốn có ảnh hòa riêng

    [Header("Final Score Texts")]
    [SerializeField] private Text finalScoreTextBlack;        // Kéo Text điểm đen cuối cùng vào
    [SerializeField] private Text finalScoreTextWhite;        // Kéo Text điểm trắng cuối cùng vào

    [Header("Objects To Hide")]
    //[SerializeField] private GameObject onTurnManagerObject;    // Kéo object "onTurnManager" vào
    [SerializeField] private GameObject textButtonObject;       // Kéo object "Text_Button" vào

    [Header("Game Over Buttons")]
    [SerializeField] private Button restartButtonGameOver;      // Kéo nút Restart mới cho màn hình game over
    [SerializeField] private Button backButtonGameOver;         // Kéo nút Back mới cho màn hình game over

    [Header("Animation Settings")]
    [SerializeField] private float fadeDuration = 0.6f;         // Thời gian fade ảnh và text
    private float targetAlpha = 240f / 255f;                    // Alpha đích (khoảng 0.94)

    // Lưu tham chiếu GameController để gọi hàm Restart/Back (không bắt buộc, nút có thể tự xử lý)
    // [SerializeField] private GameController gameController;

    void Start()
    {
        Initialize(); // Gọi hàm khởi tạo
    }

    // Khởi tạo trạng thái ẩn ban đầu
    public void Initialize()
    {
        // Đặt Alpha = 0 và tắt GameObject
        SetSpriteAlpha(winSpriteRenderer, 0);
        SetSpriteAlpha(loseSpriteRenderer, 0);
        SetTextAlpha(finalScoreTextBlack, 0);
        SetTextAlpha(finalScoreTextWhite, 0);

        if (winSpriteRenderer != null) winSpriteRenderer.gameObject.SetActive(false);
        if (loseSpriteRenderer != null) loseSpriteRenderer.gameObject.SetActive(false);
        if (finalScoreTextBlack != null) finalScoreTextBlack.gameObject.SetActive(false);
        if (finalScoreTextWhite != null) finalScoreTextWhite.gameObject.SetActive(false);
        if (restartButtonGameOver != null) restartButtonGameOver.gameObject.SetActive(false);
        if (backButtonGameOver != null) backButtonGameOver.gameObject.SetActive(false);

        // Gán sự kiện cho nút trên màn hình game over
        restartButtonGameOver?.onClick.RemoveAllListeners(); // Xóa listener cũ
        restartButtonGameOver?.onClick.AddListener(HandleRestart);

        backButtonGameOver?.onClick.RemoveAllListeners();
        backButtonGameOver?.onClick.AddListener(HandleBackToMenu);

        // Kiểm tra tham chiếu quan trọng khác
        //if (onTurnManagerObject == null) Debug.LogError("GameOverManager: OnTurnManagerObject not assigned!");
        if (textButtonObject == null) Debug.LogError("GameOverManager: TextButtonObject not assigned!");
        // if (gameController == null) Debug.LogWarning("GameOverManager: GameController not assigned, restart/back buttons might need separate logic.");
    }

    // Hàm được gọi từ GameController khi game kết thúc
    public void ShowGameOverScreen(bool didPlayerWin, bool isDraw, int blackScore, int whiteScore)
    {
        Debug.Log($"GameOverManager: ShowGameOverScreen called. PlayerWin={didPlayerWin}, Draw={isDraw}");

        // 1. Tắt các object không cần thiết
        //if (onTurnManagerObject != null) onTurnManagerObject.SetActive(false);
        if (textButtonObject != null) textButtonObject.SetActive(false);

        // 2. Cập nhật và hiển thị điểm cuối cùng
        if (finalScoreTextBlack != null)
        {
            finalScoreTextBlack.text = blackScore.ToString();
            finalScoreTextBlack.gameObject.SetActive(true);
            SetTextAlpha(finalScoreTextBlack, 0); // Đặt alpha = 0 trước khi fade
            finalScoreTextBlack.DOFade(1f, fadeDuration).SetDelay(0.1f); // Fade in text
        }
        if (finalScoreTextWhite != null)
        {
            finalScoreTextWhite.text = whiteScore.ToString();
            finalScoreTextWhite.gameObject.SetActive(true);
            SetTextAlpha(finalScoreTextWhite, 0);
            finalScoreTextWhite.DOFade(1f, fadeDuration).SetDelay(0.1f); // Fade in text
        }

        // 3. Chọn và hiển thị ảnh kết quả (Win/Lose/Draw)
        SpriteRenderer targetSprite = null;
        if (isDraw)
        {
            Debug.Log("Game is a Draw.");
            // Hiện tại không có ảnh hòa, chỉ hiện điểm.
            // Nếu có ảnh hòa: targetSprite = drawSpriteRenderer;
        }
        else if (didPlayerWin)
        {
            Debug.Log("Player Wins!");
            targetSprite = winSpriteRenderer;
        }
        else // AI wins
        {
            Debug.Log("AI Wins!");
            targetSprite = loseSpriteRenderer;
        }

        // Fade in ảnh kết quả nếu có
        if (targetSprite != null)
        {
            targetSprite.gameObject.SetActive(true);
            SetSpriteAlpha(targetSprite, 0); // Đặt alpha = 0 trước khi fade
            targetSprite.DOFade(targetAlpha, fadeDuration); // Fade đến alpha đích
        } else if (!isDraw) {
            Debug.LogWarning("Win/Lose SpriteRenderer not assigned for the result.");
        }

        // 4. Hiển thị nút Restart và Back trên màn hình Game Over
        if (restartButtonGameOver != null) restartButtonGameOver.gameObject.SetActive(true);
        if (backButtonGameOver != null) backButtonGameOver.gameObject.SetActive(true);
    }

    // Hàm xử lý nút Restart trên màn hình Game Over
    private void HandleRestart() {
        Debug.Log("GameOverManager: Restarting scene...");
        // Gọi hàm Restart của GameController nếu cần xử lý gì thêm trước khi load scene
        // gameController?.HandleRestartInput();
        // Hoặc load trực tiếp
        SceneFader.Instance.FadeAndReloadScene();
    }

    // Hàm xử lý nút Back trên màn hình Game Over
    private void HandleBackToMenu() {
         Debug.Log("GameOverManager: Returning to menu...");
         // Gọi hàm Back của GameController nếu cần
         // gameController?.HandleBackButton();
         // Hoặc load trực tiếp
         SceneFader.Instance.FadeAndLoadScene("Reversi Main Menu");
    }

    // Hàm tiện ích để đặt Alpha cho SpriteRenderer
    private void SetSpriteAlpha(SpriteRenderer sr, float alpha) { /* ... code giữ nguyên ... */ if (sr != null) { Color c = sr.color; c.a = alpha; sr.color = c; } }
    // Hàm tiện ích để đặt Alpha cho UI Text
    private void SetTextAlpha(Text txt, float alpha) { /* ... code giữ nguyên ... */ if (txt != null) { Color c = txt.color; c.a = alpha; txt.color = c; } }
}