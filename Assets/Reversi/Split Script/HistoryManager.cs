using UnityEngine;
using System.Collections.Generic;

// *** CHỈ DÙNG CHO SCENE PVE (Reversi 1) ***

[System.Serializable]
public struct GameState
{
    public int[,] boardState;
    public bool isPlayerTurnBeforeState; // Lưu lượt TRƯỚC state này
    public int whiteScore;
    public int blackScore;
}

public class HistoryManager : MonoBehaviour
{
    private Stack<GameState> history = new Stack<GameState>();

    public void SaveState(int[,] currentBoard, bool wasPlayerTurn, int white, int black)
    {
        GameState state;
        state.boardState = (int[,])currentBoard.Clone();
        state.isPlayerTurnBeforeState = wasPlayerTurn;
        state.whiteScore = white;
        state.blackScore = black;
        history.Push(state);
    }

    public bool PopState()
    {
        if (history.Count > 1) { history.Pop(); return true; }
        return false;
    }

    public GameState PeekCurrentState() {
        if (history.Count > 0) { return history.Peek(); }
        Debug.LogError("PeekCurrentState called with empty history!");
        return new GameState { boardState = new int[BoardManager.BOARD_SIZE, BoardManager.BOARD_SIZE], isPlayerTurnBeforeState = true };
    }

    public bool CanUndo() { return history.Count > 1; }
    public void ClearHistory() { history.Clear(); }
    public int GetHistoryCount() { return history.Count; }
}