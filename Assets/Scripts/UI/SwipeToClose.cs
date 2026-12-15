using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class SwipeToClose : MonoBehaviour, IDragHandler, IEndDragHandler
{
    private Vector2 startPos;
    public float swipeThreshold = 150f;

    public TMP_Text resultText;
    public PhotoCapture photoCapture;

    [Header("Clear on swipe (new)")]
    public TMP_Text scorePercentText;
    public TMP_Text bestScoreText;
    public TMP_Text historyText;
    public SkeletonOverlayRenderer skeletonOverlayRenderer;

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        float distance = Vector2.Distance(eventData.pressPosition, eventData.position);

        if (distance > swipeThreshold)
        {
            gameObject.SetActive(false);
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

            if (resultText != null)
            {
                resultText.text = "";
            }

            // เคลียร์ข้อความคะแนนทั้ง 3 ตัวไปพร้อมกัน
            if (scorePercentText != null)
            {
                scorePercentText.text = "";
            }
            if (bestScoreText != null)
            {
                bestScoreText.text = "";
            }
            if (historyText != null)
            {
                historyText.text = "";
            }

            // เคลียร์เส้น/จุด skeleton overlay ด้วย
            if (skeletonOverlayRenderer != null)
            {
                skeletonOverlayRenderer.Clear();
            }

            if (photoCapture != null)
            {
                photoCapture.ShowCaptureButton();
            }
        }
        else
        {
            GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        }
    }
}