using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

public class DeepSeaGameManager : MonoBehaviour
{
    public static DeepSeaGameManager Instance;

    [Header("Jellyfish Prefabs")]
    public GameObject[] jellyfishPrefabs;

    [Header("UI")]
    public Text scoreText;
    public Image nextJellyImage;
    public Canvas gameCanvas;

    [Header("Gameplay State")]
    public int currentScore = 0;
    public int highScore = 0;
    public int currentJellyfishLevel = 0;
    public int nextJellyfishLevel = 0;

    [Header("Core")]
    public AudioManager audioManager;

    [Header("Tank Boundaries")]
    public EdgeCollider2D tankEdgeCollider;
    private float tankMinX = -3f;
    private float tankMaxX = 3f;

    [Header("Bomb Item")]
    public GameObject bombPrefab;
    public GameObject darkOverlay;
    public float bombRadius = 3.0f;
    public AudioClip bombCountdownClip;
    public AudioClip bombExplodeClip;
    public bool IsBombMode { get; private set; } = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (audioManager == null) audioManager = FindObjectOfType<AudioManager>();

        if (tankEdgeCollider == null)
        {
            GameObject tank = GameObject.Find("JellyfishTankCollider");
            if (tank != null) tankEdgeCollider = tank.GetComponent<EdgeCollider2D>();
        }

        if (tankEdgeCollider != null)
        {
            tankMinX = tankEdgeCollider.bounds.min.x;
            tankMaxX = tankEdgeCollider.bounds.max.x;
        }

