using UnityEngine;
using DG.Tweening;
using System.Collections;

public class BombItem : MonoBehaviour
{
    [Header("Settings")]
    public float countdownTime = 3f;
    void Start()
    {
        // Hiệu ứng nhấp nháy màu đỏ cảnh báo
        var sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            // Nhấp nháy sang màu đỏ trong 3 giây (thời gian nổ set trong GameManager)
            sr.DOColor(Color.red, 0.5f).SetLoops(6, LoopType.Yoyo);
        }
    }
    
    // Script này chỉ đóng vai trò giữ data nếu cần thiết sau này
    // Tạm thời để trống vì GameManager đã handle toàn bộ lifecycle của quả bom này thông qua StartCoroutine(BombRoutine(bomb));
}