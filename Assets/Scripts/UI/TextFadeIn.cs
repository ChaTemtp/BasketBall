using UnityEngine;
using TMPro;
using System.Collections;

public class TextFadeIn : MonoBehaviour
{
    private TMP_Text targetText;
    private Coroutine fadeCoroutine;

    void Awake()
    {
        targetText = GetComponent<TMP_Text>();
    }

    public void ShowWithFade(float duration = 0.4f)
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(FadeInRoutine(duration));
    }

    private IEnumerator FadeInRoutine(float duration)
    {
        Color c = targetText.color;
        float elapsed = 0f;

        targetText.color = new Color(c.r, c.g, c.b, 0f);

        while (elapsed < duration)
        {
            // จำกัดเวลาต่อเฟรม กัน fade กระโดดข้ามเมื่อเฟรมแรกยาวผิดปกติ
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float alpha = Mathf.Clamp01(elapsed / duration);
            targetText.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }

        targetText.color = new Color(c.r, c.g, c.b, 1f);
    }
}