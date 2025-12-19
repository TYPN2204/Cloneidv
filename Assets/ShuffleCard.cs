using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

public class ShuffleCard : MonoBehaviour
{
    public List<GameObject> cards;
    public List<GameObject> pivots;
    private void Start()
    {
        SpawnCard();
        StartCoroutine(Shuffle());
    }

    void SpawnCard()
    {
        foreach(var card in cards)
        {
            cards.Add(card);
        }

        if (cards.Count == pivots.Count)
        {
            for (int i = 0; i < cards.Count; i++)
            {
                Instantiate(cards[i], pivots[i].transform);
            } 
        }
        else Debug.Log("card # pivot");
    }

    IEnumerator Shuffle()
    {
        foreach (var card in cards)
        {
            card.transform.DORotate(new Vector3(0, 180, 0), 0.2f);
            yield return new WaitForSeconds(0.1f);
        }
        yield return new WaitForSeconds(0.2f);

        foreach (var card in cards)
        {
            if (card.transform.position.y < 0)
            {
                
            }
        }
    }
}
