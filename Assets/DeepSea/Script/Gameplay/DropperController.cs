using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

/// <summary>
/// DropperController with drop cooldown and merge-aware refresh logic:
/// - after a drop, previews (current/next) do NOT update until cooldown expires OR until all merges finish (whichever comes first).
/// - while waiting, player cannot drop again.
/// - if merges start and then finish, refresh immediately when no merges remain.
/// - IMPORTANT CHANGE: after cooldown expires, dropping is allowed even if some jelly objects are still lightly rolling/jittering.
///   Drops are still blocked while any merge is in progress.
/// </summary>
public class DropperController : MonoBehaviour
{
    [Header("UI References")]
    public Image currentJellyfishImage;
    public Image nextJellyfishImage;
    public Text scoreText;

    [Header("Movement Settings")]
    public float minX = -300f;
    public float maxX = 300f;
    public float dropperY = 444.7f;

    [Header("Drop Settings")]
    public Transform spawnPoint;
    public float dropCooldownSeconds = 0.5f; // time between drops

    private bool isDropperActive = false;
    private Canvas parentCanvas;
    private RectTransform rectTransform;
    private Image dropperImage;

    private Sprite cachedCurrentSprite;
    private Vector3 cachedCurrentScale;

    private Camera mainCamera;

    // cooldown / lock state
    bool dropLocked = false;
    float lastDropTime = -999f;
    Coroutine refreshCoroutine = null;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        dropperImage = GetComponent<Image>();
        mainCamera = Camera.main;

