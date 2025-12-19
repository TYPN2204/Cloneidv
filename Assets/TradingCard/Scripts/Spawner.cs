using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    public Card[] cards;
    public List<Transform> pivot;
    public List<Transform> targetPivot;
    public List<GameObject> targetCard;
    public List<GameObject> selectedTargets;
    public void StartButton()
    {
        if (pivot.Count > 1 && pivot.Count % 2 == 0)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                SpawnCard(cards[i]);
            }
        }
        else if (pivot.Count > 1 && pivot.Count % 2 == 1)
        {
            pivot.RemoveAt(pivot.Count - 1);
        }
        else if (pivot.Count == 1)
        {
            Debug.Log("Error");
        }
    }

    public void spawnTargetCard()
    {
        if (targetPivot.Count == 3 && targetCard.Count >= 3)
        {
            // Chọn ngẫu nhiên 3 target khác nhau
            List<int> randomIndexes = new List<int>();
            while (randomIndexes.Count < 3)
            {
                int r = Random.Range(0, targetCard.Count);
                if (!randomIndexes.Contains(r))
                {
                    randomIndexes.Add(r);
                    selectedTargets.Add(targetCard[r]);
                }
            }

            // Spawn vào targetPivot
            for (int i = 0; i < 3; i++)
            {
                SpawnTarget(selectedTargets[i], targetPivot[i]);
            }
        }
        else
        {
            Debug.LogError("targetPivot phải có đúng 3 phần tử và targetCard phải có ít nhất 3 phần tử.");
        }
    }
    void SpawnCard(Card card)
    {
        for (int i = 0; i < 2; i++)
        {
            if (pivot.Count == 0) return;

            int randomPivot = Random.Range(0, pivot.Count);
            Instantiate(card, pivot[randomPivot].position, Quaternion.identity);
            pivot[randomPivot].gameObject.SetActive(false);
            pivot.RemoveAt(randomPivot);
        }
    }

    void SpawnTarget(GameObject targetSprite, Transform spawnPosition)
    {
        Instantiate(targetSprite, spawnPosition.position, Quaternion.identity);
    }
}