using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

// RequireComponent không cần thiết nếu dùng mảng VideoPlayer
public class VideoManager : MonoBehaviour
{
    [Header("Video Players Array (Order Important!)")]
    [SerializeField] private VideoPlayer[] videos = new VideoPlayer[4];

    [Header("PVP Specifics")]
    [SerializeField] private SpriteRenderer aiSpriteRendererInVideoScene;
    [SerializeField] private Sprite player2Sprite;

    [Header("Scene Transition")]
    [SerializeField] private string pveSceneName = "Reversi1";
    [SerializeField] private string pvpSceneName = "Reversi_PVP"; // <<< Đảm bảo tên đúng

    // Bỏ videoDuration
    private string nextSceneToLoad;

    void Start()
    {
        if (GameSettings.Instance == null) { LoadCorrectSceneWithErrorCheck(); return; }
        if (videos == null || videos.Length != 4) { Debug.LogError("VideoManager: Videos array not set up."); LoadCorrectSceneWithErrorCheck(); return; }

        // Tắt tất cả video players trước
        foreach (var vp in videos) { if (vp != null && vp.gameObject != null) vp.gameObject.SetActive(false); }

        int videoIndex = -1;
        // Phân nhánh PVE/PVP và xác định index, nextSceneToLoad, đổi sprite
        if (GameSettings.Instance.IsPVE) { /* ... xác định index PVE ... */ nextSceneToLoad = pveSceneName; int choice = GameSettings.Instance.FirstMoveChoice; int actual = GameSettings.Instance.ActualFirstPlayer; if (choice == 0) videoIndex = 0; else if (choice == 1) videoIndex = 1; else { if (actual == 0) videoIndex = 2; else videoIndex = 3; } }
        else { /* ... xử lý PVP ... */ nextSceneToLoad = pvpSceneName; videoIndex = 0; if (aiSpriteRendererInVideoScene != null && player2Sprite != null) { aiSpriteRendererInVideoScene.sprite = player2Sprite; } else { Debug.LogWarning("Cannot swap sprite."); } }

        // Kích hoạt và phát video
        if (videoIndex >= 0 && videoIndex < videos.Length && videos[videoIndex] != null && videos[videoIndex].clip != null)
        {
            Debug.Log($"Playing video index: {videoIndex}");
            videos[videoIndex].gameObject.SetActive(true);
            // <<< Dùng sự kiện thay vì Invoke >>>
            videos[videoIndex].loopPointReached += OnVideoEnd; // Đăng ký sự kiện kết thúc
            videos[videoIndex].isLooping = false; // Đảm bảo không loop
            videos[videoIndex].Play();
        }
        else
        {
            Debug.LogError($"VideoManager: Cannot play video index {videoIndex}. Loading next scene.");
            LoadCorrectSceneWithErrorCheck();
        }
    }

    // Hàm được gọi khi video kết thúc
    void OnVideoEnd(VideoPlayer vp)
    {
         Debug.Log("Video ended.");
         vp.loopPointReached -= OnVideoEnd; // Hủy đăng ký
         LoadCorrectSceneWithErrorCheck(); // Load scene tiếp theo
    }

    // Hàm load scene (gọi Fader)
    void LoadCorrectSceneWithErrorCheck()
    {
        // CancelInvoke không cần nữa

        if (!string.IsNullOrEmpty(nextSceneToLoad))
        {
            Debug.Log($"Fading and loading scene: {nextSceneToLoad}");
            // <<< Gọi SceneFader >>>
            SceneManager.LoadScene(nextSceneToLoad);
        } else {
            Debug.LogError("VideoManager: Next scene name was not set! Fading and loading Scene 1.");
            // <<< Gọi SceneFader >>>
            SceneFader.Instance.FadeAndLoadScene("Reversi Main Menu"); // Fallback về Menu
        }
    }

     void OnDestroy() // Hủy đăng ký sự kiện
     {
         foreach(var vp in videos) {
             if (vp != null) vp.loopPointReached -= OnVideoEnd;
         }
     }
}