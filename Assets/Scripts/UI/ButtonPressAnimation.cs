using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class ButtonPressAnimation : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale Animation")]
    [Tooltip("ขนาดตอนกด (1 = ขนาดปกติ, 0.9 = เล็กลง 10%)")]
    public float pressedScale = 0.85f;

    [Tooltip("ความเร็วตอนหด/เด้งกลับ (วินาที)")]
    public float animSpeed = 0.1f;

    [Header("Sound")]
    public AudioClip clickSound;
    [Range(0f, 1f)]
    public float volume = 0.7f;

    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Coroutine animCoroutine;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        originalScale = rectTransform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        PlayAnim(originalScale * pressedScale);
        PlaySound();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        PlayAnim(originalScale);
    }

    private void PlaySound()
    {
        if (clickSound != null)
        {
            Vector3 pos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(clickSound, pos, volume);
        }
    }

    private void PlayAnim(Vector3 targetScale)
    {
        if (animCoroutine != null)
        {
            StopCoroutine(animCoroutine);
        }
        animCoroutine = StartCoroutine(ScaleRoutine(targetScale));
    }

    private IEnumerator ScaleRoutine(Vector3 targetScale)
    {
        Vector3 startScale = rectTransform.localScale;
        float elapsed = 0f;

        while (elapsed < animSpeed)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float t = Mathf.Clamp01(elapsed / animSpeed);
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
            yield return null;
        }

        rectTransform.localScale = targetScale;
    }
}