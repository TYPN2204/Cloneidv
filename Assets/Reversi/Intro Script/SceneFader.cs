using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using DG.Tweening; // Vẫn có thể cần nếu bạn dùng DOTween ở đâu đó

public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private float defaultFadeDuration = 0.4f;
    [SerializeField] private GameObject loadingIndicator;

    private bool isFading = false;
    private Coroutine activeFadeCoroutine = null; // Lưu coroutine đang chạy

    void Awake()
    {
        if (Instance == null) { Instance = this; DontDestroyOnLoad(gameObject); }
        else if (Instance != this) { Destroy(gameObject); return; }

        if (fadeCanvasGroup == null) { Debug.LogError("SceneFader: FadeCanvasGroup not assigned!"); enabled = false; return; }

        // Bắt đầu với màn hình đen
        fadeCanvasGroup.alpha = 1f;
        fadeCanvasGroup.blocksRaycasts = true;
        if (loadingIndicator != null) loadingIndicator.SetActive(false);
    }

    // <<< Đăng ký sự kiện khi script được kích hoạt >>>
    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        Debug.Log("SceneFader Enabled - Subscribed to sceneLoaded");
    }

    // <<< Hủy đăng ký sự kiện khi script bị vô hiệu hóa >>>
    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
         Debug.Log("SceneFader Disabled - Unsubscribed from sceneLoaded");
         // Dừng coroutine nếu đang chạy khi disable/destroy
         StopActiveFadeCoroutine();
    }

    // <<< Hàm được gọi tự động khi một scene mới tải xong >>>
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
         Debug.Log($"Scene '{scene.name}' loaded. Starting Fade In.");
         // Bắt đầu Fade In cho scene mới
         FadeIn(); // Gọi hàm FadeIn công khai
    }


    // --- Các hàm Fade và Load giữ nguyên logic gọi Coroutine ---

    public Coroutine FadeIn(float? duration = null) {
        // Dừng coroutine cũ trước khi bắt đầu cái mới
        StopActiveFadeCoroutine();
        activeFadeCoroutine = StartCoroutine(FadeRoutine(1f, 0f, duration ?? defaultFadeDuration, false));
        return activeFadeCoroutine;
    }

    public Coroutine FadeOut(float? duration = null) {
        StopActiveFadeCoroutine();
        activeFadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f, duration ?? defaultFadeDuration, true));
        return activeFadeCoroutine;
    }

    public void FadeAndLoadScene(string sceneName, float? duration = null) {
        if (isFading) { Debug.LogWarning("SceneFader: Already fading, ignoring new request."); return; }
        StopActiveFadeCoroutine(); // Dừng fade hiện tại nếu có
        activeFadeCoroutine = StartCoroutine(FadeAndLoadRoutine(sceneName, duration ?? defaultFadeDuration));
    }

    public void FadeAndReloadScene(float? duration = null) {
        if (isFading) { Debug.LogWarning("SceneFader: Already fading, ignoring new request."); return; }
         StopActiveFadeCoroutine();
        activeFadeCoroutine = StartCoroutine(FadeAndLoadRoutine(SceneManager.GetActiveScene().name, duration ?? defaultFadeDuration));
    }

    // Hàm dừng Coroutine fade đang chạy (nếu có)
    private void StopActiveFadeCoroutine() {
         if (activeFadeCoroutine != null) {
             StopCoroutine(activeFadeCoroutine);
             activeFadeCoroutine = null;
             isFading = false; // Reset cờ khi dừng cưỡng bức
             Debug.Log("Stopped active fade coroutine.");
         }
    }


    // Coroutine FadeRoutine dùng Lerp thủ công (giữ nguyên)
    private IEnumerator FadeRoutine(float startAlpha, float targetAlpha, float duration, bool blockRaycasts)
    {
        if (fadeCanvasGroup == null) yield break;

        isFading = true;
        fadeCanvasGroup.blocksRaycasts = blockRaycasts;
        float timer = 0f;
        startAlpha = fadeCanvasGroup.alpha; // Lấy alpha hiện tại

        while (timer < duration) {
            timer += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(timer / duration));
            yield return null;
        }
        fadeCanvasGroup.alpha = targetAlpha;
        fadeCanvasGroup.blocksRaycasts = (targetAlpha == 1f);
        isFading = false;
        activeFadeCoroutine = null; // Coroutine đã hoàn thành
        // Debug.Log($"Fade complete. Target Alpha: {targetAlpha}");
    }

    // Coroutine Fade Out và Load Scene (giữ nguyên)
    private IEnumerator FadeAndLoadRoutine(string sceneName, float duration)
    {
        isFading = true; // Đặt cờ isFading ở đây
        if (loadingIndicator != null) loadingIndicator.SetActive(true);

        // Gọi và đợi Fade Out hoàn thành
        yield return StartCoroutine(FadeRoutine(fadeCanvasGroup.alpha, 1f, duration, true)); // <<< Dùng alpha hiện tại làm start

        yield return null; // Chờ 1 frame

        Debug.Log($"Loading Scene: {sceneName}");
        SceneManager.LoadScene(sceneName);

        // <<< Không cần gọi FadeIn ở đây nữa, OnSceneLoaded sẽ xử lý >>>

        // Reset trạng thái sau khi load (có thể không cần nếu OnSceneLoaded xử lý)
        // isFading = false; // OnSceneLoaded sẽ gọi FadeIn và đặt lại isFading
        // activeFadeCoroutine = null;
        if (loadingIndicator != null) loadingIndicator.SetActive(false);
    }
}