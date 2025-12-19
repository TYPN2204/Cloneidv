using UnityEngine;
using System.Collections.Generic;
using DG.Tweening; // Vẫn cần DOTween như gốc

public class EffectManager : MonoBehaviour
{
    [Header("Prefabs")]
    [SerializeField] public GameObject whitePiecePrefab;
    [SerializeField] public GameObject blackPiecePrefab;
    [SerializeField] public GameObject hintPrefab;
    [SerializeField] public GameObject selectionEffectPrefab;
    [SerializeField] public GameObject smokeEffectPrefab;
    [SerializeField] public GameObject shineSweepPrefab;

    [Header("Hierarchy Parent")]
    [SerializeField] public Transform transformParent; // Parent chứa các ô cờ dạng "1x1", "1x2",...

    private List<GameObject> currentHintObjects = new List<GameObject>();
    private GameObject currentSelectionObject = null;
     // Không cần lưu dictionary quân cờ vì sẽ tìm lại khi cần flip

    // Hiển thị gợi ý (giống ShowHints gốc)
    public void ShowHints(List<Vector2Int> validMoves)
    {
        ClearHints(); // Xóa hint cũ
        foreach (Vector2Int move in validMoves)
        {
            Vector3 position = GetWorldPosition(move.x, move.y);
            if (position != Vector3.zero) // Kiểm tra vị trí hợp lệ
            {
                 GameObject hint = Instantiate(hintPrefab, position, Quaternion.identity, transformParent);
                 currentHintObjects.Add(hint);
                 // Animation xuất hiện của hint (giống gốc)
                 hint.transform.localScale = Vector3.zero;
                 hint.transform.DOScale(new Vector3(0.4f,0.4f,0.4f), 0.3f).SetEase(Ease.Linear); // Thời gian 0.3f như gốc
            }
        }
    }

    // Xóa gợi ý (giống ClearHints gốc)
    public void ClearHints()
    {
        foreach (GameObject hint in currentHintObjects)
        {
             if (hint != null)
             {
                 // Animation biến mất (giống gốc)
                 hint.transform.DOScale(Vector3.zero, 0.3f).OnComplete(() => Destroy(hint));
             }
        }
        currentHintObjects.Clear();
    }

    // Hiển thị hiệu ứng chọn ô (giống logic trong PlayerTurnProcess gốc)
    public void ShowSelection(int x, int y)
    {
         ClearSelection(); // Xóa cái cũ nếu có
         Vector3 pos = GetWorldPosition(x, y);
         pos.z -= 0.1f; // Đẩy lên trước 1 chút
         currentSelectionObject = Instantiate(selectionEffectPrefab, pos, Quaternion.identity, transformParent);
    }

     // Xóa hiệu ứng chọn ô
    public void ClearSelection()
    {
         if (currentSelectionObject != null)
         {
             Destroy(currentSelectionObject);
             currentSelectionObject = null;
         }
    }

    // Đặt quân cờ mới với hiệu ứng (giống PlacePieceGraphics gốc)
    public void PlaceNewPieceAnimated(int x, int y, int player)
    {
         Vector3 position = GetWorldPosition(x, y);
         if (position == Vector3.zero) return;

        // Tạo hiệu ứng khói (nếu có prefab)
        if (smokeEffectPrefab != null)
            Instantiate(smokeEffectPrefab, position, Quaternion.identity);
        // Chọn prefab quân cờ
        GameObject piecePrefab = (player == BoardManager.BLACK) ? blackPiecePrefab : whitePiecePrefab;
        if (piecePrefab == null) return;
        
        // Tạo quân cờ và animation (giống gốc)
        GameObject newPiece = Instantiate(piecePrefab, position, Quaternion.identity, transformParent);
        newPiece.name = $"Piece_{x}_{y}"; // Đặt tên để dễ quản lý nếu cần
        SpriteRenderer sr = newPiece.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.color = new Color(1, 1, 1, 0); // Bắt đầu trong suốt
            sr.DOFade(1, 0.4f); // Fade in như gốc (0.4f)
        }
        newPiece.transform.localScale = Vector3.one * 2f;

        Vector3 startPos = position + new Vector3(0,1,-1) * 1.5f;
        newPiece.transform.position = startPos;
        
