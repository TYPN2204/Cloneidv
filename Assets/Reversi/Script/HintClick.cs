using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class HintClick : MonoBehaviour
{
    [SerializeField] private float _fadeDuration = 0.3f;
    private SpriteRenderer _spriteRenderer;

    void Awake() => _spriteRenderer = GetComponent<SpriteRenderer>();

    public void ResetAlpha() => _spriteRenderer.color = new Color(1, 1, 1, 0.5f);

    public void TriggerFade() => StartCoroutine(FadeOut());

    private IEnumerator FadeOut()
    {
        float elapsed = 0f;
        Color startColor = _spriteRenderer.color;
        
        while (elapsed < _fadeDuration)
        {
            elapsed += Time.deltaTime;
            _spriteRenderer.color = new Color(1, 1, 1, Mathf.Lerp(startColor.a, 0f, elapsed/_fadeDuration));
            yield return null;
        }
        Destroy(gameObject);
    }
}