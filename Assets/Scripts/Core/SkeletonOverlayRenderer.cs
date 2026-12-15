using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// วาดจุด (keypoint) และเส้นเชื่อม (skeleton) ทับบน UI Image ที่แสดงภาพถ่าย
/// เรียกใช้หลังจากได้ผลลัพธ์จาก MoveNet แล้ว (keypoints แบบ normalized 0-1 เทียบกับภาพ 256x256)
/// </summary>
public class SkeletonOverlayRenderer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform targetImageRect; // RectTransform ของภาพที่ถ่าย (เช่น capturedPhotoImage)
    [SerializeField] private Transform overlayContainer;     // เอาไว้เก็บจุด/เส้นที่ spawn ขึ้นมา (ควรเป็นลูกของ targetImageRect)

    [Header("Prefabs")]
    [SerializeField] private GameObject dotPrefab;  // UI Image วงกลมเล็กๆ (เช่น 12x12)
    [SerializeField] private GameObject linePrefab; // UI Image สี่เหลี่ยมบางๆ ไว้ยืด-หมุนเป็นเส้น (เช่น ความสูง 4px)

    [Header("Style")]
    [SerializeField] private Color dotColor = Color.cyan;
    [SerializeField] private Color leftLineColor = new Color(0.2f, 0.9f, 0.4f);  // เขียว (ฝั่งซ้ายในภาพตัวอย่าง)
    [SerializeField] private Color rightLineColor = new Color(1f, 0.55f, 0.1f);  // ส้ม (ฝั่งขวาที่ระบบใช้คำนวณ)
    [SerializeField, Range(0f, 1f)] private float minConfidenceToShow = 0.2f; // ให้ตรงกับ MIN_CONFIDENCE ใน PoseAnalyzer

    // ลำดับ keypoint มาตรฐานของ MoveNet (COCO 17 จุด)
    private const int NOSE = 0, L_EYE = 1, R_EYE = 2, L_EAR = 3, R_EAR = 4;
    private const int L_SHOULDER = 5, R_SHOULDER = 6, L_ELBOW = 7, R_ELBOW = 8;
    private const int L_WRIST = 9, R_WRIST = 10, L_HIP = 11, R_HIP = 12;
    private const int L_KNEE = 13, R_KNEE = 14, L_ANKLE = 15, R_ANKLE = 16;

    // คู่จุดที่ต้องลากเส้นเชื่อม พร้อมบอกว่าเป็นฝั่งซ้ายหรือขวา (ใช้เลือกสี)
    private static readonly (int a, int b, bool isRight)[] Bones = new (int, int, bool)[]
    {
        (L_SHOULDER, R_SHOULDER, false),
        (L_SHOULDER, L_ELBOW, false), (L_ELBOW, L_WRIST, false),
        (R_SHOULDER, R_ELBOW, true),  (R_ELBOW, R_WRIST, true),
        (L_SHOULDER, L_HIP, false),   (R_SHOULDER, R_HIP, true),
        (L_HIP, R_HIP, false),
        (L_HIP, L_KNEE, false),       (L_KNEE, L_ANKLE, false),
        (R_HIP, R_KNEE, true),        (R_KNEE, R_ANKLE, true),
    };

    private readonly List<GameObject> spawned = new List<GameObject>();

    /// <summary>
    /// วาด skeleton ทับภาพ
    /// keypoints: array ขนาด 17 ช่อง แต่ละช่องคือ (x, y, confidence)
    ///   x, y เป็นค่า normalized 0-1 เทียบกับภาพ input ของโมเดล (256x256)
    /// </summary>
    public void DrawSkeleton(Vector3[] keypoints)
    {
        Clear();

        if (keypoints == null || keypoints.Length < 17 || targetImageRect == null)
            return;

        float width = targetImageRect.rect.width;
        float height = targetImageRect.rect.height;

        // คำนวณตำแหน่งจุดทั้งหมดเป็น local position ก่อน (เทียบ anchor กึ่งกลาง)
        Vector2[] localPos = new Vector2[17];
        for (int i = 0; i < 17; i++)
        {
            float nx = keypoints[i].x;
            float ny = keypoints[i].y;
            // normalized (0,0)=บนซ้าย -> local position เทียบจุดกึ่งกลาง RectTransform
            localPos[i] = new Vector2((nx - 0.5f) * width, (0.5f - ny) * height);
        }

        // วาดเส้นก่อน แล้วค่อยวาดจุดทับด้านบน
        foreach (var bone in Bones)
        {
            if (keypoints[bone.a].z < minConfidenceToShow || keypoints[bone.b].z < minConfidenceToShow)
                continue;

            DrawLine(localPos[bone.a], localPos[bone.b], bone.isRight ? rightLineColor : leftLineColor);
        }

        for (int i = 0; i < 17; i++)
        {
            if (keypoints[i].z < minConfidenceToShow)
                continue;

            DrawDot(localPos[i]);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            if (spawned[i] != null) Destroy(spawned[i]);
        }
        spawned.Clear();
    }

    private void DrawDot(Vector2 localPosition)
    {
        GameObject dot = Instantiate(dotPrefab, overlayContainer);
        var rt = dot.GetComponent<RectTransform>();
        rt.anchoredPosition = localPosition;

        var img = dot.GetComponent<Image>();
        if (img != null) img.color = dotColor;

        spawned.Add(dot);
    }

    private void DrawLine(Vector2 from, Vector2 to, Color color)
    {
        GameObject line = Instantiate(linePrefab, overlayContainer);
        var rt = line.GetComponent<RectTransform>();

        Vector2 dir = to - from;
        float distance = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rt.anchoredPosition = from + dir * 0.5f;
        rt.sizeDelta = new Vector2(distance, rt.sizeDelta.y); // ความสูง/ความหนาเส้น มาจาก prefab
        rt.localEulerAngles = new Vector3(0, 0, angle);

        var img = line.GetComponent<Image>();
        if (img != null) img.color = color;

        spawned.Add(line);
    }
}