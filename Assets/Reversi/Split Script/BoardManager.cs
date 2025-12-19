using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class BoardManager : MonoBehaviour
{
    public const int BOARD_SIZE = 8; public const int EMPTY = 0; public const int BLACK = 1; public const int WHITE = 2;
    private int[,] board = new int[BOARD_SIZE, BOARD_SIZE];
    private readonly Vector2Int[] directions = new Vector2Int[] { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 0), new Vector2Int(-1, 1) };

    // <<< Sửa hàm InitializeBoard để nhận tham số >>>
    public void InitializeBoard(bool isPVE, int actualStartingPlayer)
    {
        Debug.Log($"Initializing Board. IsPVE: {isPVE}, StartPlayer: {actualStartingPlayer}");
        board = new int[BOARD_SIZE, BOARD_SIZE];
        for (int x = 0; x < BOARD_SIZE; x++) for (int y = 0; y < BOARD_SIZE; y++) board[x,y] = EMPTY;

        // <<< Logic đặt 4 quân cờ ban đầu dựa trên tham số >>>
        if (isPVE && actualStartingPlayer == 1) // Chỉ thay đổi khi PVE và AI đi trước
        {
            Debug.Log("Setting initial board: Black center");
            board[3, 3] = BLACK; board[4, 4] = BLACK; board[3, 4] = WHITE; board[4, 3] = WHITE;
        }
        else // Mặc định (PVE Player First hoặc PVP)
        {
            Debug.Log("Setting initial board: White center");
            board[3, 3] = WHITE; board[4, 4] = WHITE; board[3, 4] = BLACK; board[4, 3] = BLACK;
        }
    }

    // --- Các hàm còn lại GIỮ NGUYÊN như code bạn cung cấp ở #91 ---
    public int GetPiece(int x, int y) { if (IsInsideBoard(x, y)) return board[x, y]; return -1; }
    public int[,] GetBoardState() { return (int[,])board.Clone(); }
    public void RestoreBoardState(int[,] state) { if (state != null && state.GetLength(0) == BOARD_SIZE && state.GetLength(1) == BOARD_SIZE) board = (int[,])state.Clone(); else Debug.LogError("Invalid restore data."); }
    public List<Vector2Int> PlacePieceAndGetFlips(int x, int y, int player) { if (!IsValidMove(x, y, player)) return null; List<Vector2Int> flipped = new List<Vector2Int>(); int opp = (player == BLACK) ? WHITE : BLACK; board[x, y] = player; foreach (Vector2Int dir in directions) { List<Vector2Int> toFlip = CheckDirectionForFlip(x, y, dir, player, opp); if (toFlip != null) { foreach(Vector2Int p in toFlip) { board[p.x, p.y] = player; flipped.Add(p); } } } return flipped; }
    private List<Vector2Int> CheckDirectionForFlip(int x, int y, Vector2Int dir, int player, int opponent) { List<Vector2Int> found = new List<Vector2Int>(); int cX = x + dir.x; int cY = y + dir.y; while (IsInsideBoard(cX, cY) && board[cX, cY] == opponent) { found.Add(new Vector2Int(cX, cY)); cX += dir.x; cY += dir.y; } if (IsInsideBoard(cX, cY) && board[cX, cY] == player && found.Count > 0) return found; return null; }
    public bool IsValidMove(int x, int y, int player) { if (!IsInsideBoard(x, y) || board[x, y] != EMPTY) return false; int opp = (player == BLACK) ? WHITE : BLACK; foreach (Vector2Int dir in directions) { if (CanFlipInDirection(x, y, dir, player, opp)) return true; } return false; }
    private bool CanFlipInDirection(int x, int y, Vector2Int dir, int player, int opponent) { int cX = x + dir.x; int cY = y + dir.y; bool foundOpp = false; while (IsInsideBoard(cX, cY)) { if (board[cX, cY] == opponent) foundOpp = true; else if (board[cX, cY] == player) return foundOpp; else return false; cX += dir.x; cY += dir.y; } return false; }
    public List<Vector2Int> GetValidMoves(int player) { List<Vector2Int> moves = new List<Vector2Int>(); for (int i = 0; i < BOARD_SIZE; i++) for (int j = 0; j < BOARD_SIZE; j++) if (IsValidMove(i, j, player)) moves.Add(new Vector2Int(i, j)); return moves; }
    public bool IsInsideBoard(int x, int y) { return x >= 0 && x < BOARD_SIZE && y >= 0 && y < BOARD_SIZE; }
    public int[] CountPieces() { int b = 0, w = 0; for (int i = 0; i < BOARD_SIZE; i++) for (int j = 0; j < BOARD_SIZE; j++) { if (board[i, j] == BLACK) b++; else if (board[i, j] == WHITE) w++; } return new int[] { b, w }; }
}