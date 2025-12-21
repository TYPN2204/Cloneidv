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
            if (IsBombMode)
            {
                // Đẩy nền tối xuống đáy để Dropper nổi lên trên
                darkOverlay.transform.SetAsFirstSibling();
            }
        }
    }

    public void SpawnBomb(Vector3 worldPosition)
    {
        IsBombMode = false;
        if (darkOverlay) darkOverlay.SetActive(false);

        GameObject bomb = Instantiate(bombPrefab, worldPosition, Quaternion.identity);
        
        // Scale bom nhỏ lại (0.4f) để không quá to
        bomb.transform.localScale = Vector3.one * 0.4f; 

        StartCoroutine(BombRoutine(bomb));
    }

    IEnumerator BombRoutine(GameObject bomb)
    {
        if (audioManager != null && bombCountdownClip != null)
            audioManager.GetComponent<AudioSource>().PlayOneShot(bombCountdownClip);

        // Chờ 3 giây
        yield return new WaitForSeconds(3.0f);

        if (bomb != null)
        {
            StartCoroutine(ExplodeSequence(bomb));
        }
    }

    IEnumerator ExplodeSequence(GameObject bomb)
    {
        Vector3 center = bomb.transform.position;
        
        // 1. Bom thu nhỏ dần về 0 (trong 0.2s)
        bomb.transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack);
        
        if (audioManager != null && bombExplodeClip != null)
            audioManager.GetComponent<AudioSource>().PlayOneShot(bombExplodeClip);
        
        Destroy(bomb, 0.25f);

        // 2. Chờ 0.5 giây sau khi bom bắt đầu thu nhỏ
        yield return new WaitForSeconds(0.5f);

        // 3. Kích hoạt sứa biến mất
        TriggerJellyVanish(center);
    }

    void TriggerJellyVanish(Vector3 center)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(center, bombRadius);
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

        // Lấy Scale chuẩn từ Prefab
        Vector3 targetScale = prefab.transform.localScale;

        GameObject instance = Instantiate(prefab, worldPosition, Quaternion.identity);
        Jellyfish jelly = instance.GetComponent<Jellyfish>();
        if (jelly != null) jelly.jellyLevel = jellyLevel;

        if (isMergeSpawn)
        {
            // Bắt đầu từ 0 -> Tween lên Scale chuẩn
            instance.transform.localScale = Vector3.zero;

            Rigidbody2D rb = instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.velocity = Vector2.zero;
            }

            // Gọi PlaySpawnAnimation bên Jellyfish với Scale chuẩn
            if (jelly != null) jelly.PlaySpawnAnimation(targetScale);
        }
        else
        {
            // Set scale chuẩn ngay lập tức nếu thả thường
            instance.transform.localScale = targetScale;
            ClampPositionInsideTank(instance);
        }

        return instance;
    }

    public void MergeJellies(Jellyfish keepTarget, Jellyfish mover)
    {
        if (keepTarget == null || mover == null) return;
        
        int newLevel = Mathf.Clamp(keepTarget.jellyLevel + 1, 0, jellyfishPrefabs.Length - 1);
        
        // Lấy Scale chuẩn của cấp tiếp theo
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
        if (audioManager != null) audioManager.PlayMenuMusic();
        DeepSeaGameOverManager gom = FindObjectOfType<DeepSeaGameOverManager>();
        if (gom != null) gom.ShowGameOver(currentScore);
        currentScore = 0;
    }
}