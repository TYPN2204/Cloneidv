using UnityEngine;

public class GameSettings : MonoBehaviour
{
    public static GameSettings Instance { get; private set; }

    public bool IsPVE { get; set; } = true;
    public int Difficulty { get; set; } = 0; // 0: Easy, 1: Medium, 2: Hard

    // Lưu lựa chọn gốc của người chơi
    public int FirstMoveChoice { get; set; } = 0; // 0: Player, 1: AI, 2: Random

    // Lưu kết quả thực tế ai sẽ đi trước (quyết định trong Scene1Manager nếu chọn Random)
    public int ActualFirstPlayer { get; set; } = 0; // 0: Player đi trước, 1: AI đi trước

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}