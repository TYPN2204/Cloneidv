// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using UnityEngine.InputSystem.HID;
// using UnityEngine.UI;
//
// public class MenuManager : MonoBehaviour
// {
//     //Buttons
//     public Button button_PVE;
//     public Button button_PVP;
//     public Button button_Easy;
//     public Button button_Medium;
//     public Button button_Hard;
//     public Button button_Player;
//     public Button button_AI;
//     public Button button_Random;
//     //Image checked
//     public GameObject check;
//     //pivot check
//     public GameObject PVE_check;
//     public GameObject PVP_check;
//     public GameObject Easy_check;
//     public GameObject Medium_check;
//     public GameObject Hard_check;
//     public GameObject Player_check;
//     public GameObject AI_check;
//     public GameObject Random_check;
//     void Start()
//     {
//         //button event
//         button_PVE.onClick.AddListener(PVEButton);
//         button_PVP.onClick.AddListener(PVPButton);
//         button_Easy.onClick.AddListener(EasyButton);
//         button_Medium.onClick.AddListener(MediumButton);
//         button_Hard.onClick.AddListener(HardButton);
//         button_Player.onClick.AddListener(PlayerButton);
//         button_AI.onClick.AddListener(AIButton);
//         button_Random.onClick.AddListener(RandomButton);
//         
//         //default check
//         
//     }
//
//     void PVEButton()
//     {
//         FindObjectOfType<GameSettings>().IsPVE = true;
//         button_Easy.gameObject.SetActive(true);
//         button_Hard.gameObject.SetActive(true);
//         button_Medium.gameObject.SetActive(true);
//         button_Player.gameObject.SetActive(true);
//         button_AI.gameObject.SetActive(true);
//         button_Random.gameObject.SetActive(true);
//     }
//
//     void PVPButton()
//     {
//         FindObjectOfType<GameSettings>().IsPVE = false;
//         button_Easy.gameObject.SetActive(false);
//         button_Hard.gameObject.SetActive(false);
//         button_Medium.gameObject.SetActive(false);
//         button_Player.gameObject.SetActive(false);
//         button_AI.gameObject.SetActive(false);
//         button_Random.gameObject.SetActive(false);
//     }
//
//     void EasyButton()
//     {
//         FindObjectOfType<GameSettings>().Difficulty = 0;
//     }
//
//     void MediumButton()
//     {
//         FindObjectOfType<GameSettings>().Difficulty = 1;
//     }
//
//     void HardButton()
//     {
//         FindObjectOfType<GameSettings>().Difficulty = 2;
//     }
//
//     void PlayerButton()
//     {
//         FindObjectOfType<GameSettings>().FirstMove = 0;
//     }
//
//     void AIButton()
//     {
//         FindObjectOfType<GameSettings>().FirstMove = 1;
//     }
//
//     void RandomButton()
//     {
//         FindObjectOfType<GameSettings>().FirstMove = 2;
//     }
// }
