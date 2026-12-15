using UnityEngine;
using UnityEngine.UI;

public class ExamplePopup : MonoBehaviour
{
    [Header("Popup")]
    public GameObject popupPanel; // ตัวครอบ popup ทั้งหมด (พื้นหลังทึบ + รูป)
    public Image exampleImage;

    [Header("Reference")]
    public ReferencePose referencePose;

    public void ShowExample()
    {
        if (referencePose == null || exampleImage == null || popupPanel == null)
        {
            Debug.LogWarning("ExamplePopup: ยังผูกค่าไม่ครบ");
            return;
        }

        Sprite example = referencePose.GetExampleImage();

        if (example == null)
        {
            Debug.LogWarning("ExamplePopup: ยังไม่ได้ใส่รูปตัวอย่างสำหรับโหมดนี้");
            return;
        }

        exampleImage.sprite = example;
        popupPanel.SetActive(true);
    }

    public void HideExample()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }
}