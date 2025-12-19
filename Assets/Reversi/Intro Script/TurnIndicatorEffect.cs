using UnityEngine;
using DG.Tweening;
using System.Collections; // Cần cho IEnumerator

public class TurnIndicatorEffect : MonoBehaviour
{
    [Header("Picture References (Use Transform)")]
    [SerializeField] private Transform playerPicTransform; // Player 1 (Black)
    [SerializeField] private Transform aiPicTransform;     // AI / Player 2 (White)

    [Header("On Turn Effect Object")]
    [SerializeField] private GameObject onTurnEffectObject; // GameObject hiệu ứng có sẵn
    [SerializeField] private Transform playerEffectPosTransform; // Vị trí hiệu ứng Player 1
    [SerializeField] private Transform aiEffectPosTransform;     // Vị trí hiệu ứng AI / Player 2
    private SpriteRenderer onTurnEffectSpriteRenderer;

    [Header("Animation Settings")]
    // Scale ảnh chính
    private Vector3 normalPicScale = new Vector3(0.25f, 0.25f, 0.25f);
    private Vector3 turnPicScale = new Vector3(0.28f, 0.28f, 0.28f);
    // Scale hiệu ứng
    private Vector3 normalEffectScale = new Vector3(0.374111325f, 0.36164093f, 0f) * 1.12f; // Scale nghỉ của hiệu ứng

    // Rotation ảnh chính
    [SerializeField] private float rotationAmount = 3f; // Độ nghiêng THÊM VÀO khi đến lượt
    private Quaternion initialPlayerRotation; // Rotation nghỉ Player 1 (sau intro)
    private Quaternion initialAiRotation;     // Rotation nghỉ AI/P2 (sau intro)
    private Quaternion playerTurnTargetRotation; // Rotation đích khi đến lượt Player 1
    private Quaternion aiTurnTargetRotation;     // Rotation đích khi đến lượt AI/P2

    [SerializeField] public float animDuration = 0.3f; // Thời gian anim ảnh
    [SerializeField] private float effectAnimDuration = 0.25f; // Thời gian anim hiệu ứng
    [SerializeField] private float effectFadeDuration = 0.2f;
    [SerializeField] private Transform effectsParent; // Optional parent

    // Lưu tween effect
    private Tween effectFadeTween = null;
    private Tween effectScaleTween = null;
    private bool initialValuesCaptured = false; // Cờ đã đọc giá trị nghỉ chưa

    void Start()
    {
        // Chỉ khởi tạo effect object trong Start
        if (onTurnEffectObject != null) {
            onTurnEffectSpriteRenderer = onTurnEffectObject.GetComponentInChildren<SpriteRenderer>();
             if (onTurnEffectSpriteRenderer == null) { Debug.LogError("TurnIndicatorEffect: Cannot find SpriteRenderer on OnTurnEffectObject!"); }
             else {
                 Color c = onTurnEffectSpriteRenderer.color; c.a = 0f; onTurnEffectSpriteRenderer.color = c; // Alpha = 0
                 onTurnEffectObject.transform.localScale = normalEffectScale; // Đặt scale nghỉ
                 onTurnEffectObject.transform.localRotation = Quaternion.identity; // Đặt rotation nghỉ = 0
                 onTurnEffectObject.SetActive(true); // Đảm bảo nó active
             }
        } else { Debug.LogError("OnTurnEffectObject not assigned!");}

        // Kiểm tra các tham chiếu cần thiết khác
        if (playerPicTransform == null) Debug.LogError("PlayerPicTransform not assigned!");
        if (aiPicTransform == null) Debug.LogError("AIPicTransform not assigned!");
        if (playerEffectPosTransform == null) Debug.LogError("PlayerEffectPosTransform not assigned!");
        if (aiEffectPosTransform == null) Debug.LogError("AIEffectPosTransform not assigned!");

        // <<< KHÔNG đọc hay đặt scale/rotation của ảnh chính ở đây >>>
    }

    // <<< Hàm đọc trạng thái nghỉ - Được gọi bởi Controller SAU KHI intro xong >>>
    public IEnumerator SetInitialRestingState()
    {
        // Chờ 1 frame để đảm bảo transform đã cập nhật sau animation intro
        yield return new WaitForSeconds(0.1f);

        if (initialValuesCaptured) yield break; // Chỉ chạy 1 lần

        Debug.Log("TurnIndicatorEffect: Capturing Initial Resting State...");
        if (playerPicTransform != null) {
            initialPlayerRotation = playerPicTransform.localRotation; // Đọc rotation nghỉ (+/- 5 độ)
            playerTurnTargetRotation = initialPlayerRotation * Quaternion.Euler(0, 0, rotationAmount); // Tính target turn (+10 độ thêm)
            playerPicTransform.localScale = normalPicScale; // Đảm bảo scale đúng (0.25)
            Debug.Log($"--- Player Initial Rotation Captured: {initialPlayerRotation.eulerAngles} ---");
        }
         if (aiPicTransform != null) {
            initialAiRotation = aiPicTransform.localRotation; // Đọc rotation nghỉ
            aiTurnTargetRotation = initialAiRotation * Quaternion.Euler(0, 0, -rotationAmount); // Tính target turn
            aiPicTransform.localScale = normalPicScale; // Đảm bảo scale đúng
            Debug.Log($"--- AI/P2 Initial Rotation Captured: {initialAiRotation.eulerAngles} ---");
        }
        initialValuesCaptured = true;
    }


