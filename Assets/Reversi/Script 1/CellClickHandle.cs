using UnityEngine;

public class CellClickHandler : MonoBehaviour
{
    // <<< Sử dụng kiểu dữ liệu chung object hoặc dynamic để lưu controller >>>
    // Hoặc tốt hơn là tạo một Interface hoặc Base Class chung (sẽ phức tạp hơn)
    private object gameControllerRef = null;
    private System.Action<string> onCellClickedAction = null;
    private System.Func<bool> canPlayerClickFunc = null;

    void Start()
    {
        // Ưu tiên tìm PVP Controller trước
        PVP_GameController pvpController = FindObjectOfType<PVP_GameController>();
        if (pvpController != null)
        {
            gameControllerRef = pvpController;
            // Lưu trữ các hành động (Action/Func) để gọi sau này
            onCellClickedAction = pvpController.OnCellClicked;
            canPlayerClickFunc = pvpController.CanPlayerClick;
            // Debug.Log($"CellClickHandler on {gameObject.name} found PVP_GameController.");
        }
        else
        {
            // Nếu không thấy PVP Controller, tìm PVE Controller
            GameController pveController = FindObjectOfType<GameController>();
            if (pveController != null)
            {
                gameControllerRef = pveController;
                onCellClickedAction = pveController.OnCellClicked;
                canPlayerClickFunc = pveController.CanPlayerClick;
                 // Debug.Log($"CellClickHandler on {gameObject.name} found GameController.");
            }
            else
            {
                // Không tìm thấy controller nào
                Debug.LogError($"CellClickHandler on {gameObject.name} could not find a suitable Game Controller (PVP or PVE)!");
            }
        }
    }

    void OnMouseDown()
    {
        // Kiểm tra xem đã tìm thấy controller và có thể click không
        if (gameControllerRef != null && canPlayerClickFunc != null && canPlayerClickFunc())
        {
            // Gọi hành động OnCellClicked đã lưu trữ
            onCellClickedAction?.Invoke(gameObject.name);
        }
         // else { Debug.Log($"Click on {gameObject.name} ignored."); }
    }
}