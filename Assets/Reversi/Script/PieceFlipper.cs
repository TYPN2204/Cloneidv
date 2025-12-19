// using System.Collections;
// using UnityEngine;
// using Reversi.Script; // Thêm dòng này
//
// [RequireComponent(typeof(SpriteRenderer))]
// public class PieceFlipper : MonoBehaviour
// {
//     [SerializeField] private Sprite _blackSprite;
//     [SerializeField] private Sprite _whiteSprite;
//     
//     // Sửa thành Reversi_GameManager.PieceType
//     public Reversi_GameManager.PieceType CurrentType { get; private set; }
//     private SpriteRenderer _spriteRenderer;
//
//     void Awake() => _spriteRenderer = GetComponent<SpriteRenderer>();
//
//     // Tham chiếu đúng namespace
//     public void Initialize(Reversi_GameManager.PieceType type)
//     {
//         CurrentType = type;
//         _spriteRenderer.sprite = type == Reversi_GameManager.PieceType.Black ? _blackSprite : _whiteSprite;
//     
//     }
//
//     // Tham chiếu đúng namespace
//     public void FlipTo(Reversi_GameManager.PieceType newType)
//     {
//         CurrentType = newType;
//         StartCoroutine(FlipAnimation());
//     }
//
//     private IEnumerator FlipAnimation()
//     {
//         float duration = 0.5f;
//         Vector3 originalScale = transform.localScale;
//
//         // Phase 1: Thu nhỏ
//         for (float t = 0; t < duration/2; t += Time.deltaTime)
//         {
//             transform.localScale = Vector3.Lerp(originalScale, new Vector3(0.1f, 1, 1), t/(duration/2));
//             yield return null;
//         }
//
//         _spriteRenderer.sprite = CurrentType == Reversi_GameManager.PieceType.Black ? _blackSprite : _whiteSprite;
//
//         // Phase 2: Phóng to lại
//         for (float t = 0; t < duration/2; t += Time.deltaTime)
//         {
//             transform.localScale = Vector3.Lerp(new Vector3(0.1f, 1, 1), originalScale, t/(duration/2));
//             yield return null;
//         }
//     }
// }