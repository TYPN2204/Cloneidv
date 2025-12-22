using UnityEngine;
using System.Collections;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Jellyfish : MonoBehaviour
{
    [Header("Data")]
    public int jellyLevel = 0;

    public bool HasMerged { get; private set; } = false;
    public bool IsMerging { get; private set; } = false;
    [HideInInspector] public bool isSettled = false;

    Rigidbody2D rb;
    Collider2D col;
    SpriteRenderer sr;
    private int settleFrameCounter = 0;
    private float boundaryPushForce = 5.0f;
    private bool isFlashing = false;

    void Awake()
    {
        rb = GetComponentInChildren<Rigidbody2D>();
        col = GetComponentInChildren<Collider2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        if(rb) rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void FixedUpdate()
    {
        if (IsMerging || rb == null) return;
        ApplySoftBoundaries();
        CheckSettle();

        // Tự động reset màu nếu không được gọi flash trong frame này
        if (isFlashing)
        {
            StartCoroutine(ResetFlashFrame());
        }
    }

    IEnumerator ResetFlashFrame()
    {
        yield return new WaitForEndOfFrame();
        isFlashing = false;
        if(sr) sr.color = Color.white;
    }

    public void SetFlashColor(Color color)
    {
        if (sr)
        {
            sr.color = color;
            isFlashing = true;
        }
    }

    void ApplySoftBoundaries()
    {
        if (DeepSeaGameManager.Instance == null) return;
        float minX = DeepSeaGameManager.Instance.GetTankMinX();
        float maxX = DeepSeaGameManager.Instance.GetTankMaxX();
        float myRadius = GetWorldRadius();
        
        if (transform.position.x - myRadius < minX)
            rb.AddForce(Vector2.right * boundaryPushForce * (minX - (transform.position.x - myRadius)), ForceMode2D.Force);
        else if (transform.position.x + myRadius > maxX)
            rb.AddForce(Vector2.left * boundaryPushForce * ((transform.position.x + myRadius) - maxX), ForceMode2D.Force);
    }

    void CheckSettle()
    {
        if (rb.velocity.sqrMagnitude < 0.0025f)
        {
            settleFrameCounter++;
            if (settleFrameCounter > 10) isSettled = true;
        }
        else
        {
            settleFrameCounter = 0;
            isSettled = false;
        }
    }

    public float GetWorldRadius()
    {
        if (col is CircleCollider2D cc) return cc.radius * transform.lossyScale.x;
        if (col != null) return col.bounds.extents.x;
        return 0.5f;
    }

    public void PlaySpawnAnimation(Vector3 targetScale)
    {
        transform.localScale = Vector3.zero;
        transform.DOScale(targetScale, 0.2f).SetEase(Ease.OutQuad)
            .OnComplete(() => {
                Vector3 punch = new Vector3(targetScale.x * 0.2f, -targetScale.y * 0.2f, 0);
                transform.DOPunchScale(punch, 0.25f, 2, 0.5f);
            });
        
        if (rb) rb.isKinematic = false; 
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (HasMerged || IsMerging) return;
        Jellyfish other = collision.gameObject.GetComponent<Jellyfish>();
        if (other == null && collision.transform.parent != null)
            other = collision.transform.parent.GetComponent<Jellyfish>();

        if (other != null && other.jellyLevel == this.jellyLevel && !other.IsMerging && !other.HasMerged)
        {
            Jellyfish target = (this.transform.position.y < other.transform.position.y) ? this : other;
            Jellyfish mover = (target == this) ? other : this;
            if (DeepSeaGameManager.Instance != null)
                DeepSeaGameManager.Instance.MergeJellies(target, mover);
        }
    }

    public void StartMergeAsTarget(Jellyfish other, int newLevel, Vector3 nextScale)
    {
        if (IsMerging || other.IsMerging) return;
        StartCoroutine(MergeRoutine(other, newLevel, nextScale));
    }

    IEnumerator MergeRoutine(Jellyfish other, int newLevel, Vector3 nextScale)
    {
        IsMerging = true; other.IsMerging = true;
        HasMerged = true; other.HasMerged = true;

        if (rb) { rb.velocity = Vector2.zero; rb.isKinematic = true; }
        if (col) col.enabled = false;
        if (other.rb) { other.rb.velocity = Vector2.zero; other.rb.isKinematic = true; }
        if (other.col) other.col.enabled = false;

        Vector3 targetPos = transform.position;
        float animTime = 0.25f;
        Sequence seq = DOTween.Sequence();
        seq.Append(other.transform.DOMove(targetPos, animTime).SetEase(Ease.InQuad));
        seq.Join(other.transform.DOScale(Vector3.zero, animTime).SetEase(Ease.InQuad));
        seq.Join(transform.DOScale(Vector3.zero, animTime).SetEase(Ease.InQuad));

        if (DeepSeaGameManager.Instance.audioManager != null)
            DeepSeaGameManager.Instance.audioManager.PlayMergeSound(jellyLevel);

        yield return seq.WaitForCompletion();

        Destroy(other.gameObject);
        Destroy(this.gameObject);

        if (DeepSeaGameManager.Instance != null)
        {
            DeepSeaGameManager.Instance.SpawnJellyfish(targetPos, newLevel, true);
        }
    }

    public void Vanish()
    {
        if (HasMerged) return;
        HasMerged = true;
        if (rb) rb.isKinematic = true;
        if (col) col.enabled = false;

        transform.DOScale(Vector3.zero, 0.4f).SetEase(Ease.InQuad)
            .OnComplete(() => Destroy(gameObject));
    }
}