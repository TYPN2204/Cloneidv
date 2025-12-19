using UnityEngine;
using System.Collections;

[RequireComponent(typeof(CanvasGroup))] // Yêu cầu phải có CanvasGroup
public class SceneFaderIn : MonoBehaviour
{
    [SerializeField] private float fadeDuration = 0.5f; // Thời gian fade in
    private CanvasGroup canvasGroup;

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        // Bắt đầu với alpha = 1 (đã đặt trong Inspector)
        StartCoroutine(FadeIn());
    }

    IEnumerator FadeIn()
    {
        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            // Giảm alpha từ 1 về 0
            canvasGroup.alpha = Mathf.Clamp01(1f - (timer / fadeDuration));
            yield return null; // Chờ frame tiếp theo
        }
        canvasGroup.alpha = 0f; // Đảm bảo alpha là 0 cuối cùng
        // Optional: Tắt GameObject sau khi fade xong để không chặn click (nếu cần)
        // gameObject.SetActive(false);
    }
}