using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Central DeepSeaGameManager: spawn jellies, orchestrate merges, expose tank bounds and CanDrop logic.
/// </summary>
public class DeepSeaGameManager : MonoBehaviour
{
    public static DeepSeaGameManager Instance;

    [Header("Jellyfish Prefabs theo cấp")]
    public GameObject[] jellyfishPrefabs;

    [Header("UI")]
    public Text scoreText;
    public Image nextJellyImage;
    public Canvas gameCanvas;

    [Header("Gameplay")]
    public int currentScore = 0;
    public int highScore = 0;
    public int currentJellyfishLevel = 0;
    public int nextJellyfishLevel = 0;

    [Header("Core")]
    public AudioManager audioManager;

    [Header("Tank (optional)")]
    public EdgeCollider2D tankEdgeCollider; // assign in Inspector if available
    private float tankMinX;
    private float tankMaxX;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        audioManager = FindObjectOfType<AudioManager>();

        // Prefer inspector-assigned collider; fallback to find by name
        if (tankEdgeCollider == null)
        {
            GameObject tank = GameObject.Find("JellyfishTankCollider");
            if (tank != null)
                tankEdgeCollider = tank.GetComponent<EdgeCollider2D>();
        }

        if (tankEdgeCollider != null)
        {
            tankMinX = tankEdgeCollider.bounds.min.x;
            tankMaxX = tankEdgeCollider.bounds.max.x;
        }
        else
        {
            tankMinX = 0f;
            tankMaxX = 0f;
            Debug.LogWarning("DeepSeaGameManager: JellyfishTankCollider not assigned/found. Safe spawn/clamp will be approximate.");
        }
    }

    void Start()
    {
        highScore = PlayerPrefs.GetInt("Highscore", 0);
    }

    void PrepareInitialJellyfish()
    {
        int maxLevel = Mathf.Min(5, jellyfishPrefabs.Length);
        currentJellyfishLevel = Random.Range(0, maxLevel);
        PrepareNextJelly();
        Debug.Log($"Initial setup: currentJellyfishLevel = {currentJellyfishLevel}, nextJellyfishLevel = {nextJellyfishLevel}");
    }

    public void StartGame()
    {
        Debug.Log("DeepSeaGameManager.StartGame() called!");
        currentScore = 0;
        UpdateScoreUI();
        PrepareInitialJellyfish();
        if (gameCanvas != null) gameCanvas.gameObject.SetActive(true);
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
        if (scoreText != null)
            scoreText.text = currentScore.ToString();
    }

    public void PrepareNextJelly()
    {
        int maxLevel = Mathf.Min(5, jellyfishPrefabs.Length);
        nextJellyfishLevel = Random.Range(0, maxLevel);
        Debug.Log($"PrepareNextJelly: nextJellyfishLevel = {nextJellyfishLevel}");
    }

    /// <summary>
    /// Spawn jelly at world position. If playMergeAnim == true, briefly disable physics and play pop animation.
    /// Clamps spawn X to tank bounds using instance collider + lossyScale for accuracy.
    /// </summary>
    public GameObject SpawnJellyfish(Vector3 worldPosition, int jellyLevel, bool playMergeAnim = false)
    {
        if (jellyfishPrefabs == null || jellyLevel < 0 || jellyLevel >= jellyfishPrefabs.Length)
        {
            Debug.LogError($"SpawnJellyfish: invalid jellyLevel {jellyLevel}");
            return null;
        }

        GameObject prefab = jellyfishPrefabs[jellyLevel];
        if (prefab == null)
        {
            Debug.LogError($"SpawnJellyfish: prefab for level {jellyLevel} is null");
            return null;
        }

        // Instantiate first to get accurate instance bounds & lossyScale
        GameObject instance = Instantiate(prefab, worldPosition, Quaternion.identity);

        // determine world-space radius from CircleCollider2D or sprite bounds
        float instanceRadius = 0.5f;
        CircleCollider2D cc = instance.GetComponentInChildren<CircleCollider2D>();
        if (cc != null)
        {
            instanceRadius = Mathf.Abs(cc.radius * instance.transform.lossyScale.x);
        }
        else
        {
            SpriteRenderer sr = instance.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) instanceRadius = Mathf.Max(sr.bounds.extents.x, sr.bounds.extents.y);
        }

        // clamp X using tank edge bounds if available
        if (tankEdgeCollider != null)
        {
            float safeMinX = tankEdgeCollider.bounds.min.x + instanceRadius + 0.01f;
            float safeMaxX = tankEdgeCollider.bounds.max.x - instanceRadius - 0.01f;
            Vector3 p = instance.transform.position;
            p.x = Mathf.Clamp(p.x, safeMinX, safeMaxX);
            instance.transform.position = p;
        }
        else
        {
            // fallback to stored min/max if any
            if (tankMinX != 0f || tankMaxX != 0f)
            {
                Vector3 p = instance.transform.position;
                p.x = Mathf.Clamp(p.x, tankMinX + instanceRadius + 0.01f, tankMaxX - instanceRadius - 0.01f);
                instance.transform.position = p;
            }
        }

        // set jelly level on component if present
        Jellyfish jelly = instance.GetComponent<Jellyfish>();
        if (jelly != null)
        {
            jelly.jellyLevel = jellyLevel;
        }

        if (playMergeAnim)
        {
            // disable physics for clean pop
            Rigidbody2D rb = instance.GetComponentInChildren<Rigidbody2D>();
            if (rb != null) rb.isKinematic = true;

            Vector3 targetScale = instance.transform.localScale;
            instance.transform.localScale = Vector3.zero;
            instance.transform.DOScale(targetScale, 0.28f).SetEase(Ease.OutBack);

            instance.transform.DOShakeRotation(0.45f, new Vector3(0, 0, 8f), 4, 90)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        if (rb != null) rb.isKinematic = false;
                    });
        }

        Debug.Log($"Spawned jellyfish level {jellyLevel} at {instance.transform.position}");
        return instance;
    }

    public void OnDropJellyfish(Vector3 dropPosition)
    {
        Debug.Log($"OnDropJellyfish: Dropping level {currentJellyfishLevel} at {dropPosition}");
        SpawnJellyfish(dropPosition, currentJellyfishLevel, false);

        // advance to next
        currentJellyfishLevel = nextJellyfishLevel;
        PrepareNextJelly();

        Debug.Log($"After drop: currentJellyfishLevel = {currentJellyfishLevel}, nextJellyfishLevel = {nextJellyfishLevel}");
    }

    /// <summary>
    /// Orchestrate a merge: keepTarget is the jelly that remains (base),
    /// mover is the jelly that will move into it.
    /// </summary>
    public void MergeJellies(Jellyfish keepTarget, Jellyfish mover)
    {
        if (keepTarget == null || mover == null) return;
        if (keepTarget.IsMerging || mover.IsMerging) return;

        int newLevel = Mathf.Clamp(keepTarget.jellyLevel + 1, 0, jellyfishPrefabs.Length - 1);

        float padding = 0.03f;
        keepTarget.StartMergeAsTarget(mover, newLevel, tankEdgeCollider, padding);

        // update score immediately (or handle in Jellyfish if you prefer)
        UpdateScore((newLevel + 1) * 10);
    }

    /// <summary>
    /// CanDrop improved:
    /// - block if any merging
    /// - allow if empty
    /// - allow if any settled
    /// - allow if exactly one jelly and it's nearly stopped
    /// </summary>
    public bool CanDrop()
    {
        Jellyfish[] allJellies = FindObjectsOfType<Jellyfish>();

        // if any merging -> block
        foreach (var j in allJellies)
        {
            if (j != null && j.IsMerging) return false;
        }

        // if empty -> ok
        if (allJellies.Length == 0) return true;

        // if any settled -> ok
        foreach (var j in allJellies)
        {
            if (j != null && j.IsSettled()) return true;
        }

        // allow if single jelly and it's nearly stopped
        if (allJellies.Length == 1)
        {
            var single = allJellies[0];
            if (single != null && !single.IsMerging && !single.IsMoving()) return true;
        }

        return false;
    }

    // helper used by DropperController and Jellyfish fallback
    public bool AnyMerging()
    {
        Jellyfish[] all = FindObjectsOfType<Jellyfish>();
        foreach (var j in all) if (j != null && j.IsMerging) return true;
        return false;
    }

    public void ExitToMenu()
    {
        currentScore = 0;
        PlayerPrefs.SetInt("Highscore", highScore);
        if (gameCanvas != null) gameCanvas.gameObject.SetActive(false);

        Jellyfish[] allJellies = FindObjectsOfType<Jellyfish>();
        foreach (Jellyfish jelly in allJellies)
        {
            if (jelly != null)
            {
                jelly.transform.DOKill();
                Destroy(jelly.gameObject);
            }
        }
    }

    public void TriggerGameOver()
    {
        Debug.Log("TriggerGameOver called!");
        if (audioManager != null) audioManager.PlayMenuMusic();

        DeepSeaGameOverManager gom = FindObjectOfType<DeepSeaGameOverManager>();
        if (gom != null) gom.ShowGameOver(currentScore);
        else Debug.LogError("DeepSeaGameOverManager not found!");

        currentScore = 0;
    }

    // Helper getters used by Jellyfish fallback clamping
    public float GetTankMinX() => (tankEdgeCollider != null) ? tankEdgeCollider.bounds.min.x : tankMinX;
    public float GetTankMaxX() => (tankEdgeCollider != null) ? tankEdgeCollider.bounds.max.x : tankMaxX;
}