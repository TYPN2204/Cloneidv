using UnityEngine;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(Collider2D))]
public class BombController : MonoBehaviour
{
    [Header("Settings")]
    public float countdownTime = 3.0f;
    public float explodeRadius = 3.0f; // giá trị đặt bởi GameManager khi spawn

    [Header("References")]
    public Transform rangeIndicator;            // phải là child của Bomb prefab
    public SpriteRenderer bombSpriteRenderer;  // sprite của quả bom (child hoặc root)

    // Nội bộ
    private bool isArmed = false;
    private float timer = 0f;
    private AudioSource audioSource;
    private SpriteRenderer rangeSr;
    private CircleCollider2D rangeCollider;

    // Callback để gọi về GameManager khi nổ
    public System.Action<Vector3, float> OnExplode;

    // Gọi bởi GameManager sau khi Instantiate
    public void Initialize(float radius, AudioClip countdownClip)
    {
        explodeRadius = radius;

        if (rangeIndicator == null)
            Debug.LogWarning("BombController: rangeIndicator chưa gán trong Prefab!");

        // tạo AudioSource (dùng cho sound countdown nếu có)
        audioSource = gameObject.AddComponent<AudioSource>();
        if (countdownClip != null) audioSource.PlayOneShot(countdownClip);

        // Thiết lập Range
        if (rangeIndicator != null)
        {
            rangeSr = rangeIndicator.GetComponent<SpriteRenderer>();

            // đảm bảo Range là child và không có rigidbody (nếu có thì remove/ăn ý: phải để là child và không tham gia physics)
            Rigidbody2D rbRange = rangeIndicator.GetComponent<Rigidbody2D>();
            if (rbRange != null)
            {
                DestroyImmediate(rbRange); // remove nếu vô tình có
            }

            // đảm bảo có CircleCollider2D ở Range (isTrigger = true)
            rangeCollider = rangeIndicator.GetComponent<CircleCollider2D>();
            if (rangeCollider == null)
            {
                rangeCollider = rangeIndicator.gameObject.AddComponent<CircleCollider2D>();
                rangeCollider.isTrigger = true;
            }
            rangeCollider.isTrigger = true;

            // Một số prefab knob rất nhỏ -> đặt collider.radius nhỏ (ví dụ 0.1) để khớp sprite gốc,
            // sau đó scale toàn bộ Range để phù hợp explodeRadius.
            // Ta dùng hệ số 40 để bù nếu sprite gốc nhỏ (cậu thử nghiệm thấy phù hợp).
            rangeCollider.radius = 0.1f;

            // Tính scale tổng thể: scaleVal = explodeRadius * SCALE_FACTOR
            // SCALE_FACTOR = 40 (đã thử và phù hợp với knob nhỏ), nếu muốn thay đổi, chỉnh lại đây.
            const float SCALE_FACTOR = 40f;
            float scaleVal = explodeRadius * SCALE_FACTOR;

            // Áp scale - vì rangeIndicator là child, nó sẽ đi theo Bomb khi Bomb di chuyển
            rangeIndicator.localScale = new Vector3(scaleVal, scaleVal, 1f);

            // Tắt hiển thị ban đầu, bật khi armed
            rangeIndicator.gameObject.SetActive(false);
        }
    }

    // Khi bom chạm bất kỳ thứ gì (đáy, sứa, etc.) sẽ armed (bắt đầu countdown)
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isArmed)
        {
            isArmed = true;
            StartCoroutine(CountdownRoutine());
        }
    }

    IEnumerator CountdownRoutine()
    {
        if (rangeIndicator != null) rangeIndicator.gameObject.SetActive(true);

        // Lặp cho đến khi timer đạt countdownTime
        while (timer < countdownTime)
        {
            timer += Time.deltaTime;

            // tốc độ nháy tăng dần
            float flashSpeed = Mathf.Lerp(5f, 20f, timer / countdownTime);
            bool isRedPhase = Mathf.Sin(Time.time * flashSpeed) > 0;
            Color visualColor = isRedPhase ? Color.red : Color.white;

            // nháy bom
            if (bombSpriteRenderer != null) bombSpriteRenderer.color = visualColor;

            // nháy range
            if (rangeSr != null)
            {
                Color rc = Color.red;
                rc.a = isRedPhase ? 0.6f : 0.18f;
                rangeSr.color = rc;
            }

            // highlight targets: dùng chính collider của range để lấy đối tượng đang đè/chạm
            HighlightTargetsByRangeCollider(isRedPhase);

            yield return null;
        }

        Explode();
    }

    // Dùng OverlapCollider trên rangeCollider để lấy chính xác các collider đang "đè lên" vùng Range
    void HighlightTargetsByRangeCollider(bool isRed)
    {
        if (rangeCollider == null)
        {
            // fallback: dùng OverlapCircleAll với explodeRadius (ít chính xác hơn)
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, explodeRadius);
            foreach (var hit in hits)
            {
                if (hit == null) continue;
                Jellyfish j = hit.GetComponent<Jellyfish>() ?? hit.transform.GetComponentInParent<Jellyfish>();
                if (j != null && !j.IsMerging)
                    j.SetFlashColor(isRed ? Color.red : Color.white);
            }
            return;
        }

        // OverlapCollider trả về chính xác các collider đang trùng với collider này (tôn trọng transform & scale)
        List<Collider2D> results = new List<Collider2D>();
        ContactFilter2D filter = new ContactFilter2D();
        filter.NoFilter();
        rangeCollider.OverlapCollider(filter, results);

        foreach (var col in results)
        {
            if (col == null) continue;

            // bỏ qua chính collider của range (nếu có)
            if (col == rangeCollider) continue;

            Jellyfish j = col.GetComponent<Jellyfish>() ?? col.transform.GetComponentInParent<Jellyfish>();
            if (j != null && !j.IsMerging)
            {
                j.SetFlashColor(isRed ? Color.red : Color.white);
            }
        }
    }

    void Explode()
    {
        if (rangeIndicator != null) rangeIndicator.gameObject.SetActive(false);

        // thu nhỏ bom rồi nổ
        transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InQuad).OnComplete(() =>
        {
            // gọi về GameManager để xử lý nổ thực sự (xóa sứa, âm thanh, điểm, v.v.)
            OnExplode?.Invoke(transform.position, explodeRadius);
            Destroy(gameObject);
        });
    }
}