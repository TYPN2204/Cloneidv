using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class Othello_GameManager : MonoBehaviour
{
    // === Các thành phần cơ bản ===
    public GameObject whitePiecePrefab;
    public GameObject blackPiecePrefab;
    public GameObject hintPrefab;
    public GameObject selectionEffectPrefab;
    public Transform Transform_Parent;
    public GameObject smokePrefab;
    public GameObject shineSweepPrefab;
    public AudioClip audio1;
    public AudioClip audio2;

    // === Thành phần UI ===
    [Header("UI Elements")]
    public Text whiteCountText;
    public Text blackCountText;
    public Text timerText;
    public Button undoButton;
    public Button restartButton;

    // === Biến hệ thống ===
    private int[,] board = new int[8, 8];
    private bool isPlayerTurn = true;
    private List<GameObject> hintObjects = new List<GameObject>();
    private bool canClick = false;
    private GameObject currentPlayerSelection;
    private GameObject currentAISelection;
    private AudioSource audioSource;
    private Stack<int[,]> boardHistory = new Stack<int[,]>();
    private float gameTime;
    private Coroutine timerCoroutine;
    private const int MAX_UNDO_STEPS = 10;

    // === AI ===
    private delegate Vector2Int AIMoveSelector();
    private AIMoveSelector AICalculateMove;

    void Start()
    {
        InitializeGame();
        audioSource = gameObject.AddComponent<AudioSource>();
        UpdateScore();
        timerCoroutine = StartCoroutine(UpdateTimer());
        
        undoButton.onClick.AddListener(UndoMove);
        restartButton.onClick.AddListener(() => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
    }

    void InitializeGame()
    {
        // Thiết lập AI theo độ khó
        switch(GameSettings.Instance.Difficulty)
        {
            case 0: AICalculateMove = RandomMove; break;
            case 1: AICalculateMove = HeuristicMove; break;
            case 2: AICalculateMove = MinimaxMove; break;
        }

        // Xử lý lượt đi đầu tiên
        // if(GameSettings.Instance.FirstMove == 1) AITurn();
        // else if(GameSettings.Instance.FirstMove == 2 && Random.Range(0, 2) == 0) AITurn();
        
        InitializeBoard();
        StartCoroutine(ShowHintsWithDelay(0.1f));
    }

    void InitializeBoard()
    {
        board[3, 3] = 1;
        board[4, 4] = 1;
        board[3, 4] = 2;
        board[4, 3] = 2;
        UpdateBoardVisual();
        SaveBoardState();
    }

    void UpdateBoardVisual()
    {
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Transform cell = Transform_Parent.Find($"{x + 1}x{y + 1}");
                foreach (Transform child in cell) Destroy(child.gameObject);

                if (board[x, y] == 1) Instantiate(whitePiecePrefab, cell.position, Quaternion.identity, cell);
                else if (board[x, y] == 2) Instantiate(blackPiecePrefab, cell.position, Quaternion.identity, cell);
            }
        }
    }

    IEnumerator ShowHintsWithDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowHints();
        canClick = true;
    }

    void ShowHints()
    {
        ClearHints();
        if (isPlayerTurn)
        {
            for (int x = 0; x < 8; x++)
            {
                for (int y = 0; y < 8; y++)
                {
                    if (IsValidMove(x, y, isPlayerTurn))
                    {
                        Transform cell = Transform_Parent.Find($"{x + 1}x{y + 1}");
                        if (cell != null)
                        {
                            GameObject hint = Instantiate(hintPrefab, cell.position, Quaternion.identity, cell);
                            hint.GetComponent<SpriteRenderer>().DOFade(1, 0.2f);
                            hintObjects.Add(hint);
                        }
                    }
                }
            }
        }
    }

    void ClearHints()
    {
        foreach (var hint in hintObjects)
        {
            hint.GetComponent<SpriteRenderer>().DOFade(0, 0.3f).OnComplete(() => Destroy(hint));
        }
        hintObjects.Clear();
    }

    bool IsValidMove(int x, int y, bool isPlayer)
    {
        if (board[x, y] != 0) return false;

        int playerColor = isPlayer ? 1 : 2;
        int opponentColor = isPlayer ? 2 : 1;
        int[] dx = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] dy = { -1, 0, 1, -1, 1, -1, 0, 1 };

        for (int i = 0; i < 8; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            bool hasOpponentPieceBetween = false;

            while (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == opponentColor)
            {
                hasOpponentPieceBetween = true;
                nx += dx[i];
                ny += dy[i];
            }

            if (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == playerColor && hasOpponentPieceBetween)
            {
                return true;
            }
        }
        return false;
    }

    public void OnCellClicked(string cellName)
    {
        if (!isPlayerTurn || !canClick) return;

        string[] parts = cellName.Split('x');
        int x = int.Parse(parts[0]) - 1;
        int y = int.Parse(parts[1]) - 1;

        if (IsValidMove(x, y, true))
        {
            StartCoroutine(PlayerTurnProcess(x, y));
        }
    }

    IEnumerator PlayerTurnProcess(int x, int y)
    {
        canClick = false;
        ClearHints();
        SaveBoardState();
        yield return StartCoroutine(PlacePieceProcess(x, y, true));
        isPlayerTurn = false;
        yield return StartCoroutine(DelayBeforeNextTurn());
    }

    IEnumerator PlacePieceProcess(int x, int y, bool isPlayer)
    {
        board[x, y] = isPlayer ? 1 : 2;
        Transform cell = Transform_Parent.Find($"{x + 1}x{y + 1}");

        // Xử lý selection effect
        if (isPlayer)
        {
            if (currentPlayerSelection != null) Destroy(currentPlayerSelection);
            currentPlayerSelection = Instantiate(selectionEffectPrefab, cell.position, Quaternion.identity, cell);
        }
        else
        {
            if (currentAISelection != null) Destroy(currentAISelection);
            currentAISelection = Instantiate(selectionEffectPrefab, cell.position, Quaternion.identity, cell);
        }

        // Phát audio
        audioSource.clip = isPlayer ? audio1 : audio2;
        audioSource.Play();

        // Hiệu ứng đặt quân
        GameObject newPiece = Instantiate(isPlayer ? whitePiecePrefab : blackPiecePrefab, cell);
        SpriteRenderer pieceRenderer = newPiece.GetComponent<SpriteRenderer>();
        pieceRenderer.color = new Color(1, 1, 1, 0);
        newPiece.transform.localScale = Vector3.one * 2f;

        Vector3 startPos = cell.position + Vector3.up * 1.5f;
        newPiece.transform.position = startPos;
        
        newPiece.transform.DOMove(cell.position, 0.3f).SetEase(Ease.Linear);
        newPiece.transform.DOScale(Vector3.one, 0.3f);
        pieceRenderer.DOFade(1, 0.3f);
        yield return new WaitForSeconds(0.03f);

        GameObject smoke = Instantiate(smokePrefab, cell.position + Vector3.forward * 2, Quaternion.identity);
        smoke.GetComponent<SpriteRenderer>().DOFade(0, 0.4f);
        yield return new WaitForSeconds(0.01f);
        Destroy(smoke);

        yield return StartCoroutine(FlipPiecesProcess(x, y, isPlayer));
    }

    IEnumerator FlipPiecesProcess(int x, int y, bool isPlayer)
    {
        int playerColor = isPlayer ? 1 : 2;
        int opponentColor = isPlayer ? 2 : 1;
        int[] dx = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] dy = { -1, 0, 1, -1, 1, -1, 0, 1 };

        List<Vector2Int> allToFlip = new List<Vector2Int>();

        for (int i = 0; i < 8; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            List<Vector2Int> toFlip = new List<Vector2Int>();

            while (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == opponentColor)
            {
                toFlip.Add(new Vector2Int(nx, ny));
                nx += dx[i];
                ny += dy[i];
            }

            if (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == playerColor)
            {
                allToFlip.AddRange(toFlip);
            }
        }

        List<Transform> piecesToFlip = new List<Transform>();
        foreach (Vector2Int pos in allToFlip)
        {
            board[pos.x, pos.y] = playerColor;
            Transform cell = Transform_Parent.Find($"{pos.x + 1}x{pos.y + 1}");
            if (cell.childCount > 0) piecesToFlip.Add(cell.GetChild(0));
        }

        Sprite targetSprite = isPlayer ? 
            whitePiecePrefab.GetComponent<SpriteRenderer>().sprite : 
            blackPiecePrefab.GetComponent<SpriteRenderer>().sprite;

        foreach (Transform piece in piecesToFlip)
        {
            SpriteRenderer renderer = piece.GetComponent<SpriteRenderer>();
            Vector3 originalScale = piece.localScale;

            Sequence flipSequence = DOTween.Sequence();
            flipSequence.Append(piece.DOScale(Vector3.one * 0.6f, 0.15f).SetEase(Ease.Linear));
            flipSequence.AppendCallback(() => renderer.sprite = targetSprite);
            flipSequence.Append(piece.DOScale(originalScale, 0.65f).SetEase(Ease.OutBack));
            flipSequence.InsertCallback(0.3f, () => Instantiate(shineSweepPrefab, piece.position, Quaternion.identity));
        }

        yield return new WaitForSeconds(0.5f);
        UpdateBoardVisual();
        UpdateScore();
    }

    IEnumerator DelayBeforeNextTurn()
    {
        yield return new WaitForSeconds(0.5f);

        if (!isPlayerTurn)
        {
            AITurn();
        }
        else
        {
            if (currentAISelection != null)
            {
                Destroy(currentAISelection);
                currentAISelection = null;
            }
            StartCoroutine(ShowHintsWithDelay(0.1f));
        }
    }

    void AITurn()
    {
        Vector2Int move = AICalculateMove();
        if (move.x >= 0 && move.y >= 0)
            StartCoroutine(AITurnProcess(move.x, move.y));
        else
            SkipAITurn();
    }

    void SkipAITurn()
    {
        isPlayerTurn = true;
        StartCoroutine(ShowHintsWithDelay(0.1f));
    }

    IEnumerator AITurnProcess(int x, int y)
    {
        SaveBoardState();
        yield return StartCoroutine(PlacePieceProcess(x, y, false));
        yield return StartCoroutine(FlipPiecesProcess(x, y, false));
        
        isPlayerTurn = true;
        
        if (currentPlayerSelection != null)
        {
            Destroy(currentPlayerSelection);
            currentPlayerSelection = null;
        }
        
        StartCoroutine(ShowHintsWithDelay(0.1f));
    }

    // === Các hàm AI ===
    Vector2Int RandomMove()
    {
        List<Vector2Int> moves = GetValidMoves(false);
        return moves.Count > 0 ? moves[Random.Range(0, moves.Count)] : Vector2Int.one * -1;
    }

    Vector2Int HeuristicMove()
    {
        List<Vector2Int> moves = GetValidMoves(false);
        Vector2Int bestMove = moves[0];
        int maxScore = int.MinValue;
        
        foreach(var move in moves)
        {
            int score = (move.x == 0 || move.x == 7 ? 3 : 0) + 
                       (move.y == 0 || move.y == 7 ? 3 : 0) + 
                       CountFlippedPieces(move.x, move.y, false);
            
            if(score > maxScore)
            {
                maxScore = score;
                bestMove = move;
            }
        }
        return bestMove;
    }

    Vector2Int MinimaxMove() => HeuristicMove();

    List<Vector2Int> GetValidMoves(bool isPlayer)
    {
        List<Vector2Int> moves = new List<Vector2Int>();
        for(int x = 0; x < 8; x++)
            for(int y = 0; y < 8; y++)
                if(IsValidMove(x, y, isPlayer)) 
                    moves.Add(new Vector2Int(x, y));
        return moves;
    }

    int CountFlippedPieces(int x, int y, bool isPlayer)
    {
        int count = 0;
        int playerColor = isPlayer ? 1 : 2;
        int opponentColor = isPlayer ? 2 : 1;
        int[] dx = { -1, -1, -1, 0, 0, 1, 1, 1 };
        int[] dy = { -1, 0, 1, -1, 1, -1, 0, 1 };

        for (int i = 0; i < 8; i++)
        {
            int nx = x + dx[i];
            int ny = y + dy[i];
            int tempCount = 0;

            while (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == opponentColor)
            {
                tempCount++;
                nx += dx[i];
                ny += dy[i];
            }

            if (nx >= 0 && nx < 8 && ny >= 0 && ny < 8 && board[nx, ny] == playerColor)
                count += tempCount;
        }
        return count;
    }

    // === Hệ thống Undo ===
    void SaveBoardState()
    {
        if (boardHistory.Count >= MAX_UNDO_STEPS)
        {
            var temp = new Stack<int[,]>();
            for (int i = 0; i < MAX_UNDO_STEPS - 1; i++)
                temp.Push(boardHistory.Pop());
            boardHistory = temp;
        }

        int[,] copy = new int[8, 8];
        System.Array.Copy(board, copy, board.Length);
        boardHistory.Push(copy);
    }

    void UndoMove()
    {
        if (boardHistory.Count > 1)
        {
            boardHistory.Pop();
            int[,] previousState = boardHistory.Pop();
            System.Array.Copy(previousState, board, previousState.Length);
            UpdateBoardVisual();
            UpdateScore();
            isPlayerTurn = boardHistory.Count % 2 == 0;
            StartCoroutine(ShowHintsWithDelay(0.1f));
        }
    }

    // === Hệ thống tính điểm ===
    void UpdateScore()
    {
        int white = 0, black = 0;
        foreach (int cell in board)
        {
            if (cell == 1) white++;
            if (cell == 2) black++;
        }
        whiteCountText.text = white.ToString();
        blackCountText.text = black.ToString();
    }

    // === Hệ thống thời gian ===
    IEnumerator UpdateTimer()
    {
        while (true)
        {
            gameTime += Time.deltaTime;
            int minutes = Mathf.FloorToInt(gameTime / 60);
            int seconds = Mathf.FloorToInt(gameTime % 60);
            timerText.text = $"{minutes:00}:{seconds:00}";
            yield return null;
        }
    }

    // === Kiểm tra kết thúc game ===
    bool CheckGameOver()
    {
        bool playerCanMove = false;
        bool aiCanMove = false;

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (IsValidMove(x, y, true)) playerCanMove = true;
                if (IsValidMove(x, y, false)) aiCanMove = true;
            }
        }
        return !playerCanMove && !aiCanMove;
    }

    void CalculateScore()
    {
        int white = 0, black = 0;
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (board[x, y] == 1) white++;
                else if (board[x, y] == 2) black++;
            }
        }
        Debug.Log($"Kết quả: White {white} - Black {black}");
    }

    void Update()
    {
        if (CheckGameOver())
        {
            CalculateScore();
            enabled = false;
            Debug.Log("Trò chơi kết thúc!");
        }
    }

    void OnDestroy()
    {
        if (timerCoroutine != null)
            StopCoroutine(timerCoroutine);
    }
}