using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class GameManager : MonoBehaviour
{
    private List<Card> _selectedCards;
    public Button restart;
    public Button start;
    public Spawner spawner;
    public GameObject targetText;
    public GameObject shine;
    public Text time;
    private float elapsedTime = 0f;
    public bool isTiming = false;
    public bool isTargetSpawn = false;

    public Text timeSpent;
    public GameObject sparkle;
    public GameObject sparklePivot;
    public GameObject completedText;
    void Update()
    {
        if (isTiming)
        {
            elapsedTime += Time.deltaTime;
            UpdateTimeText();
            targetText.gameObject.SetActive(true);
            time.gameObject.SetActive(true);
            if (isTargetSpawn)
            {
                spawner.spawnTargetCard();
                isTargetSpawn = false;
            }
        }
    }

    void UpdateTimeText()
    {
        int minutes = Mathf.FloorToInt(elapsedTime / 60);
        int seconds = Mathf.FloorToInt(elapsedTime % 60);
        time.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public enum OpenCardState
    {
        Opening,
        Done
    };
    public OpenCardState cardState;
    void Start()
    {
        _selectedCards = new List<Card>();
        restart.onClick.AddListener(RestartGame);
        start.onClick.AddListener(StartGame);
        targetText.gameObject.SetActive(false);
        time.gameObject.SetActive(false);
    }

    void StartGame()
    {
        spawner.StartButton();
        start.gameObject.SetActive(false);

        elapsedTime = 0f; // Reset thời gian về 0
    }

    void RestartGame()
    {
        SceneManager.LoadScene("Trading Card", LoadSceneMode.Single);
    }
    public void AddCard(Card cardSelected)
    {
        if (_selectedCards.Count < 2)
        {
            _selectedCards.Add(cardSelected);
            if (_selectedCards.Count == 2)
            {
                if (_selectedCards[0].id == _selectedCards[1].id)
                {
                    StartCoroutine(DeleteCards());
                }
                else
                {
                    StartCoroutine(CloseCards());
                }
            }
        }
    }

    IEnumerator DeleteCards() {
    cardState = OpenCardState.Done;
    yield return new WaitForSecondsRealtime(0.5f);
    _selectedCards[0].PairingCard();
    _selectedCards[1].PairingCard();
    Vector3 shinePos1 = _selectedCards[0].transform.position + new Vector3(0, 0, -5f);
    Vector3 shinePos2 = _selectedCards[1].transform.position + new Vector3(0, 0, -5f);

    GameObject shineEffect1 = Instantiate(shine, shinePos1, Quaternion.identity);
    GameObject shineEffect2 = Instantiate(shine, shinePos2, Quaternion.identity);

    ParticleSystem ps1 = shineEffect1.GetComponent<ParticleSystem>();
    ParticleSystem ps2 = shineEffect2.GetComponent<ParticleSystem>();

    var main1 = ps1.main;
    var main2 = ps2.main;

    // Đặt thời gian sống ban đầu = 6
    main1.startLifetime = 2f;
    main2.startLifetime = 2f;
    
    // Đặt màu ban đầu (alpha = 0)
    main1.startColor = new Color(1, 1, 1, 0);
    main2.startColor = new Color(1, 1, 1, 0);

    float fadeDuration = 0.01f; // Thời gian cho mỗi giai đoạn fade-in / fade-out

    // Hiệu ứng fade-in (alpha từ 0 -> 1) và giảm lifetime từ 6 xuống 3
    DOTween.To(() => main1.startColor.color.a, x =>
    {
        main1.startColor = new Color(1, 1, 1, x);
        main2.startColor = new Color(1, 1, 1, x);
        main1.startLifetime = Mathf.Lerp(2f, 1f, x); // Giảm dần lifetime
        main2.startLifetime = Mathf.Lerp(2f, 1f, x);
    }, 1, fadeDuration)
    .OnComplete(() =>
    {
        // Hiệu ứng fade-out (alpha từ 1 -> 0) và tiếp tục giảm lifetime từ 3 xuống 0
        DOTween.To(() => main1.startColor.color.a, x =>
        {
            main1.startColor = new Color(1, 1, 1, x);
            main2.startColor = new Color(1, 1, 1, x);
            main1.startLifetime = Mathf.Lerp(1f, 0f, 1 - x);
            main2.startLifetime = Mathf.Lerp(1f, 0f, 1 - x);
        }, 0, fadeDuration)
        .OnComplete(() =>
        {
            Destroy(shineEffect1,5f);
            Destroy(shineEffect2,5f);
        });
    });

    // Gọi targetCheck() nếu đúng target
    Target[] targets = FindObjectsOfType<Target>();
    foreach (Target target in targets)
    {
        if (_selectedCards[0].id == target.id)
        {
            target.targetCheck(target.id);
            break;
        }
    }
    _selectedCards.Clear();
    cardState = OpenCardState.Opening;
}
    IEnumerator CloseCards()
    {
        cardState = OpenCardState.Done;
        yield return new WaitForSecondsRealtime(0.6f);
        _selectedCards[0].ClearCard();
        _selectedCards[1].ClearCard();
        _selectedCards.Clear();
        cardState = OpenCardState.Opening;
    }

    public void GameOver()
    {
        StartCoroutine(GameOver1());
    }
    IEnumerator GameOver1()
    {
        isTiming = false;
        yield return new WaitForSecondsRealtime(3f);
        time.gameObject.SetActive(false);
        timeSpent.text = time.text;
        Instantiate(sparkle,sparklePivot.transform.position,Quaternion.identity);
        sparkle.gameObject.SetActive(false);
        completedText.transform.DOPunchScale(new Vector3(2.1f, 2.1f, 2.1f), 0.2f, 1, 0.2f);
        Camera cam = FindObjectOfType<Camera>(); // Tìm Camera
        Vector3 newPos = cam.transform.position; // Lấy vị trí hiện tại
        newPos.z = -30; // Thay đổi giá trị trục Z
        cam.transform.position = newPos; // Gán lại vị trí mới
    }
}