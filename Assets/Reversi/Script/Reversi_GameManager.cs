// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
//
// namespace Reversi.Script
// {
//     public class Reversi_GameManager : MonoBehaviour
//     {
//         public static Reversi_GameManager Instance;
//
//         public enum PieceType
//         {
//             Black,
//             White
//         }
//
//         [Header("Prefabs")] [SerializeField] private GameObject _blackPiecePrefab;
//         [SerializeField] private GameObject _whitePiecePrefab;
//         [SerializeField] private GameObject _hintPrefab;
//
//         [Header("References")] [SerializeField]
//         private Transform _transformParent;
//
//         [SerializeField] private UIController _uiController;
//
//         private Cell[,] _board = new Cell[9, 9]; // [1-8,1-8]
//         private bool _isPlayerTurn = true;
//         private List<GameObject> _currentHints = new List<GameObject>();
//         private Dictionary<Vector2Int, List<Vector2Int>> _moveCache = new Dictionary<Vector2Int, List<Vector2Int>>();
//
//         void Awake()
//         {
//             Instance = this;
//             InitializeBoard();
//             StartGame();
//         }
//
//         void InitializeBoard()
//         {
//             _board = new Cell[9, 9];
//             int validCells = 0;
//
//             foreach (Transform child in _transformParent)
//             {
//                 Cell cell = child.GetComponent<Cell>();
//                 if (cell == null || cell.Row < 1 || cell.Row > 8 || cell.Col < 1 || cell.Col > 8)
//                 {
//                     Debug.LogError($"Invalid cell: {child.name}");
//                     continue;
//                 }
//
//                 _board[cell.Row, cell.Col] = cell;
//                 validCells++;
//             }
//
//             if (validCells != 64) Debug.LogError($"Missing cells: {64 - validCells}");
//         }
//
//         void StartGame()
//         {
//             PlaceInitialPieces();
//             UpdateValidMoves();
//         }
//
//         void PlaceInitialPieces()
//         {
//             PlacePiece(4, 4, PieceType.White);
//             PlacePiece(5, 5, PieceType.White);
//             PlacePiece(4, 5, PieceType.Black);
//             PlacePiece(5, 4, PieceType.Black);
//         }
//
//         public void PlayerTryPlacePiece(Cell cell)
//         {
//             if (!_isPlayerTurn) return;
//
//             Vector2Int pos = new Vector2Int(cell.Row, cell.Col);
//             if (IsValidMove(pos, PieceType.Black))
//             {
//                 PlacePiece(pos.x, pos.y, PieceType.Black);
//                 FlipPieces(pos);
//                 StartCoroutine(SwitchTurn());
//                 CheckGameOver();
//             }
//         }
//
//         bool IsValidMove(Vector2Int pos, PieceType pieceType)
//         {
//             if (!IsInBoard(pos) || _board[pos.x, pos.y] == null || _board[pos.x, pos.y].transform.childCount > 0)
//                 return false;
//
//             _moveCache[pos] = new List<Vector2Int>();
//             bool isValid = false;
//             PieceType opponent = GetOpponent(pieceType);
//
//             Vector2Int[] directions =
//             {
//                 new Vector2Int(0, 1), // Up
//                 new Vector2Int(0, -1), // Down
//                 new Vector2Int(-1, 0), // Left
//                 new Vector2Int(1, 0), // Right
//                 new Vector2Int(-1, 1), // Up-Left
//                 new Vector2Int(-1, -1), // Down-Left
//                 new Vector2Int(1, -1), // Down-Right
//                 new Vector2Int(1, 1) // Up-Right
//             };
//
//             foreach (Vector2Int dir in directions)
//             {
//                 List<Vector2Int> flipped = new List<Vector2Int>();
//                 Vector2Int current = pos + dir;
//
//                 while (IsInBoard(current) && HasPiece(current, opponent))
//                 {
//                     flipped.Add(current);
//                     current += dir;
//                 }
//
//                 if (IsInBoard(current) && HasPiece(current, pieceType) && flipped.Count > 0)
//                 {
//                     isValid = true;
//                     _moveCache[pos].AddRange(flipped);
//                 }
//             }
//
//             return isValid;
//         }
//
//         void FlipPieces(Vector2Int pos)
//         {
//             if (!_moveCache.ContainsKey(pos)) return;
//
//             foreach (Vector2Int flipPos in _moveCache[pos])
//             {
//                 Transform piece = _board[flipPos.x, flipPos.y].transform.GetChild(0);
//                 PieceFlipper flipper = piece.GetComponent<PieceFlipper>();
//                 flipper.FlipTo(flipper.CurrentType == PieceType.Black ? PieceType.White : PieceType.Black);
//             }
//
//             _moveCache.Clear();
//         }
//
//         void AITurn()
//         {
//             List<Vector2Int> validMoves = GetAllValidMoves(PieceType.White);
//             if (validMoves.Count == 0)
//             {
//                 StartCoroutine(SwitchTurn());
//                 return;
//             }
//
//             Vector2Int bestMove = FindBestMove(validMoves);
//             PlacePiece(bestMove.x, bestMove.y, PieceType.White);
//             FlipPieces(bestMove);
//             StartCoroutine(SwitchTurn());
//         }
//
//         Vector2Int FindBestMove(List<Vector2Int> moves)
//         {
//             Vector2Int bestMove = moves[0];
//             int maxScore = int.MinValue;
//
//             foreach (Vector2Int move in moves)
//             {
//                 int score = EvaluateMove(move);
//                 if (score > maxScore)
//                 {
//                     maxScore = score;
//                     bestMove = move;
//                 }
//             }
//
//             return bestMove;
//         }
//
//         int EvaluateMove(Vector2Int move)
//         {
//             int[,] positionScores =
//             {
//                 { 0, 0, 0, 0, 0, 0, 0, 0, 0 },
//                 { 0, 50, -10, 5, 3, 3, 5, -10, 50 },
//                 { 0, -10, -20, -2, -2, -2, -2, -20, -10 },
//                 { 0, 5, -2, 1, 1, 1, 1, -2, 5 },
//                 { 0, 3, -2, 1, 0, 0, 1, -2, 3 },
//                 { 0, 3, -2, 1, 0, 0, 1, -2, 3 },
//                 { 0, 5, -2, 1, 1, 1, 1, -2, 5 },
//                 { 0, -10, -20, -2, -2, -2, -2, -20, -10 },
//                 { 0, 50, -10, 5, 3, 3, 5, -10, 50 }
//             };
//
//             return positionScores[move.x, move.y] + (_moveCache.ContainsKey(move) ? _moveCache[move].Count * 2 : 0);
//         }
//
//         List<Vector2Int> GetAllValidMoves(PieceType pieceType)
//         {
//             List<Vector2Int> validMoves = new List<Vector2Int>();
//             for (int x = 1; x <= 8; x++)
//             {
//                 for (int y = 1; y <= 8; y++)
//                 {
//                     Vector2Int pos = new Vector2Int(x, y);
//                     if (IsValidMove(pos, pieceType))
//                         validMoves.Add(pos);
//                 }
//             }
//
//             return validMoves;
//         }
//
//         bool IsInBoard(Vector2Int pos) => pos.x >= 1 && pos.x <= 8 && pos.y >= 1 && pos.y <= 8;
//
//         bool HasPiece(Vector2Int pos, PieceType type)
//         {
//             if (!IsInBoard(pos) || _board[pos.x, pos.y] == null || _board[pos.x, pos.y].transform.childCount == 0)
//                 return false;
//
//             return _board[pos.x, pos.y].transform.GetChild(0).GetComponent<PieceFlipper>().CurrentType == type;
//         }
//
//         PieceType GetOpponent(PieceType type) => type == PieceType.Black ? PieceType.White : PieceType.Black;
//
//         void CheckGameOver()
//         {
//             bool playerCanMove = GetAllValidMoves(PieceType.Black).Count > 0;
//             bool aiCanMove = GetAllValidMoves(PieceType.White).Count > 0;
//
//             if (!playerCanMove && !aiCanMove)
//             {
//                 int black = 0, white = 0;
//                 for (int x = 1; x <= 8; x++)
//                 {
//                     for (int y = 1; y <= 8; y++)
//                     {
//                         if (_board[x, y].transform.childCount > 0)
//                         {
//                             var piece = _board[x, y].transform.GetChild(0).GetComponent<PieceFlipper>();
//                             if (piece.CurrentType == PieceType.Black) black++;
//                             else white++;
//                         }
//                     }
//                 }
//
//                 _uiController.ShowGameOver(black > white);
//             }
//         }
//
//         void PlacePiece(int row, int col, PieceType type)
//         {
//             if (!IsInBoard(new Vector2Int(row, col))){ return;}
//             GameObject prefab = type == PieceType.Black ? _blackPiecePrefab : _whitePiecePrefab;
//             Instantiate(prefab, _board[row, col].transform);
//         }
//
//         IEnumerator SwitchTurn()
//         {
//             _isPlayerTurn = false;
//             ClearHints();
//             yield return new WaitForSeconds(0.5f);
//
//             AITurn();
//
//             _isPlayerTurn = true;
//             UpdateValidMoves();
//         }
//
//         void UpdateValidMoves()
//         {
//             ClearHints();
//             if (_isPlayerTurn) ShowHintsForPlayer();
//         }
//
//         void ShowHintsForPlayer()
//         {
//             for (int x = 1; x <= 8; x++)
//             {
//                 for (int y = 1; y <= 8; y++)
//                 {
//                     Vector2Int pos = new Vector2Int(x, y);
//                     if (IsValidMove(pos, PieceType.Black))
//                     {
//                         GameObject hint = Instantiate(_hintPrefab, _board[x, y].transform);
//                         _currentHints.Add(hint);
//                     }
//                 }
//             }
//         }
//
//         void ClearHints()
//         {
//             foreach (var hint in _currentHints)
//             {
//                 if (hint != null) Destroy(hint);
//             }
//
//             _currentHints.Clear();
//         }
//     }
// }
