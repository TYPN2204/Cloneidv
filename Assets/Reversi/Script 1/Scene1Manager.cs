using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
// Bỏ using System.Collections; vì không còn dùng Coroutine ở đây

public class Scene1Manager : MonoBehaviour
{
    [Header("Mode Buttons")]
    public Button btnPVE;
    public Button btnPVP;

    [Header("Difficulty Buttons")]
    public Button btnEasy;
    public Button btnMedium;
    public Button btnHard;

    [Header("First Move Buttons")]
    public Button btnPlayerFirst;
    public Button btnAIFirst;
    public Button btnRandom;

    [Header("Navigation")]
    public Button btnBack;

    // <<< Xóa các biến Fade cũ >>>
    // [Header("Fade Transition")]
    // [SerializeField] private CanvasGroup fadeCanvasGroup;
    // [SerializeField] private float fadeDuration = 0.4f;

    private int currentStep = 1; // 1-Mode, 2-Difficulty, 3-FirstMove

    void Start()
    {
        if (GameSettings.Instance == null) { Debug.LogError("GameSettings Instance is missing!"); return; }
        // <<< Xóa code xử lý fadeCanvasGroup ở đây >>>
        InitializeUI();
        SetupButtonListeners();
    }

    void InitializeUI()
    {
        SetButtonsActive(false, btnEasy, btnMedium, btnHard);
        SetButtonsActive(false, btnPlayerFirst, btnAIFirst, btnRandom);
        btnBack.gameObject.SetActive(false);
        SetButtonsActive(true, btnPVE, btnPVP);
    }

    void SetupButtonListeners()
    {
        btnPVE.onClick.AddListener(() => OnModeSelected(true));
        btnPVP.onClick.AddListener(() => OnModeSelected(false));
        btnEasy.onClick.AddListener(() => OnDifficultySelected(0));
        btnMedium.onClick.AddListener(() => OnDifficultySelected(1));
        btnHard.onClick.AddListener(() => OnDifficultySelected(2));
        btnPlayerFirst.onClick.AddListener(() => OnFirstMoveSelected(0));
        btnAIFirst.onClick.AddListener(() => OnFirstMoveSelected(1));
        btnRandom.onClick.AddListener(() => OnFirstMoveSelected(2));
        btnBack.onClick.AddListener(OnBackPressed);
    }

    void OnModeSelected(bool isPVE)
    {
        if (GameSettings.Instance == null) return;
        GameSettings.Instance.IsPVE = isPVE;
        if (!isPVE)
        {
            Debug.Log("Loading PVP Scene with fade...");
            // <<< Gọi SceneFader >>>
            SceneFader.Instance.FadeAndLoadScene("Othello FirstMove"); // <<< Đảm bảo tên scene PVP đúng
            return;
        }
        SetButtonsActive(false, btnPVE, btnPVP);
        SetButtonsActive(true, btnEasy, btnMedium, btnHard);
        btnBack.gameObject.SetActive(true);
        currentStep = 2;
    }

    void OnDifficultySelected(int difficultyLevel)
    {
        if (GameSettings.Instance == null) return;
        GameSettings.Instance.Difficulty = difficultyLevel;
        SetButtonsActive(false, btnEasy, btnMedium, btnHard);
        SetButtonsActive(true, btnPlayerFirst, btnAIFirst, btnRandom);
        currentStep = 3;
    }

    void OnFirstMoveSelected(int choice)
    {
        if (GameSettings.Instance == null) { Debug.LogError("GameSettings not found!"); return; }
        GameSettings.Instance.FirstMoveChoice = choice;
        if (choice == 2) { int randomResult = Random.Range(0, 2); GameSettings.Instance.ActualFirstPlayer = randomResult; }
        else { GameSettings.Instance.ActualFirstPlayer = choice; }

        Debug.Log("Loading First Move Scene with fade...");
        // <<< Gọi SceneFader >>>
        SceneFader.Instance.FadeAndLoadScene("Othello FirstMove");
    }

    // <<< Xóa Coroutine LoadSceneWithFade(...) >>>

    void OnBackPressed()
    {
        switch (currentStep)
        {
            case 2: SetButtonsActive(true, btnPVE, btnPVP); SetButtonsActive(false, btnEasy, btnMedium, btnHard); btnBack.gameObject.SetActive(false); currentStep = 1; break;
            case 3: SetButtonsActive(true, btnEasy, btnMedium, btnHard); SetButtonsActive(false, btnPlayerFirst, btnAIFirst, btnRandom); currentStep = 2; break;
        }
    }

    void SetButtonsActive(bool state, params Button[] buttons)
    {
        foreach (var btn in buttons) { if (btn != null) btn.gameObject.SetActive(state); }
    }
}