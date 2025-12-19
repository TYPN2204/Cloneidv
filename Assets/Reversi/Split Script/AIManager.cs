using UnityEngine;
using System.Collections.Generic;
using System.Linq; // Có thể cần nếu dùng OrderBy

public class AIManager : MonoBehaviour
{
    [SerializeField] private BoardManager boardManager;

    public delegate Vector2Int AIMoveAlgorithm(int aiPlayer, int[,] currentBoard);
    public AIMoveAlgorithm CalculateMove;

    private int difficulty = 0;
    // Độ sâu tìm kiếm cho Minimax (có thể điều chỉnh để cân bằng độ khó/hiệu năng)
    private int minimaxSearchDepth = 3; // Ví dụ: nhìn trước 3 lượt (AI-Player-AI)

    public void SetDifficulty(int diff)
    {
        difficulty = diff;
        switch (difficulty)
        {
            case 0: // Easy - Chọn nước đi tệ nhất cho AI
                CalculateMove = BadMove;
                Debug.Log("AI Difficulty set to: 0 (Easy - Plays Badly)");
                break;
            case 1: // Medium - Heuristic 1 lượt
                CalculateMove = HeuristicMove;
                Debug.Log("AI Difficulty set to: 1 (Medium - Heuristic)");
                break;
            case 2: // Hard - Minimax
                CalculateMove = MinimaxRoot; // Sử dụng hàm Minimax mới
                Debug.Log($"AI Difficulty set to: 2 (Hard - Minimax Depth {minimaxSearchDepth})");
                break;
            default: // Mặc định là Easy
                CalculateMove = BadMove;
                 Debug.Log("AI Difficulty set to: Default (Easy - Plays Badly)");
                break;
        }
    }

    // --- Easy Difficulty ---
    // Chọn nước đi dẫn đến điểm số thấp nhất cho AI (có lợi cho Player)
    private Vector2Int BadMove(int aiPlayer, int[,] currentBoard)
    {
        List<Vector2Int> validMoves = boardManager.GetValidMoves(aiPlayer);
        if (validMoves.Count == 0) return new Vector2Int(-1, -1);
        if (validMoves.Count == 1) return validMoves[0]; // Chỉ có 1 lựa chọn

        int worstScore = int.MaxValue; // <<< Tìm điểm tệ nhất (nhỏ nhất)
        Vector2Int worstMove = validMoves[0];

        foreach (Vector2Int move in validMoves)
        {
            int[,] tempBoard = (int[,])currentBoard.Clone();
            BoardManager tempLogic = new BoardManager();
            tempLogic.RestoreBoardState(tempBoard);
            tempLogic.PlacePieceAndGetFlips(move.x, move.y, aiPlayer); // Thử nước đi
            int score = EvaluateBoard(tempLogic.GetBoardState(), aiPlayer); // Đánh giá

            if (score < worstScore) // <<< Chọn điểm nhỏ nhất
            {
                worstScore = score;
                worstMove = move;
            }
        }
        Debug.Log($"AI Easy chose move {worstMove} with worst score {worstScore}");
        return worstMove;
    }

    // --- Medium Difficulty ---
    // Chọn nước đi tốt nhất dựa trên Heuristic 1 lượt (giữ nguyên)
    private Vector2Int HeuristicMove(int aiPlayer, int[,] currentBoard)
    {
        List<Vector2Int> validMoves = boardManager.GetValidMoves(aiPlayer);
        if (validMoves.Count == 0) return new Vector2Int(-1, -1);
        if (validMoves.Count == 1) return validMoves[0];

        int bestScore = int.MinValue; // Tìm điểm tốt nhất (lớn nhất)
        Vector2Int bestMove = validMoves[0];

        foreach (Vector2Int move in validMoves)
        {
            int[,] tempBoard = (int[,])currentBoard.Clone();
             BoardManager tempLogic = new BoardManager();
             tempLogic.RestoreBoardState(tempBoard);
             tempLogic.PlacePieceAndGetFlips(move.x, move.y, aiPlayer);
            int score = EvaluateBoard(tempLogic.GetBoardState(), aiPlayer);

            if (score > bestScore) // <<< Chọn điểm lớn nhất
            {
                bestScore = score;
                bestMove = move;
            }
        }
         Debug.Log($"AI Medium chose move {bestMove} with best score {bestScore}");
        return bestMove;
    }

