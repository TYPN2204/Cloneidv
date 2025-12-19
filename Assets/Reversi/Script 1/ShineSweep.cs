using UnityEngine;
using DG.Tweening;
using System.Collections;

public class ShineSweep : MonoBehaviour
{
    private Material mat;

    void Awake()
    {
        mat = GetComponent<Renderer>().material;
        transform.rotation = Quaternion.Euler(45, 90, -90);
        mat.color = new Color(1f, 0.9f, 0.5f, 0f);
    }

    void OnEnable()
    {
        StartCoroutine(ShineEffect());
    }

    IEnumerator ShineEffect()
    {
        // Fade in
        mat.DOColor(new Color(1f, 0.9f, 0.5f, 1f), 0.1f);
        
        // Rotation
        transform.DORotate(new Vector3(
                transform.eulerAngles.x,
                transform.eulerAngles.y, 
                transform.eulerAngles.z + 180), 
            0.15f, 
            RotateMode.FastBeyond360
        );

        // Chờ hoàn thành fade in
        yield return new WaitForSeconds(0.1f);

        // Fade out
        mat.DOColor(new Color(1f, 0.9f, 0.5f, 0f), 0.1f);
        
        // Chờ hoàn thành fade out
        yield return new WaitForSeconds(0.1f);

        Destroy(gameObject);
    }
}