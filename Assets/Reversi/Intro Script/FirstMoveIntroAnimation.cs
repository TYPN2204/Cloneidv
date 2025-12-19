using UnityEngine;
using DG.Tweening;
using System.Collections;

public class FirstMoveIntroAnimation : MonoBehaviour
{
    [Header("Sprite References")]
    [SerializeField] private GameObject playerSpriteRenderer; // Ảnh Player 1 (Black)
    [SerializeField] private GameObject aiPlayer2SpriteRenderer; // <<< Đổi tên biến cho rõ: Ảnh AI (PVE) hoặc Player 2 (PVP)
    [SerializeField] private Sprite player2Sprite; // <<< Thêm Sprite cho Player 2

    [Header("Position References (Use Transform)")]
    [SerializeField] private Transform playerStartPos;
    [SerializeField] private Transform playerEndPos;
    [SerializeField] private Transform aiPlayer2StartPos; // <<< Đổi tên biến
    [SerializeField] private Transform aiPlayer2EndPos;   // <<< Đổi tên biến

    // ... (Animation Settings giữ nguyên) ...
    [Header("Animation Settings")]
    [SerializeField] private float moveDuration = 1.5f; [SerializeField] private float fadeInDuration = 1.0f; [SerializeField] private Ease moveEase = Ease.OutCubic;


    void Start()
    {
        // Kiểm tra tham chiếu
        if (playerSpriteRenderer == null || aiPlayer2SpriteRenderer == null || /* ... các pos ... */ playerStartPos == null || playerEndPos == null || aiPlayer2StartPos == null || aiPlayer2EndPos == null)
        { Debug.LogError("FirstMoveIntroAnimation: Assign all references!"); return; }

        // <<< Kiểm tra chế độ chơi để đổi Sprite >>>
        if (GameSettings.Instance != null && !GameSettings.Instance.IsPVE) // Nếu là PVP
        {
            if (player2Sprite != null)
            {
                aiPlayer2SpriteRenderer.GetComponent<SpriteRenderer>().sprite = player2Sprite; // Đổi thành ảnh Player 2
                Debug.Log("FirstMoveIntroAnimation (PVP): Swapped AI sprite to Player 2.");
            } else {
                 Debug.LogWarning("FirstMoveIntroAnimation (PVP): Player 2 Sprite not assigned.");
            }
        }
        // Nếu là PVE thì giữ nguyên sprite mặc định (là ảnh AI)

        // --- Thiết lập trạng thái ban đầu ---
        playerSpriteRenderer.transform.position = playerStartPos.position;
        aiPlayer2SpriteRenderer.transform.position = aiPlayer2StartPos.position; // Dùng biến mới

        SetSpriteAlpha(playerSpriteRenderer.GetComponent<SpriteRenderer>(), 0f);
        SetSpriteAlpha(aiPlayer2SpriteRenderer.GetComponent<SpriteRenderer>(), 0f);

        // --- Bắt đầu Animation ---
        StartCoroutine(PlayIntroAnimation());
    }

    IEnumerator PlayIntroAnimation()
    {
        yield return new WaitForSeconds(0.2f);

        // Animation cho Player 1
        if (playerSpriteRenderer != null)
        {
            playerSpriteRenderer.GetComponent<SpriteRenderer>().DOFade(1f, fadeInDuration);
            playerSpriteRenderer.transform.DOMove(playerEndPos.position, moveDuration).SetEase(moveEase);
        }

        // Animation cho AI / Player 2
        if (aiPlayer2SpriteRenderer != null)
        {
            aiPlayer2SpriteRenderer.GetComponent<SpriteRenderer>().DOFade(1f, fadeInDuration);
            aiPlayer2SpriteRenderer.transform.DOMove(aiPlayer2EndPos.position, moveDuration).SetEase(moveEase); // Dùng biến mới
        }
    }

    // Hàm tiện ích đặt Alpha
    void SetSpriteAlpha(SpriteRenderer sr, float alpha) { if (sr != null) { Color c = sr.color; c.a = alpha; sr.color = c; } }
}