    // --- Hard Difficulty (Minimax) ---

    // Hàm gốc gọi Minimax
    private Vector2Int MinimaxRoot(int aiPlayer, int[,] currentBoard)
    {
        List<Vector2Int> validMoves = boardManager.GetValidMoves(aiPlayer);
        if (validMoves.Count == 0) return new Vector2Int(-1, -1);
        if (validMoves.Count == 1) return validMoves[0];

        int bestScore = int.MinValue;
        Vector2Int bestMove = validMoves[0];
         int alpha = int.MinValue; // For Alpha-Beta Pruning
         int beta = int.MaxValue;  // For Alpha-Beta Pruning

        // Lặp qua các nước đi có thể ở gốc (lượt của AI - Maximize)
        foreach (Vector2Int move in validMoves)
        {
            // Tạo bàn cờ mới sau khi AI đi nước này
            int[,] nextBoard = (int[,])currentBoard.Clone();
            BoardManager tempLogic = new BoardManager();
            tempLogic.RestoreBoardState(nextBoard);
            tempLogic.PlacePieceAndGetFlips(move.x, move.y, aiPlayer); // Thực hiện nước đi

            // Gọi hàm đệ quy Minimax cho lượt của đối thủ (Player - Minimize)
            int score = MinimaxRecursive(tempLogic, aiPlayer, minimaxSearchDepth - 1, alpha, beta, false); // false = minimizing player (Player's turn)

            // Cập nhật nước đi tốt nhất cho AI (Maximize)
            if (score > bestScore)
            {
                bestScore = score;
                bestMove = move;
            }
             // Cập nhật Alpha (cho Alpha-Beta Pruning)
             alpha = Mathf.Max(alpha, bestScore);
             // Không cần kiểm tra cắt tỉa alpha >= beta ở node gốc này
        }

         Debug.Log($"AI Hard (Minimax Depth {minimaxSearchDepth}) chose move {bestMove} with score {bestScore}");
        return bestMove;
    }

    // Hàm đệ quy Minimax (có thể thêm Alpha-Beta Pruning)
    private int MinimaxRecursive(BoardManager currentLogic, int originalAiPlayer, int depth, int alpha, int beta, bool isMaximizingPlayer) // true = AI's turn, false = Player's turn
    {
        int currentPlayer = isMaximizingPlayer ? originalAiPlayer : (originalAiPlayer == BoardManager.BLACK ? BoardManager.WHITE : BoardManager.BLACK);
        int opponentPlayer = isMaximizingPlayer ? (originalAiPlayer == BoardManager.BLACK ? BoardManager.WHITE : BoardManager.BLACK) : originalAiPlayer;

        // Điều kiện dừng đệ quy: đạt độ sâu tối đa hoặc hết game
        bool playerCanMove = currentLogic.GetValidMoves(currentPlayer).Count > 0;
        bool opponentCanMove = currentLogic.GetValidMoves(opponentPlayer).Count > 0;

        if (depth == 0 || (!playerCanMove && !opponentCanMove)) // Hết độ sâu hoặc hết nước đi cho cả 2
        {
            return EvaluateBoard(currentLogic.GetBoardState(), originalAiPlayer); // Trả về điểm đánh giá bàn cờ hiện tại cho AI gốc
        }

         // Lấy các nước đi hợp lệ cho người chơi hiện tại
         List<Vector2Int> validMoves = currentLogic.GetValidMoves(currentPlayer);

         // Nếu người chơi hiện tại không có nước đi -> đổi lượt (giống luật Othello)
         if (validMoves.Count == 0) {
              // Debug.Log($"Depth {depth}, Player {currentPlayer} skips turn.");
              // Gọi lại đệ quy cho lượt tiếp theo với cùng độ sâu nhưng đổi người chơi
              return MinimaxRecursive(currentLogic, originalAiPlayer, depth, alpha, beta, !isMaximizingPlayer);
         }


        if (isMaximizingPlayer) // Lượt AI - Tìm max score
        {
            int maxEval = int.MinValue;
            foreach (Vector2Int move in validMoves)
            {
                // Tạo bàn cờ tạm và đi thử
                int[,] nextBoardState = currentLogic.GetBoardState(); // Lấy bản sao từ logic hiện tại
                BoardManager nextLogic = new BoardManager();
                nextLogic.RestoreBoardState(nextBoardState);
                nextLogic.PlacePieceAndGetFlips(move.x, move.y, currentPlayer); // AI đi

                // Gọi đệ quy cho lượt Player (minimizing)
                int eval = MinimaxRecursive(nextLogic, originalAiPlayer, depth - 1, alpha, beta, false);
                maxEval = Mathf.Max(maxEval, eval);

                 // Alpha-Beta Pruning
                 alpha = Mathf.Max(alpha, eval);
                 if (beta <= alpha)
                 {
                     // Debug.Log($"Pruning Max node at depth {depth} (beta={beta} <= alpha={alpha})");
                     break; // Cắt tỉa Beta
                 }
            }
            return maxEval;
        }
        else // Lượt Player - Tìm min score (cho AI)
        {
            int minEval = int.MaxValue;
            foreach (Vector2Int move in validMoves)
            {
                // Tạo bàn cờ tạm và đi thử
                 int[,] nextBoardState = currentLogic.GetBoardState();
                 BoardManager nextLogic = new BoardManager();
                 nextLogic.RestoreBoardState(nextBoardState);
                 nextLogic.PlacePieceAndGetFlips(move.x, move.y, currentPlayer); // Player đi

                // Gọi đệ quy cho lượt AI (maximizing)
                int eval = MinimaxRecursive(nextLogic, originalAiPlayer, depth - 1, alpha, beta, true);
                minEval = Mathf.Min(minEval, eval);

                 // Alpha-Beta Pruning
                 beta = Mathf.Min(beta, eval);
                 if (beta <= alpha)
                 {
                     // Debug.Log($"Pruning Min node at depth {depth} (beta={beta} <= alpha={alpha})");
                     break; // Cắt tỉa Alpha
                 }
            }
            return minEval;
        }
    }


