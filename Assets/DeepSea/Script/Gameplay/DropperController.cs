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

    // State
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
        if (dimmerPanel != null) dimmerPanel.gameObject.SetActive(false);
        ResetDropper();
    }

    private void Update()
    {
        if (!isDropperActive || rectTransform == null || parentCanvas == null) return;

        // 1. Di chuyển Dropper
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentCanvas.transform as RectTransform,
            Input.mousePosition,
            parentCanvas.worldCamera,
            out localPoint
        );
        float clampedX = Mathf.Clamp(localPoint.x, minX, maxX);
        rectTransform.anchoredPosition = new Vector2(clampedX, dropperY);

        // 2. Click Handling
        if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
        {
            // CHECK 1: Nếu đang click vào Button (UI) thì KHÔNG làm gì cả
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return; 
            }

            // CHECK 2: Logic Thả
            if (isBombMode)
            {
                // Ở chế độ Bom, luôn cho phép thả (miễn là không click vào UI)
                DropBomb();
            }
            else if (CanDropNormal())
            {
                // Ở chế độ thường, phải check cooldown và merge
                DropJellyfish();
            }
            else
            {
                // Nếu click mà không thả được -> Rung nhẹ feedback
                if(rectTransform) rectTransform.DOPunchAnchorPos(new Vector2(5f, 0), 0.15f, 10, 1);
            }
        }
    }

    private bool CanDropNormal()
    {
        if (dropLocked) return false;
        if (Time.time - lastDropTime < dropCooldownSeconds) return false;
        // Logic chặn Spam: Không cho thả nếu dưới bể đang merge
        if (DeepSeaGameManager.Instance.AnyMerging()) return false; 
        return true;
    }

    // --- BOMB MODE ---

    public void ActivateBombMode()
    {
        // Không cho bật nếu đang merge hoặc đang cooldown khóa
        if (isBombMode || dropLocked || DeepSeaGameManager.Instance.AnyMerging()) return;

        isBombMode = true;
        
        // Visual UI
        if (dimmerPanel != null) dimmerPanel.gameObject.SetActive(true);

        // Đổi hình trên cần cẩu thành Bom
        if (currentJellyfishImage != null && bombPrefab != null)
        {
            var bombSprite = bombPrefab.GetComponentInChildren<SpriteRenderer>();
            if (bombSprite != null)
            {
                currentJellyfishImage.enabled = true;
                currentJellyfishImage.sprite = bombSprite.sprite;
                currentJellyfishImage.SetNativeSize();
                
                // Bom thì scale nhỏ lại chút cho vừa mắt (0.5), không cần to như prefab gốc
                currentJellyfishImage.transform.localScale = Vector3.one * 0.5f; 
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

    // --- JELLYFISH MODE ---

    private void DropJellyfish()
    {
        Vector3 spawnPos = CalculateWorldSpawnPosition();
        DeepSeaGameManager.Instance.OnDropJellyfish(spawnPos);

        // Ẩn ngay khi thả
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
        
        // 1. Chờ cooldown tối thiểu
        yield return new WaitForSeconds(dropCooldownSeconds);

        // 2. Chờ cho đến khi bể ổn định (không còn merge)
        while (DeepSeaGameManager.Instance != null && DeepSeaGameManager.Instance.AnyMerging())
        {
            yield return null;
        }

        // 3. Load sứa mới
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
                
                // --- FIX SCALE SỨA TRÊN DROPPER ---
                // Dùng chính xác LocalScale của Prefab
                Vector3 targetScale = prefab.transform.localScale;

                // Reset về 0 rồi Tween lên targetScale
                currentJellyfishImage.transform.localScale = Vector3.zero;
                currentJellyfishImage.transform.DOScale(targetScale, 0.4f).SetEase(Ease.OutBack);
            }
        }
        UpdateNextPreview();
    }

    void UpdateNextPreview()
    {
        if (nextJellyfishImage == null) return;
        int lvl = DeepSeaGameManager.Instance.nextJellyfishLevel;
        var prefab = DeepSeaGameManager.Instance.jellyfishPrefabs[lvl];
        if (prefab)
        {
            nextJellyfishImage.sprite = prefab.GetComponentInChildren<SpriteRenderer>().sprite;
            nextJellyfishImage.SetNativeSize();
            // Next Jelly thì để nhỏ hơn chút (0.7) cho đỡ chiếm chỗ
            nextJellyfishImage.transform.localScale = prefab.transform.localScale * 0.7f; 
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