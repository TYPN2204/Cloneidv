// using UnityEngine;
// using UnityEngine.EventSystems;
//
// [RequireComponent(typeof(BoxCollider2D))]
// public class Cell : MonoBehaviour, IPointerClickHandler
// {
//     // Giữ nguyên giá trị 1-based (1-8)
//     public int Row { get; private set; }
//     public int Col { get; private set; }
//
//     void Start()
//     {
//         ParsePositionFromName();
//         GetComponent<BoxCollider2D>().size = new Vector2(1, 1);
//     }
//
//     private void ParsePositionFromName()
//     {
//         string[] parts = name.Split('x');
//         if (parts.Length == 2 && int.TryParse(parts[0], out int r) && int.TryParse(parts[1], out int c))
//         {
//             // Kiểm tra giá trị từ 1-8
//             if (r < 1 || r > 8 || c < 1 || c > 8)
//             {
//                 Debug.LogError($"Invalid cell name: {name}");
//                 return;
//             }
//             Row = r; // Không trừ 1
//             Col = c;
//         }
//         else
//         {
//             Debug.LogError($"Invalid cell name format: {name}");
//         }
//     }
//
//     public void OnPointerClick(PointerEventData eventData)
//     {
//         Reversi.Script.Reversi_GameManager.Instance.PlayerTryPlacePiece(this);
//     }
// }