using UnityEngine;
using System.Collections;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class Jellyfish : MonoBehaviour
{
    [Header("Data")]
    public int jellyLevel = 0;

    // merge / settle state
    public bool HasMerged { get; private set; } = false;
    public bool IsMerging { get; private set; } = false;
    [HideInInspector] public bool isTouchingBottom = false;
    [HideInInspector] public bool isSettled = false;

    Rigidbody2D rb;
    Collider2D col;

    // settle detection params (tune these)
    public float settleSpeedThreshold = 0.06f; // velocity threshold (world units/s)
    public float settlePositionThreshold = 0.002f; // position delta per FixedUpdate (world units)
    public float settleRotationThreshold = 0.5f; // rotation delta per FixedUpdate in degrees
    public int settleFramesRequired = 6; // number of fixed frames under thresholds to mark settled
    int settleFrameCounter = 0;

    const float defaultMergePadding = 0.03f;

    // track previous transform for jitter detection
    Vector2 lastPosition;
    float lastRotationZ;

    // optional: whether to put rigidbody to sleep on settled (recommended)
    public bool sleepOnSettled = true;

    // debug / logging control
    [Header("Debug")]
    public bool debugMode = false;
    public float logThrottleSeconds = 1.0f;
    float lastLogTime = -10f;

    // overlap buffer to reduce allocations
    Collider2D[] overlapBuffer = new Collider2D[8];

    void Awake()
    {
        rb = GetComponentInChildren<Rigidbody2D>();
        col = GetComponentInChildren<Collider2D>();

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        else
            Debug.LogError($"Jellyfish {gameObject.name} missing Rigidbody2D!");
    }

    void OnEnable()
    {
        lastPosition = transform.position;
        lastRotationZ = transform.eulerAngles.z;
    }

    void FixedUpdate()
    {
        if (IsMerging) return;

        // compute deltas
        Vector2 currentPos = transform.position;
        float currentRot = transform.eulerAngles.z;

        float posDelta = Mathf.Abs(currentPos.x - lastPosition.x) + Mathf.Abs(currentPos.y - lastPosition.y);
        float rotDelta = Mathf.Abs(Mathf.DeltaAngle(currentRot, lastRotationZ));

        // If touching bottom or touching other jelly, check combined thresholds to mark settled
        if (isTouchingBottom || IsTouchingOtherJelly())
        {
            bool speedOk = (rb == null) || (rb.velocity.magnitude < settleSpeedThreshold);
            bool posOk = posDelta <= settlePositionThreshold;
            bool rotOk = rotDelta <= settleRotationThreshold;

            if (speedOk && posOk && rotOk)
            {
                settleFrameCounter++;
                if (settleFrameCounter >= settleFramesRequired)
                {
                    if (!isSettled)
                    {
                        isSettled = true;
                        if (debugMode && Time.time - lastLogTime > logThrottleSeconds) { Debug.Log($"{name} settled"); lastLogTime = Time.time; }
                        if (sleepOnSettled && rb != null)
                        {
                            rb.velocity = Vector2.zero;
                            rb.angularVelocity = 0f;
                            rb.Sleep(); // put to sleep — wakes on external collision/force
                        }
                    }
                }
            }
            else
            {
                settleFrameCounter = 0;
                if (isSettled)
                {
                    isSettled = false;
                    if (rb != null && rb.IsSleeping())
                        rb.WakeUp();
                    if (debugMode && Time.time - lastLogTime > logThrottleSeconds) { Debug.Log($"{name} unsettled"); lastLogTime = Time.time; }
                }
            }
        }
        else
        {
            settleFrameCounter = 0;
            if (isSettled)
            {
                isSettled = false;
                if (rb != null && rb.IsSleeping())
                    rb.WakeUp();
                if (debugMode && Time.time - lastLogTime > logThrottleSeconds) { Debug.Log($"{name} unsettled (no contact)"); lastLogTime = Time.time; }
            }
        }

        // store last values for next frame
        lastPosition = currentPos;
        lastRotationZ = currentRot;
    }

    bool IsTouchingOtherJelly()
    {
        float r = GetWorldRadius() + 0.01f;
        int count = Physics2D.OverlapCircleNonAlloc((Vector2)transform.position, r, overlapBuffer);
        for (int i = 0; i < count; i++)
        {
            var h = overlapBuffer[i];
            if (h == null) continue;
            if (h == col) continue;
            if (h.CompareTag("Jellyfish")) return true;
        }
        return false;
    }

    public float GetWorldRadius()
    {
        CircleCollider2D cc = GetComponentInChildren<CircleCollider2D>();
        if (cc != null) return Mathf.Abs(cc.radius * transform.lossyScale.x);
        if (col != null) return Mathf.Max(col.bounds.extents.x, col.bounds.extents.y);
        return 0.5f;
    }

    // IsMoving now considers sleeping and small jitter tolerances
    public bool IsMoving()
    {
        // if rb sleeping or marked settled -> treat as not moving
        if (rb == null) return false;
        if (rb.IsSleeping()) return false;
        if (isSettled) return false;

        // velocity check
        if (rb.velocity.magnitude > Mathf.Max(settleSpeedThreshold * 0.5f, 0.08f)) return true;

        // also check transform delta (use lastPosition/lastRotation measured in FixedUpdate)
        Vector2 posDelta = (Vector2)transform.position - lastPosition;
        float rotDelta = Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.z, lastRotationZ));
        if (posDelta.sqrMagnitude > (settlePositionThreshold * settlePositionThreshold)) return true;
        if (rotDelta > settleRotationThreshold) return true;

        return false;
    }

    public bool IsSettled() => isSettled;

    // Detect bottom contact by checking contact normals: if any contact normal has y > threshold -> treat as bottom contact
    void OnCollisionEnter2D(Collision2D collision)
    {
        ParseCollisionForBottom(collision);

        // existing merge detection logic follows (if it collides with another jelly)
        if (this.HasMerged) return;

        Jellyfish other = collision.gameObject.GetComponent<Jellyfish>();
        if (other == null && collision.transform.parent != null)
            other = collision.transform.parent.GetComponent<Jellyfish>();

        if (other != null && other.jellyLevel == this.jellyLevel && !other.HasMerged && !this.HasMerged)
        {
            // prevent bounce
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.isKinematic = true;
            }
            Rigidbody2D otherRb = other.GetComponentInChildren<Rigidbody2D>();
            if (otherRb != null)
            {
                otherRb.velocity = Vector2.zero;
                otherRb.angularVelocity = 0f;
                otherRb.isKinematic = true;
            }

            // choose keep target = lower Y (so upper moves)
            Jellyfish target = (this.transform.position.y < other.transform.position.y) ? this : other;
            Jellyfish mover = (target == this) ? other : this;

            if (DeepSeaGameManager.Instance != null)
                DeepSeaGameManager.Instance.MergeJellies(target, mover);
            else
                StartCoroutine(LocalMergeRoutine(target, mover));
        }
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        ParseCollisionForBottom(collision);
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        // clear bottom flag — OnCollisionStay/Enter will set it again when appropriate
        isTouchingBottom = false;
    }

    void ParseCollisionForBottom(Collision2D collision)
    {
        foreach (var contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isTouchingBottom = true;
                if (rb != null && rb.IsSleeping()) rb.WakeUp();
                return;
            }
        }
    }

    IEnumerator LocalMergeRoutine(Jellyfish keepTarget, Jellyfish mover)
    {
        yield return null;
        keepTarget.StartMergeAsTarget(mover, Mathf.Clamp(keepTarget.jellyLevel + 1, 0, 10), null, defaultMergePadding);
    }

    /// <summary>
    /// Called by DeepSeaGameManager.MergeJellies to perform safe merge (keep this as target center).
    /// </summary>
    public void StartMergeAsTarget(Jellyfish other, int newLevel, EdgeCollider2D tankCollider, float padding = defaultMergePadding)
    {
        if (IsMerging || other == null || other.IsMerging) return;
        StartCoroutine(MergeRoutine(other, newLevel, tankCollider, padding));
    }

    IEnumerator MergeRoutine(Jellyfish other, int newLevel, EdgeCollider2D tankCollider, float padding)
    {
        IsMerging = true;
        other.IsMerging = true;
        HasMerged = true;
        other.HasMerged = true;

        // ensure both awake and frozen for deterministic tween
        if (rb != null) { rb.WakeUp(); rb.velocity = Vector2.zero; rb.angularVelocity = 0f; rb.isKinematic = true; }
        if (col != null) col.enabled = false;
        if (other.rb != null) { other.rb.WakeUp(); other.rb.velocity = Vector2.zero; other.rb.angularVelocity = 0f; other.rb.isKinematic = true; }
        if (other.col != null) other.col.enabled = false;

        // compute safe target: start from keep-target center
        Vector2 target = transform.position;

        // compute expected merged radius (prefab-based if available)
        float mergedRadius = GetWorldRadius();
        if (DeepSeaGameManager.Instance != null && newLevel >= 0 && newLevel < DeepSeaGameManager.Instance.jellyfishPrefabs.Length)
        {
            var prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[newLevel];
            if (prefab != null)
            {
                CircleCollider2D pc = prefab.GetComponentInChildren<CircleCollider2D>();
                if (pc != null) mergedRadius = Mathf.Abs(pc.radius * prefab.transform.localScale.x);
                else
                {
                    var sr = prefab.GetComponentInChildren<SpriteRenderer>();
                    if (sr) mergedRadius = Mathf.Max(sr.bounds.extents.x, sr.bounds.extents.y);
                }
            }
        }

        // get tankEdgeCollider if not provided
        if (tankCollider == null && DeepSeaGameManager.Instance != null)
        {
            var tankObj = GameObject.Find("JellyfishTankCollider");
            if (tankObj != null) tankCollider = tankObj.GetComponent<EdgeCollider2D>();
        }

        // push target inward from wall if needed
        if (tankCollider != null)
        {
            Vector2 closest = tankCollider.ClosestPoint(target);
            float distToWall = Vector2.Distance(target, closest);
            if (distToWall < mergedRadius + padding)
            {
                Vector2 dir = (target - closest).normalized;
                if (dir == Vector2.zero) dir = Vector2.up;
                target += dir * (mergedRadius + padding - distToWall);
            }
        }
        else if (DeepSeaGameManager.Instance != null)
        {
            float minX = DeepSeaGameManager.Instance.GetTankMinX();
            float maxX = DeepSeaGameManager.Instance.GetTankMaxX();
            target.x = Mathf.Clamp(target.x, minX + mergedRadius + padding, maxX - mergedRadius - padding);
        }

        // avoid overlap with other jellies
        const int maxIters = 6;
        for (int it = 0; it < maxIters; it++)
        {
            bool moved = false;
            Jellyfish[] others = FindObjectsOfType<Jellyfish>();
            foreach (var o in others)
            {
                if (o == null || o == this || o == other) continue;
                if (o.IsMerging) continue;
                float otherR = o.GetWorldRadius();
                float d = Vector2.Distance(target, o.transform.position);
                float minDist = mergedRadius + otherR + padding;
                if (d < minDist && d > 0.0001f)
                {
                    Vector2 pushDir = (target - (Vector2)o.transform.position).normalized;
                    if (pushDir == Vector2.zero) pushDir = Vector2.up;
                    target += pushDir * (minDist - d);
                    moved = true;
                }
            }

            // re-clamp to tank after pushes
            if (tankCollider != null)
            {
                Vector2 closest = tankCollider.ClosestPoint(target);
                float distToWall = Vector2.Distance(target, closest);
                if (distToWall < mergedRadius + padding)
                {
                    Vector2 dir = (target - closest).normalized;
                    if (dir == Vector2.zero) dir = Vector2.up;
                    target += dir * (mergedRadius + padding - distToWall);
                    moved = true;
                }
            }
            else if (DeepSeaGameManager.Instance != null)
            {
                float minX = DeepSeaGameManager.Instance.GetTankMinX();
                float maxX = DeepSeaGameManager.Instance.GetTankMaxX();
                float clampedX = Mathf.Clamp(target.x, minX + mergedRadius + padding, maxX - mergedRadius - padding);
                if (Mathf.Abs(clampedX - target.x) > 0.001f) { target.x = clampedX; moved = true; }
            }

            if (!moved) break;
        }

        // animate mover -> target and shrink both
        float animTime = 0.35f;
        Sequence seq = DOTween.Sequence();
        seq.Append(other.transform.DOMove(target, animTime).SetEase(Ease.OutQuad));
        seq.Join(other.transform.DOScale(Vector3.zero, animTime).SetEase(Ease.InQuad));
        seq.Join(transform.DOScale(Vector3.zero, animTime).SetEase(Ease.InQuad));

        // Direct audio call now that AudioManager has PlayMergeSound(int)
        if (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.audioManager != null)
        {
            DeepSeaGameManager.Instance.audioManager.PlayMergeSound(jellyLevel);
        }

        seq.Play();
        yield return seq.WaitForCompletion();

        Vector3 spawnPos = target;

        // destroy and spawn merged jelly
        Destroy(other.gameObject);
        Destroy(this.gameObject);

        if (DeepSeaGameManager.Instance != null)
            DeepSeaGameManager.Instance.SpawnJellyfish(spawnPos, newLevel, true);
    }

    void OnDrawGizmosSelected()
    {
        if (IsMerging)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, GetWorldRadius());
        }
    }
}