        newPiece.transform.DOMove(position, 0.2f).SetEase(Ease.Linear);
        newPiece.transform.DOScale(Vector3.one, 0.4f); // Phóng to như gốc
    }

    // Lật quân cờ với hiệu ứng (giống FlipPieceGraphics gốc)
    public void FlipPieceAnimated(int x, int y, int newPlayer)
    {
        // Tìm quân cờ cần lật dựa trên vị trí logic
        string cellName = $"{x + 1}x{y + 1}";
        Transform cellTransform = transformParent.Find(cellName);
        if (cellTransform == null) {
            Debug.LogError($"FlipPieceAnimated: Cannot find cell transform {cellName}");
            return;
        }

        // Tìm GameObject quân cờ con của ô đó (giả sử quân cờ là con trực tiếp)
        GameObject pieceToFlip = null;
         foreach (Transform child in cellTransform) // Tìm trong các con của ô (nếu quân cờ nằm trong ô)
         {
             // Hoặc nếu quân cờ đặt trực tiếp vào transformParent, cần tìm theo tên hoặc vị trí
             if (child.name.StartsWith("Piece_")) { // Hoặc kiểm tra tag, component...
                 pieceToFlip = child.gameObject;
                 break;
             }
         }
          // Cách tìm khác: Tìm trực tiếp trong transformParent theo tên đã đặt
         GameObject foundPiece = GameObject.Find($"Piece_{x}_{y}");
         if (foundPiece != null && foundPiece.transform.parent == transformParent) {
              pieceToFlip = foundPiece;
         }


        if (pieceToFlip != null)
        {
             Vector3 position = pieceToFlip.transform.position; // Lưu vị trí

            // Tạo hiệu ứng lật (nếu có prefab)
            if (shineSweepPrefab != null)
                Instantiate(shineSweepPrefab, position, Quaternion.identity);

            // Hủy quân cũ
            Destroy(pieceToFlip);

            // Tạo quân mới tại vị trí đó với animation (giống gốc)
            GameObject piecePrefab = (newPlayer == BoardManager.BLACK) ? blackPiecePrefab : whitePiecePrefab;
            if (piecePrefab == null) return;

             GameObject newPiece = Instantiate(piecePrefab, position, Quaternion.identity, transformParent);
             newPiece.name = $"Piece_{x}_{y}"; // Đặt lại tên
             SpriteRenderer sr = newPiece.GetComponent<SpriteRenderer>();
             if (sr != null)
             {
                 sr.color = new Color(1, 1, 1, 0);
                 sr.DOFade(1, 0.4f).SetDelay(0.1f); // Delay nhỏ như gốc (0.1f)
             }
             newPiece.transform.localScale = Vector3.one * 0.5f;
             newPiece.transform.DOScale(Vector3.one, 0.4f).SetEase(Ease.OutBack).SetDelay(0.1f);
        } else {
             Debug.LogError($"FlipPieceAnimated: Piece not found at ({x},{y})");
             // Có thể tạo quân mới nếu không tìm thấy quân cũ để tránh lỗi logic
             PlaceNewPieceAnimated(x,y, newPlayer);
        }
    }

    // Xóa tất cả quân cờ và hint trên bàn cờ (dùng cho Undo, Restart)
    public void ClearBoardVisuals() {
        ClearHints();
        ClearSelection();
    
        if (transformParent == null) {
            Debug.LogError("ClearBoardVisuals: transformParent is not assigned!");
            return;
        }
    
        // Hủy tất cả các GameObject quân cờ (con của transformParent)
         List<GameObject> piecesToDestroy = new List<GameObject>();
         foreach (Transform child in transformParent) {
             // Tìm các con có tên bắt đầu bằng "Piece_"
             if (child.name.StartsWith("Piece_")) {
                 piecesToDestroy.Add(child.gameObject);
             }
             // Hoặc nếu bạn dùng Tag:
             // if (child.CompareTag("Piece")) { // Giả sử có tag "Piece"
             //     piecesToDestroy.Add(child.gameObject);
             // }
         }
    
         // Hủy các đối tượng đã tìm thấy
         // Debug.Log($"Found {piecesToDestroy.Count} pieces to destroy in ClearBoardVisuals.");
         for(int i = piecesToDestroy.Count - 1; i >= 0; i--) { // Hủy ngược để tránh lỗi index
             if (piecesToDestroy[i] != null) {
                 Destroy(piecesToDestroy[i]);
             }
         }
         // Xóa list để giải phóng bộ nhớ (không bắt buộc nhưng nên làm)
         piecesToDestroy.Clear();
    }
     // Vẽ lại bàn cờ từ trạng thái logic (dùng cho Undo)
     public void RedrawBoardFromState(int[,] boardState) {
          ClearBoardVisuals(); // Gọi hàm Clear đã sửa
          if (transformParent == null) return; // Thêm kiểm tra null
     
          for (int x = 0; x < BoardManager.BOARD_SIZE; x++) {
              for (int y = 0; y < BoardManager.BOARD_SIZE; y++) {
                  if (boardState[x, y] != BoardManager.EMPTY) {
                      Vector3 position = GetWorldPosition(x, y);
                      // Kiểm tra vị trí hợp lệ trước khi tạo
                      if (position != Vector3.zero) {
                         GameObject prefab = (boardState[x, y] == BoardManager.BLACK) ? blackPiecePrefab : whitePiecePrefab;
                         if (prefab != null) {
                              GameObject piece = Instantiate(prefab, position, Quaternion.identity, transformParent);
                              piece.name = $"Piece_{x}_{y}"; // Đảm bảo đặt tên đúng chuẩn
                         } else {
                              Debug.LogError($"RedrawBoardFromState: Prefab is null for player {boardState[x, y]}");
                         }
                      }
                       // else { Debug.LogWarning($"RedrawBoardFromState: Could not get world position for ({x},{y})"); }
                  }
              }
          }
      }
    // Lấy vị trí thế giới từ tọa độ logic (giống GetWorldPosition gốc)
    public Vector3 GetWorldPosition(int x, int y)
    {
        // Chuyển đổi tọa độ logic (0-7) sang tên ô ("1x1" - "8x8")
        string cellName = $"{x + 1}x{y + 1}";
        if (transformParent != null)
        {
            Transform cellTransform = transformParent.Find(cellName);
            if (cellTransform != null)
            {
                return cellTransform.position;
            }
            else
            {
                Debug.LogError($"GetWorldPosition: Cell transform '{cellName}' not found under '{transformParent.name}'.");
                return Vector3.zero; // Trả về vị trí không hợp lệ
            }
        }
        Debug.LogError("GetWorldPosition: transformParent is not assigned.");
        return Vector3.zero;
    }
}