using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [SerializeField] public Text scoreTextW; // Text điểm Trắng
    [SerializeField] public Text scoreTextB; // Text điểm Đen

    public void UpdateScoreUI(int blackScore, int whiteScore)
    {
        if (scoreTextB != null) scoreTextB.text = "" + blackScore;
        if (scoreTextW != null) scoreTextW.text = "" + whiteScore;
    }

}