using UnityEngine;
using DG.Tweening;
using System.Collections;

// Script Intro cho Scene PVE ("Reversi 1")
public class Reversi1IntroAnimation : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer backgroundSpriteRenderer; // Kéo SpriteRenderer của background
    [SerializeField] private Transform playerPicTransform;
    [SerializeField] private Transform aiPicTransform;
    [SerializeField] private Transform playerFinalPos;
    [SerializeField] private Transform aiFinalPos;
    [SerializeField] private GameController gameController; // Tham chiếu GameController (PVE)

    [Header("Background Sprites")]
    [SerializeField] private Sprite backgroundPlayerFirstSprite; // Kéo Sprite "player first"
    [SerializeField] private Sprite backgroundAiFirstSprite;     // Kéo Sprite "AI first"

    [Header("Final State")]
    private Vector3 finalPicScale = new Vector3(0.25f, 0.25f, 0.25f);
    private Vector3 playerFinalRotationEuler = new Vector3(0, 0, 5f);
    private Vector3 aiFinalRotationEuler = new Vector3(0, 0, -5f);

    [Header("Animation Settings")]
    [SerializeField] private float backgroundFadeOutDuration = 0.8f;
    [SerializeField] private float pictureAnimDuration = 1.2f;
    [SerializeField] private Ease pictureMoveEase = Ease.OutCubic;
    [SerializeField] private Ease pictureScaleEase = Ease.OutSine;
    [SerializeField] private Ease pictureRotateEase = Ease.OutSine;
    [SerializeField] private float startDelay = 0.5f;

    void Start()
    {
        // Kiểm tra tham chiếu
         if (backgroundSpriteRenderer == null || playerPicTransform == null || aiPicTransform == null ||
             playerFinalPos == null || aiFinalPos == null || gameController == null)
         { Debug.LogError("Reversi1IntroAnimation: Assign ALL references!"); enabled = false; gameController?.OnIntroAnimationComplete(); return; }

        // <<< Logic chọn và đặt Background Sprite >>>
        Sprite spriteToUse = backgroundPlayerFirstSprite; // Mặc định
        bool useAiBackground = false;
        if (GameSettings.Instance != null) { // Chỉ chạy nếu có GameSettings
             // Chỉ áp dụng cho PVE VÀ AI đi trước (ActualFirstPlayer = 1)
            if (GameSettings.Instance.IsPVE && GameSettings.Instance.ActualFirstPlayer == 1) {
                if (backgroundAiFirstSprite != null) {
                    spriteToUse = backgroundAiFirstSprite;
                    useAiBackground = true;
                } else { Debug.LogWarning("Reversi1IntroAnimation: Background AI First Sprite missing."); }
            }
        } else { Debug.LogWarning("Reversi1IntroAnimation: GameSettings missing."); }
        // Gán Sprite và đảm bảo hiện ra
        backgroundSpriteRenderer.sprite = spriteToUse;
        if(useAiBackground) Debug.Log("Reversi1IntroAnimation: Using AI First BG."); else Debug.Log("Reversi1IntroAnimation: Using Player First BG.");
        Color bgColor = backgroundSpriteRenderer.color; bgColor.a = 1f; backgroundSpriteRenderer.color = bgColor;
        // ------------------------------------------

        // Đặt trạng thái bắt đầu cho ảnh Player/AI
        if (playerPicTransform != null) { playerPicTransform.localScale = new Vector3(0.4f, 0.4f, 0.4f); playerPicTransform.localRotation = Quaternion.identity; }
        if (aiPicTransform != null) { aiPicTransform.localScale = new Vector3(0.4f, 0.4f, 0.4f); aiPicTransform.localRotation = Quaternion.identity; }

        StartCoroutine(PlayReversi1Intro());
    }

    IEnumerator PlayReversi1Intro()
    {
        // --- Logic animation GIỮ NGUYÊN như code bạn gửi ở #91 ---
        yield return new WaitForSeconds(startDelay);
        bool animationRan = false;
        if (backgroundSpriteRenderer != null) { backgroundSpriteRenderer.DOFade(0f, backgroundFadeOutDuration); DOVirtual.DelayedCall(backgroundFadeOutDuration, () => { if (backgroundSpriteRenderer != null) backgroundSpriteRenderer.gameObject.SetActive(false); }); }
        Sequence introSequence = DOTween.Sequence();
        if (playerPicTransform != null && playerFinalPos != null) { introSequence.Join(playerPicTransform.DOMove(playerFinalPos.position, pictureAnimDuration).SetEase(pictureMoveEase)); introSequence.Join(playerPicTransform.DOScale(finalPicScale, pictureAnimDuration).SetEase(pictureScaleEase)); introSequence.Join(playerPicTransform.DOLocalRotate(playerFinalRotationEuler, pictureAnimDuration).SetEase(pictureRotateEase)); animationRan = true; }
        if (aiPicTransform != null && aiFinalPos != null) { introSequence.Join(aiPicTransform.DOMove(aiFinalPos.position, pictureAnimDuration).SetEase(pictureMoveEase)); introSequence.Join(aiPicTransform.DOScale(finalPicScale, pictureAnimDuration).SetEase(pictureScaleEase)); introSequence.Join(aiPicTransform.DOLocalRotate(aiFinalRotationEuler, pictureAnimDuration).SetEase(pictureRotateEase)); animationRan = true; }
        if(animationRan) { introSequence.OnComplete(() => { Debug.Log("Reversi 1 Intro Animation Complete. Notifying GC."); if (gameController != null) gameController.OnIntroAnimationComplete(); }); }
        else { Debug.LogWarning("Reversi1IntroAnimation: No pics assigned, notifying GC immediately."); if (gameController != null) gameController.OnIntroAnimationComplete(); }
    }
}