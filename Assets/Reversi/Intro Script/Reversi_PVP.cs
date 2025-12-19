using UnityEngine;
using DG.Tweening;
using System.Collections;

// Dùng cho Scene PVP ("Scene3_PVP")
public class Reversi_PVP : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer backgroundSprite;
    [SerializeField] private Transform playerPicTransform; // Ảnh Player 1 (Black)
    [SerializeField] private Transform aiPicTransform;     // Ảnh Player 2 (White)
    [SerializeField] private Transform playerFinalPos;
    [SerializeField] private Transform aiFinalPos;
    [SerializeField] private PVP_GameController pvpGameController; // <<< Tham chiếu PVP Controller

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
        // ... (Kiểm tra tham chiếu và đặt trạng thái bắt đầu giữ nguyên) ...
         if (backgroundSprite == null || playerPicTransform == null || aiPicTransform == null || playerFinalPos == null || aiFinalPos == null || pvpGameController == null) { Debug.LogError("PVP_IntroAnimation: Assign ALL references!"); enabled = false; pvpGameController?.OnIntroAnimationComplete(); return; } else { Color bgColor = backgroundSprite.color; bgColor.a = 1f; backgroundSprite.color = bgColor; if (playerPicTransform != null) { playerPicTransform.localScale = new Vector3(0.4f, 0.4f, 0.4f); playerPicTransform.localRotation = Quaternion.identity; } if (aiPicTransform != null) { aiPicTransform.localScale = new Vector3(0.4f, 0.4f, 0.4f); aiPicTransform.localRotation = Quaternion.identity; } }
        StartCoroutine(PlayPVPIntro());
    }

    IEnumerator PlayPVPIntro()
    {
        yield return new WaitForSeconds(startDelay);
        bool animationRan = false;
        if (backgroundSprite != null) { /* ... fade bg ... */ backgroundSprite.DOFade(0f, backgroundFadeOutDuration); DOVirtual.DelayedCall(backgroundFadeOutDuration, () => { if (backgroundSprite != null) backgroundSprite.gameObject.SetActive(false); }); }
        Sequence introSequence = DOTween.Sequence();
        if (playerPicTransform != null && playerFinalPos != null) { /* ... anim player ... */ introSequence.Join(playerPicTransform.DOMove(playerFinalPos.position, pictureAnimDuration).SetEase(pictureMoveEase)); introSequence.Join(playerPicTransform.DOScale(finalPicScale, pictureAnimDuration).SetEase(pictureScaleEase)); introSequence.Join(playerPicTransform.DOLocalRotate(playerFinalRotationEuler, pictureAnimDuration).SetEase(pictureRotateEase)); animationRan = true; }
        if (aiPicTransform != null && aiFinalPos != null) { /* ... anim AI/P2 ... */ introSequence.Join(aiPicTransform.DOMove(aiFinalPos.position, pictureAnimDuration).SetEase(pictureMoveEase)); introSequence.Join(aiPicTransform.DOScale(finalPicScale, pictureAnimDuration).SetEase(pictureScaleEase)); introSequence.Join(aiPicTransform.DOLocalRotate(aiFinalRotationEuler, pictureAnimDuration).SetEase(pictureRotateEase)); animationRan = true; }

        // Callback khi hoàn thành (KHÔNG cần workaround nữa)
        if(animationRan) {
            introSequence.OnComplete(() => {
                Debug.Log("PVP Intro Animation Complete. Notifying PVP_GC.");
                // <<< Chỉ cần thông báo cho PVP_GameController >>>
                if (pvpGameController != null) pvpGameController.OnIntroAnimationComplete();
            });
        } else { /* ... Thông báo ngay ... */ Debug.LogWarning("PVP_IntroAnimation: No pics assigned, notifying PVP_GC immediately."); if (pvpGameController != null) pvpGameController.OnIntroAnimationComplete(); }
    }
}