        if (dropperImage != null)
        {
            dropperImage.raycastTarget = true;
        }
    }

    private void Start()
    {
        parentCanvas = GetComponentInParent<Canvas>();
        ResetDropper();
    }

    private void Update()
    {
        if (!isDropperActive || rectTransform == null || parentCanvas == null) return;

        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            Input.mousePosition,
            parentCanvas.worldCamera,
            out localPoint
        );
        float clampedX = Mathf.Clamp(localPoint.x, minX, maxX);
        Vector2 newPos = rectTransform.anchoredPosition;
        newPos.x = clampedX;
        newPos.y = dropperY;
        rectTransform.anchoredPosition = newPos;

        if (isDropperActive && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)))
        {
            // If we're locked (cooldown or waiting for refresh) -> block
            if (dropLocked)
            {
                Debug.Log("Drop locked: cooldown active or waiting for merges to finish.");
                if (rectTransform != null) rectTransform.DOPunchAnchorPos(new Vector2(8f, 0f), 0.2f, 6, 1f);
                return;
            }

            // Block if merges currently in progress (merging override)
            if (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.AnyMerging())
            {
                Debug.Log("CANNOT DROP: merge(s) in progress.");
                if (rectTransform != null) rectTransform.DOPunchAnchorPos(new Vector2(10f, 0f), 0.25f, 8, 1f);
                return;
            }

            // Otherwise allow drop even if jellies are still slightly moving/jittering.
            DropJellyfish();
        }
    }

    public void StartDropperSequence()
    {
        Debug.Log("StartDropperSequence called!");

        if (nextJellyfishImage != null) nextJellyfishImage.gameObject.SetActive(true);
        if (scoreText != null) scoreText.gameObject.SetActive(true);

        LoadCurrentJellyfish();

        if (rectTransform != null)
        {
            rectTransform.DOAnchorPosY(dropperY, 0.6f).SetEase(Ease.OutQuad);
        }

        DOVirtual.DelayedCall(0.6f, () =>
        {
            isDropperActive = true;
            Debug.Log("Dropper is Active!");
        });
    }

    public void LoadCurrentJellyfish()
    {
        if (DeepSeaGameManager.Instance == null) return;

        int currentLevel = DeepSeaGameManager.Instance.currentJellyfishLevel;
        Debug.Log($"Loading CURRENT jellyfish level: {currentLevel}");

        if (currentLevel >= 0 && currentLevel < DeepSeaGameManager.Instance.jellyfishPrefabs.Length)
        {
            GameObject prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[currentLevel];
            if (prefab != null)
            {
                SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    cachedCurrentSprite = sr.sprite;
                    cachedCurrentScale = prefab.transform.localScale;

                    if (currentJellyfishImage != null)
                    {
                        currentJellyfishImage.enabled = true;
                        currentJellyfishImage.sprite = cachedCurrentSprite;
                        currentJellyfishImage.preserveAspect = true;
                        currentJellyfishImage.SetNativeSize();

                        currentJellyfishImage.transform.localScale = Vector3.zero;
                        currentJellyfishImage.transform.DOScale(cachedCurrentScale, 0.4f).SetEase(Ease.OutBack);
                    }
                }
            }
        }
        UpdateNextJellyfishPreview();
    }

    private void UpdateNextJellyfishPreview()
    {
        if (DeepSeaGameManager.Instance == null || nextJellyfishImage == null) return;
        int previewLevel = DeepSeaGameManager.Instance.nextJellyfishLevel;
        if (previewLevel >= 0 && previewLevel < DeepSeaGameManager.Instance.jellyfishPrefabs.Length)
        {
            GameObject prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[previewLevel];
            if (prefab != null)
            {
                SpriteRenderer sr = prefab.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    nextJellyfishImage.sprite = sr.sprite;
                    Vector3 prefabScale = prefab.transform.localScale;
                    nextJellyfishImage.preserveAspect = true;
                    nextJellyfishImage.SetNativeSize();

                    nextJellyfishImage.transform.localScale = Vector3.zero;
                    nextJellyfishImage.transform.DOScale(prefabScale, 0.3f).SetEase(Ease.OutBack);
                }
            }
        }
    }

    public void DropJellyfish()
    {
        Debug.Log($"Dropping jellyfish at X: {rectTransform.anchoredPosition.x}");

        // hide current preview immediately
        if (currentJellyfishImage != null)
        {
            currentJellyfishImage.enabled = false;
            currentJellyfishImage.transform.DOKill();
        }

        Vector3 worldSpawnPos = CalculateWorldSpawnPosition();

        // call DeepSeaGameManager to spawn and advance levels
        if (DeepSeaGameManager.Instance != null)
            DeepSeaGameManager.Instance.OnDropJellyfish(worldSpawnPos);

        // lock dropper & start refresh waiter (previews will be updated when allowed)
        if (refreshCoroutine != null) StopCoroutine(refreshCoroutine);
        refreshCoroutine = StartCoroutine(RefreshAfterDrop());
    }

    // Waits until either cooldown elapsed OR merges occur-and-finish (merge overrides cooldown)
    IEnumerator RefreshAfterDrop()
    {
        dropLocked = true;
        lastDropTime = Time.time;
        float endTime = lastDropTime + dropCooldownSeconds;

        // If a merge is currently in progress or begins, wait for all merges to finish and return immediately
        // Otherwise wait until cooldown endTime
        while (true)
        {
            bool anyMerging = (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.AnyMerging());
            if (anyMerging)
            {
                // wait until no merges
                while (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.AnyMerging())
                    yield return null;
                break; // immediate return when merges finished
            }

            // no merges currently; if cooldown elapsed -> break
            if (Time.time >= endTime) break;

            // otherwise continue waiting
            yield return null;
        }

        // refresh UI previews immediately
        LoadCurrentJellyfish();

        dropLocked = false;
        refreshCoroutine = null;
    }

    private Vector3 CalculateWorldSpawnPosition()
    {
        if (spawnPoint == null || mainCamera == null)
        {
            Debug.LogError("SpawnPoint hoặc MainCamera chưa được gán!");
            return Vector3.zero;
        }

        Vector3 spawnPointScreenPos = mainCamera.WorldToScreenPoint(spawnPoint.position);
        float mouseX = Input.mousePosition.x;
        Vector3 dropScreenPosition = new Vector3(mouseX, spawnPointScreenPos.y, spawnPointScreenPos.z);
        Vector3 worldSpawnPos = mainCamera.ScreenToWorldPoint(dropScreenPosition);
        worldSpawnPos.z = 0;
        return worldSpawnPos;
    }

    public void ResetDropper()
    {
        Debug.Log("Resetting Dropper...");
        isDropperActive = false;

        if (rectTransform != null) rectTransform.DOKill();
        if (currentJellyfishImage != null)
        {
            currentJellyfishImage.transform.DOKill();
            currentJellyfishImage.enabled = false;
        }

        if (nextJellyfishImage != null) nextJellyfishImage.gameObject.SetActive(false);
        if (scoreText != null) scoreText.gameObject.SetActive(false);

        if (rectTransform != null)
        {
            Vector2 pos = rectTransform.anchoredPosition;
            pos.y = dropperY + 700f;
            pos.x = 0;
            rectTransform.anchoredPosition = pos;
        }
    }
}