    // --- Hàm đánh giá bàn cờ (Heuristic) ---
    // (Giữ nguyên hàm EvaluateBoard như trước)
     private int EvaluateBoard(int[,] boardState, int aiPlayer)
    {
        int aiScore = 0;
        int opponentScore = 0;
        int opponentPlayer = (aiPlayer == BoardManager.BLACK) ? BoardManager.WHITE : BoardManager.BLACK;

        int cornerWeight = 25; // Góc
        int edgeWeight = 5;    // Cạnh (không phải góc)
        int mobilityWeight = 1; // Trọng số cho số nước đi (tùy chọn)
        int normalWeight = 1;  // Ô thường

        int aiMoves = 0;
        int opponentMoves = 0;
        bool calculateMobility = true; // Bật/tắt tính mobility

        // Tạo logic tạm chỉ để tính số nước đi (hơi tốn kém, có thể tối ưu)
         BoardManager tempEvalLogic = null;
         if(calculateMobility) {
             tempEvalLogic = new BoardManager();
             tempEvalLogic.RestoreBoardState(boardState);
             aiMoves = tempEvalLogic.GetValidMoves(aiPlayer).Count;
             opponentMoves = tempEvalLogic.GetValidMoves(opponentPlayer).Count;
         }


        for (int x = 0; x < BoardManager.BOARD_SIZE; x++)
        {
            for (int y = 0; y < BoardManager.BOARD_SIZE; y++)
            {
                int weight = normalWeight;
                bool isCorner = (x == 0 || x == BoardManager.BOARD_SIZE - 1) && (y == 0 || y == BoardManager.BOARD_SIZE - 1);
                bool isEdge = !isCorner && (x == 0 || x == BoardManager.BOARD_SIZE - 1 || y == 0 || y == BoardManager.BOARD_SIZE - 1);

                if (isCorner) weight = cornerWeight;
                else if (isEdge) weight = edgeWeight;

                if (boardState[x, y] == aiPlayer) aiScore += weight;
                else if (boardState[x, y] == opponentPlayer) opponentScore += weight;
            }
        }

         int score = aiScore - opponentScore;

         // Thêm điểm mobility (số nước đi) nếu có tính
         if (calculateMobility) {
             score += (aiMoves - opponentMoves) * mobilityWeight;
         }

        return score;
    }
}