    // ---- Player Turn ----
    public void ShowPlayerTurnIndicator() {
        // Kiểm tra xem giá trị nghỉ đã được đọc chưa
        if (playerPicTransform == null || !initialValuesCaptured) { Debug.LogWarning("ShowPlayerTurnIndicator ignored: Initial values not captured yet."); return; }
        playerPicTransform.DOKill();
        playerPicTransform.DOScale(turnPicScale, animDuration).SetEase(Ease.OutBack);
        // Xoay đến góc đích (đã tính toán dựa trên góc nghỉ)
        playerPicTransform.DOLocalRotateQuaternion(playerTurnTargetRotation, animDuration).SetEase(Ease.OutBack)
            .OnComplete(ShowEffectAfterPlayerAnim); // Hiện effect sau khi ảnh anim xong
    }

    // Hàm được gọi sau khi ảnh Player anim xong
    private void ShowEffectAfterPlayerAnim() {
        if (onTurnEffectObject == null || onTurnEffectSpriteRenderer == null || playerEffectPosTransform == null || !initialValuesCaptured) return;
        KillEffectTweens(); // Dừng tween cũ của effect
        // Di chuyển effect đến vị trí Player cố định
        onTurnEffectObject.transform.position = playerEffectPosTransform.position;
        // Đặt rotation effect = rotation đích của ảnh (không animation)
        onTurnEffectObject.transform.localRotation = playerTurnTargetRotation;
        // Scale effect lên (có animation)
        // Fade in effect
        effectFadeTween = onTurnEffectSpriteRenderer.DOFade(1f, effectFadeDuration);
    }

    // Hàm ẩn hiệu ứng và reset ảnh Player
    public void HidePlayerTurnIndicator() {
        if (playerPicTransform == null || !initialValuesCaptured) return;
        // Callback để reset ảnh Player sau khi effect fade xong
        HideEffectObject(() => {
             if (playerPicTransform != null) {
                 playerPicTransform.DOKill();
                 playerPicTransform.DOScale(normalPicScale, animDuration).SetEase(Ease.OutSine);
                 // Reset ảnh về rotation nghỉ ban đầu ĐÃ LƯU
                 playerPicTransform.DOLocalRotateQuaternion(initialPlayerRotation, animDuration).SetEase(Ease.OutSine);
             }
        });
    }

    // ---- AI / Player 2 Turn ----
    public void ShowAITurnIndicator() {
        // Kiểm tra xem giá trị nghỉ đã được đọc chưa
         if (aiPicTransform == null || !initialValuesCaptured) { Debug.LogWarning("ShowAITurnIndicator ignored: Initial values not captured yet."); return; }
        aiPicTransform.DOKill();
        aiPicTransform.DOScale(turnPicScale, animDuration).SetEase(Ease.OutBack);
        // Xoay đến góc đích (đã tính toán dựa trên góc nghỉ)
        aiPicTransform.DOLocalRotateQuaternion(aiTurnTargetRotation, animDuration).SetEase(Ease.OutBack)
             .OnComplete(ShowEffectAfterAIAnim); // Hiện effect sau khi ảnh anim xong
    }

    // Hàm được gọi sau khi ảnh AI/P2 anim xong
    private void ShowEffectAfterAIAnim() {
         if (onTurnEffectObject == null || onTurnEffectSpriteRenderer == null || aiEffectPosTransform == null || !initialValuesCaptured) return;
         KillEffectTweens(); // Dừng tween cũ
         // Di chuyển effect đến vị trí AI/P2 cố định
         onTurnEffectObject.transform.position = aiEffectPosTransform.position;
         // Đặt rotation effect = rotation đích của ảnh (không animation)
         onTurnEffectObject.transform.localRotation = aiTurnTargetRotation;
         // Scale effect lên (có animation)
         // Fade in effect
         effectFadeTween = onTurnEffectSpriteRenderer.DOFade(1f, effectFadeDuration);
    }

    // Hàm ẩn hiệu ứng và reset ảnh AI/P2
    public void HideAITurnIndicator() {
         if (aiPicTransform == null || !initialValuesCaptured) return;
         // Callback để reset ảnh AI/P2 sau khi effect fade xong
         HideEffectObject(() => {
              if (aiPicTransform != null) {
                 aiPicTransform.DOKill();
                 aiPicTransform.DOScale(normalPicScale, animDuration).SetEase(Ease.OutSine);
                 // Reset ảnh về rotation nghỉ ban đầu ĐÃ LƯU
                 aiPicTransform.DOLocalRotateQuaternion(initialAiRotation, animDuration).SetEase(Ease.OutSine);
              }
         });
    }

    // Hàm chung để ẩn và reset scale effect object
    private void HideEffectObject(System.Action onCompleteCallback = null) {
         if (onTurnEffectObject != null && onTurnEffectSpriteRenderer != null)
         {
             KillEffectTweens(); // Dừng các tween đang chạy
             // Fade out
             effectFadeTween = onTurnEffectSpriteRenderer.DOFade(0f, effectFadeDuration).OnComplete(() => { onCompleteCallback?.Invoke(); }); // Gọi callback khi scale xong (thường lâu hơn fade)
             // Không reset rotation effect ở đây
         } else {
             onCompleteCallback?.Invoke(); // Gọi callback ngay nếu không có gì để ẩn
         }
    }

    // Hàm dừng tất cả các tween của effect object
     private void KillEffectTweens() {
         if (effectFadeTween != null && effectFadeTween.IsActive()) effectFadeTween.Kill();
         if (effectScaleTween != null && effectScaleTween.IsActive()) effectScaleTween.Kill(); // Thêm kill scale tween
         onTurnEffectObject?.transform.DOKill(); // Dừng mọi tween trên transform của effect
     }
}