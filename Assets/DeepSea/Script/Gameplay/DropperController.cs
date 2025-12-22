using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;
using System.Collections;

public class DropperController : MonoBehaviour
{
    [Header("UI References")]
    public Image currentJellyfishImage;
    public Image nextJellyfishImage;
    public Text scoreText;

    [Header("Bomb UI")]
    public Image dimmerPanel;

    [Header("Movement Settings")]
    public float minX = -300f;
    public float maxX = 300f;
    public float dropperY = 444.7f;

    [Header("Drop Settings")]
    public Transform spawnPoint;
    public float dropCooldownSeconds = 0.5f;
    public GameObject bombPrefab;

    private bool isDropperActive = false;
    private Canvas parentCanvas;
    private RectTransform rectTransform;
    private Camera mainCamera;

    private bool dropLocked = false;
    private bool isBombMode = false;
    private float lastDropTime = -999f;
    private Coroutine refreshCoroutine = null;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        mainCamera = Camera.main;
    }

    private void Start()
    {
        parentCanvas = GetComponentInParent<Canvas>();
        if (dimmerPanel != null)
        {
            dimmerPanel.raycastTarget = false;
            dimmerPanel.gameObject.SetActive(false);
        }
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
        rectTransform.anchoredPosition = new Vector2(clampedX, dropperY);

        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (isBombMode)
            {
                DropBomb();
            }
            else if (CanDropNormal())
            {
                DropJellyfish();
            }
            else
            {
                rectTransform.DOPunchAnchorPos(new Vector2(5f, 0), 0.15f, 10, 1);
            }
        }
    }

    private bool CanDropNormal()
    {
        if (dropLocked) return false;
        if (Time.time - lastDropTime < dropCooldownSeconds) return false;
        if (DeepSeaGameManager.Instance.AnyMerging()) return false;
        return true;
    }

    public void ActivateBombMode()
    {
        if (isBombMode || dropLocked || DeepSeaGameManager.Instance.AnyMerging()) return;
        isBombMode = true;
        if (dimmerPanel != null) dimmerPanel.gameObject.SetActive(true);
        SetPreviewToBomb();
    }

    private void SetPreviewToBomb()
    {
        if (currentJellyfishImage != null && bombPrefab != null)
        {
            var bombSprite = bombPrefab.GetComponentInChildren<SpriteRenderer>();
            if (bombSprite != null)
            {
                currentJellyfishImage.enabled = true;
                currentJellyfishImage.sprite = bombSprite.sprite;
                // ép kích thước UI chuẩn 140x140 (giữ ratio)
                currentJellyfishImage.SetNativeSize();
                float aspect = currentJellyfishImage.rectTransform.sizeDelta.x / currentJellyfishImage.rectTransform.sizeDelta.y;
                if (aspect > 1) currentJellyfishImage.rectTransform.sizeDelta = new Vector2(140, 140 / aspect);
                else currentJellyfishImage.rectTransform.sizeDelta = new Vector2(140 * aspect, 140);
                currentJellyfishImage.transform.localScale = Vector3.one;
            }
        }
    }

    private void DropBomb()
    {
        if (dimmerPanel != null) dimmerPanel.gameObject.SetActive(false);
        Vector3 spawnPos = CalculateWorldSpawnPosition();
        DeepSeaGameManager.Instance.SpawnBomb(spawnPos);
        isBombMode = false;
        lastDropTime = Time.time;
        StartRefreshCycle();
    }

    private void DropJellyfish()
    {
        Vector3 spawnPos = CalculateWorldSpawnPosition();
        DeepSeaGameManager.Instance.OnDropJellyfish(spawnPos);
        if (currentJellyfishImage != null) currentJellyfishImage.enabled = false;
        lastDropTime = Time.time;
        StartRefreshCycle();
    }

    private void StartRefreshCycle()
    {
        if (refreshCoroutine != null) StopCoroutine(refreshCoroutine);
        refreshCoroutine = StartCoroutine(RefreshRoutine());
    }

    IEnumerator RefreshRoutine()
    {
        dropLocked = true;
        if (currentJellyfishImage != null) currentJellyfishImage.enabled = false;
        yield return new WaitForSeconds(dropCooldownSeconds);
        while (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.AnyMerging())
        {
            yield return null;
        }
        LoadCurrentJellyfish();
        dropLocked = false;
        refreshCoroutine = null;
    }

    private Vector3 CalculateWorldSpawnPosition()
    {
        if (spawnPoint == null || mainCamera == null) return Vector3.zero;
        Vector3 sp = mainCamera.WorldToScreenPoint(spawnPoint.position);
        Vector3 dropScreenPosition = new Vector3(Input.mousePosition.x, sp.y, sp.z);
        Vector3 worldSpawnPos = mainCamera.ScreenToWorldPoint(dropScreenPosition);
        worldSpawnPos.z = 0;
        return worldSpawnPos;
    }

    public void LoadCurrentJellyfish()
    {
        if (DeepSeaGameManager.Instance == null) return;
        int lvl = DeepSeaGameManager.Instance.currentJellyfishLevel;
        if (lvl >= 0 && lvl < DeepSeaGameManager.Instance.jellyfishPrefabs.Length)
        {
            GameObject prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[lvl];
            if (prefab && currentJellyfishImage)
            {
                currentJellyfishImage.sprite = prefab.GetComponentInChildren<SpriteRenderer>().sprite;
                currentJellyfishImage.SetNativeSize();
                currentJellyfishImage.enabled = true;

                // dùng đúng scale prefab
                Vector3 targetScale = prefab.transform.localScale;
                currentJellyfishImage.transform.localScale = Vector3.zero;
                currentJellyfishImage.transform.DOScale(targetScale, 0.4f).SetEase(Ease.OutBack);
            }
        }
        UpdateNextPreview();
    }

    // --- NEXT PREVIEW: POP & BOUNCE ---
    void UpdateNextPreview()
    {
        if (nextJellyfishImage == null) return;
        int lvl = DeepSeaGameManager.Instance.nextJellyfishLevel;
        var prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[lvl];
        if (prefab)
        {
            nextJellyfishImage.sprite = prefab.GetComponentInChildren<SpriteRenderer>().sprite;
            nextJellyfishImage.SetNativeSize();

            // target scale dựa trên prefab (preview nhỏ hơn thực tế)
            Vector3 targetScale = prefab.transform.localScale * 0.7f;

            // start slightly larger then bounce to targetScale
            nextJellyfishImage.transform.localScale = targetScale * 1.25f;
            nextJellyfishImage.transform.DOScale(targetScale, 0.45f).SetEase(Ease.OutBack);
        }
    }

    public void StartDropperSequence()
    {
        isDropperActive = true;
        if (nextJellyfishImage) nextJellyfishImage.gameObject.SetActive(true);
        if (scoreText) scoreText.gameObject.SetActive(true);
        LoadCurrentJellyfish();

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = new Vector2(0, dropperY + 500);
            rectTransform.DOAnchorPosY(dropperY, 0.6f).SetEase(Ease.OutQuad);
        }
    }

    public void ResetDropper()
    {
        isDropperActive = false;
        dropLocked = false;
        isBombMode = false;
        if (refreshCoroutine != null) StopCoroutine(refreshCoroutine);

        if (currentJellyfishImage) currentJellyfishImage.enabled = false;
        if (nextJellyfishImage) nextJellyfishImage.gameObject.SetActive(false);
        if (scoreText) scoreText.gameObject.SetActive(false);
        if (dimmerPanel) dimmerPanel.gameObject.SetActive(false);
    }
}