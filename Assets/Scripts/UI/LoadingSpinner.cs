using UnityEngine;

public class LoadingSpinner : MonoBehaviour
{
    public float rotationSpeed = 250f;

    void Update()
    {
        // จำกัดเวลาต่อเฟรม กัน spinner กระโดดเมื่อเฟรมยาว และหมุนต่อแม้ timeScale = 0
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        transform.Rotate(0f, 0f, -rotationSpeed * dt);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}