        if (darkOverlay) darkOverlay.SetActive(false);
    }

    void Start()
    {
        highScore = PlayerPrefs.GetInt("Highscore", 0);
    }

    public void StartGame()
    {
        currentScore = 0;
        UpdateScoreUI();
        PrepareInitialJellyfish();
        if (gameCanvas != null) gameCanvas.gameObject.SetActive(true);
        IsBombMode = false;
        if (darkOverlay) darkOverlay.SetActive(false);
    }

    // --- BOMB LOGIC ---

    public void ActivateBombMode()
    {
        if (AnyMerging()) return;
        if (bombPrefab == null) return;

        IsBombMode = !IsBombMode;

        if (darkOverlay)
        {
            darkOverlay.SetActive(IsBombMode);
            if (IsBombMode) darkOverlay.transform.SetAsFirstSibling();
        }
    }

    public void SpawnBomb(Vector3 worldPosition)
    {
        IsBombMode = false;
        if (darkOverlay) darkOverlay.SetActive(false);

        // Spawn Bom
        GameObject bomb = Instantiate(bombPrefab, worldPosition, Quaternion.identity);
        
        // Scale theo Prefab gốc
        bomb.transform.localScale = bombPrefab.transform.localScale;

        // Gắn/Lấy Controller và cài đặt
        BombController bc = bomb.GetComponent<BombController>();
        if (bc == null) bc = bomb.AddComponent<BombController>();

        // Truyền thông số sang cho Bom tự xử lý
        bc.Initialize(bombRadius, bombCountdownClip);
        
        // Đăng ký sự kiện nổ để xử lý âm thanh và xóa sứa
        bc.OnExplode = HandleBombExplosion;
    }

    // Hàm callback khi bom nổ
    void HandleBombExplosion(Vector3 center, float radius)
    {
        if (audioManager != null && bombExplodeClip != null)
            audioManager.GetComponent<AudioSource>().PlayOneShot(bombExplodeClip);

        // Tìm và hủy sứa
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (var hit in hits)
        {
            if (hit == null) continue;
            Jellyfish jelly = hit.GetComponent<Jellyfish>();
            if (jelly == null && hit.transform.parent != null)
                jelly = hit.transform.parent.GetComponent<Jellyfish>();

            if (jelly != null && !jelly.IsMerging)
            {
                jelly.Vanish();
            }
        }
    }

    // --- SPAWN & MERGE ---

    void PrepareInitialJellyfish()
    {
        int maxLevel = Mathf.Min(5, jellyfishPrefabs.Length);
        currentJellyfishLevel = Random.Range(0, maxLevel);
        PrepareNextJelly();
    }

    public void PrepareNextJelly()
    {
        int maxLevel = Mathf.Min(5, jellyfishPrefabs.Length);
        nextJellyfishLevel = Random.Range(0, maxLevel);
    }

    public void OnDropJellyfish(Vector3 dropPosition)
    {
        SpawnJellyfish(dropPosition, currentJellyfishLevel, false);
        currentJellyfishLevel = nextJellyfishLevel;
        PrepareNextJelly();
    }

    public GameObject SpawnJellyfish(Vector3 worldPosition, int jellyLevel, bool isMergeSpawn = false)
    {
        if (jellyLevel < 0 || jellyLevel >= jellyfishPrefabs.Length) return null;
        GameObject prefab = jellyfishPrefabs[jellyLevel];
        if (prefab == null) return null;

        Vector3 targetScale = prefab.transform.localScale;

        GameObject instance = Instantiate(prefab, worldPosition, Quaternion.identity);
        Jellyfish jelly = instance.GetComponent<Jellyfish>();
        if (jelly != null) jelly.jellyLevel = jellyLevel;

        if (isMergeSpawn)
        {
            instance.transform.localScale = Vector3.zero;
            Rigidbody2D rb = instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.velocity = Vector2.zero;
            }
            if (jelly != null) jelly.PlaySpawnAnimation(targetScale);
        }
        else
        {
            instance.transform.localScale = targetScale;
            ClampPositionInsideTank(instance);
        }

        return instance;
    }

    public void MergeJellies(Jellyfish keepTarget, Jellyfish mover)
    {
        if (keepTarget == null || mover == null) return;
        
        int newLevel = Mathf.Clamp(keepTarget.jellyLevel + 1, 0, jellyfishPrefabs.Length - 1);
        Vector3 nextScale = Vector3.one;
        if (newLevel < jellyfishPrefabs.Length) 
            nextScale = jellyfishPrefabs[newLevel].transform.localScale;

        keepTarget.StartMergeAsTarget(mover, newLevel, nextScale);
        UpdateScore((newLevel + 1) * 10);
    }

    void ClampPositionInsideTank(GameObject obj)
    {
        float radius = 0.5f;
        var col = obj.GetComponent<Collider2D>();
        if (col != null) radius = col.bounds.extents.x;

        Vector3 pos = obj.transform.position;
        float min = GetTankMinX() + radius;
        float max = GetTankMaxX() - radius;
        pos.x = Mathf.Clamp(pos.x, min, max);
        obj.transform.position = pos;
    }

    public void UpdateScore(int addScore)
    {
        currentScore += addScore;
        UpdateScoreUI();
        if (currentScore > highScore)
        {
            highScore = currentScore;
            PlayerPrefs.SetInt("Highscore", highScore);
        }
    }

    public void UpdateScoreUI()
    {
        if (scoreText != null) scoreText.text = currentScore.ToString();
    }

    public bool AnyMerging()
    {
        var all = FindObjectsOfType<Jellyfish>();
        foreach (var j in all) if (j != null && j.IsMerging) return true;
        return false;
    }

    public float GetTankMinX() => (tankEdgeCollider != null) ? tankEdgeCollider.bounds.min.x : tankMinX;
    public float GetTankMaxX() => (tankEdgeCollider != null) ? tankEdgeCollider.bounds.max.x : tankMaxX;

    public void ExitToMenu()
    {
        currentScore = 0;
        PlayerPrefs.SetInt("Highscore", highScore);
        if (gameCanvas != null) gameCanvas.gameObject.SetActive(false);
        Jellyfish[] allJellies = FindObjectsOfType<Jellyfish>();
        foreach (Jellyfish jelly in allJellies) if (jelly) Destroy(jelly.gameObject);
        GameObject[] bombs = GameObject.FindGameObjectsWithTag("Bomb");
        foreach (var b in bombs) Destroy(b);
    }

    public void TriggerGameOver() 
    { 
        if(audioManager) audioManager.PlayMenuMusic();
        DeepSeaGameOverManager gom = FindObjectOfType<DeepSeaGameOverManager>();
        if (gom != null) gom.ShowGameOver(currentScore);
        currentScore = 0;
    }
}