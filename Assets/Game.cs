using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    public Button DeepSea, TradingCard, Reversi;
    // Start is called before the first frame update
    void Start()
    {
        DeepSea.onClick.AddListener(OnDeepSeaClick);
        TradingCard.onClick.AddListener(onTradingCardClick);
        Reversi.onClick.AddListener(onReversiClick);
    }


     void OnDeepSeaClick()
    {
        SceneManager.LoadScene("DeepSea_Scene/DeepSea");
    }

     void onTradingCardClick()
    {
        SceneManager.LoadScene("TradingCard_Scene/Trading Card");
        
    }

    void onReversiClick()
    {
        SceneManager.LoadScene("Reversi_Scene/Reversi Main Menu");
    }
}
