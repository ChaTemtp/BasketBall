using UnityEngine;
using TMPro;
using System.Collections;

public class ScoreCountUp : MonoBehaviour
{
    private TMP_Text targetText;
    private Coroutine countCoroutine;

    void Awake()
    {
        targetText = GetComponent<TMP_Text>();
    }

    public void AnimateTo(float targetValue, float duration = 0.8f)
    {
        if (countCoroutine != null)
        {
            StopCoroutine(countCoroutine);
        }
        countCoroutine = StartCoroutine(CountRoutine(targetValue, duration));
    }

    private IEnumerator CountRoutine(float targetValue, float duration)
    {
        float elapsed = 0f;
        float startValue = 0f;

        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float t = Mathf.Clamp01(elapsed / duration);
            // ease-out ให้ดูนุ่มนวลตอนใกล้จบ
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float current = Mathf.Lerp(startValue, targetValue, eased);

            targetText.text = $"{current:F0}%";
            yield return null;
        }

        targetText.text = $"{targetValue:F0}%";
    }
}