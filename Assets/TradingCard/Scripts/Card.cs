using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Unity.VisualScripting;

public class Card : MonoBehaviour
{
    public int id;
    public bool isSelected;
    public GameObject cardImage;
    public Sprite cardFinishImage;
    public GameObject shadowCardImage;
    private Vector3 _cardPos;
    void Start()
    {
        _cardPos = this.transform.position;
        shadowCardImage = Instantiate(shadowCardImage, new Vector3(_cardPos.x-0.08f, _cardPos.y+0.01f, _cardPos.z+2f), Quaternion.identity);
        shadowCardImage.SetActive(true);
        StartCoroutine(ShowCard());
    }

    IEnumerator ShowCard()
    {
        yield return new WaitForSeconds(0.6f);
        OpenCard();
        yield return new WaitForSeconds(1.5f);
        ClearCard();
        FindObjectOfType<GameManager>().isTiming=true;
        FindObjectOfType<GameManager>().isTargetSpawn=true;
    }

    public void ClearCard()
    {
        gameObject.transform.DORotate(new Vector3(0, 0, 0), 0.5f);
        gameObject.transform.DOScale(new Vector3(0.38f,0.38f,0.38f), 0.5f);
        gameObject.transform.DOJump(new Vector3(_cardPos.x+0.25f, _cardPos.y, _cardPos.z-0.33f),0.1f,1, 0.25f).OnComplete(
            () =>
            {
                gameObject.transform.DOMove(new Vector3(_cardPos.x, _cardPos.y, _cardPos.z - 0.33f), 0.25f);
            });
        shadowCardImage.transform.DORotate(new Vector3(0, 90, 0), 0.25f,RotateMode.FastBeyond360).OnComplete(
            () =>
            {
                shadowCardImage.transform.DORotate(new Vector3(0, 0, 0), 0.25f,RotateMode.FastBeyond360);
            });
        shadowCardImage.transform.DOMove(new Vector3(this.transform.position.x-0.08f, this.transform.position.y+0.01f, this.transform.position.z+2f), 0.5f);
        isSelected = false;
    }
    public void OpenCard()
    {
        gameObject.transform.DORotate(new Vector3(0, -180, 0), 0.5f);
        gameObject.transform.DOScale(new Vector3(0.43f,0.43f,0.43f), 0.5f);
        gameObject.transform.DOJump(new Vector3(_cardPos.x-0.25f, _cardPos.y, _cardPos.z+0.33f),0.1f,1, 0.25f).OnComplete(
            () =>
            {
                gameObject.transform.DOMove(new Vector3(_cardPos.x, _cardPos.y, _cardPos.z + 0.33f), 0.25f);
            });
        shadowCardImage.transform.DORotate(new Vector3(0, 90, 0), 0.25f,RotateMode.FastBeyond360).OnComplete(
            () =>
            {
                shadowCardImage.transform.DORotate(new Vector3(0, 0, 0), 0.25f,RotateMode.FastBeyond360);
            });
        shadowCardImage.transform.DOMove(new Vector3(gameObject.transform.position.x-0.25f, gameObject.transform.position.y-0.3f, gameObject.transform.position.z+2f),0.5f);
    }
    public void SelectCard()
    {
        if (!isSelected && FindObjectOfType<GameManager>().cardState==GameManager.OpenCardState.Opening)
        {
            isSelected = true;
            OpenCard();
            FindObjectOfType<GameManager>().AddCard(this);
        }
    }

    public void PairingCard()
    {
        cardImage.GetComponent<SpriteRenderer>().sprite = cardFinishImage; 
        cardImage.transform.localScale = new Vector3(1.6f, 1.6f, 1.6f);
        gameObject.transform.DOScale(new Vector3(0.38f,0.38f,0.38f), 0.3f);
        shadowCardImage.transform.DOMove(new Vector3(this.transform.position.x-0.08f, this.transform.position.y+0.01f, this.transform.position.z+2f), 0.3f);
    }


}