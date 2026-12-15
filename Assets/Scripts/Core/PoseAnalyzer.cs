using UnityEngine;

public class PoseAnalyzer : MonoBehaviour
{
    // MoveNet keypoint indices (ฝั่งขวา)
    private const int RIGHT_SHOULDER = 6;
    private const int RIGHT_ELBOW = 8;
    private const int RIGHT_WRIST = 10;
    private const int RIGHT_HIP = 12;
    private const int RIGHT_KNEE = 14;
    private const int RIGHT_ANKLE = 16;

    private const float MIN_CONFIDENCE = 0.2f; // ต่ำกว่านี้ถือว่าจุดไม่น่าเชื่อถือ

    [System.Serializable]
    public struct PoseAngles
    {
        public float elbowAngle;
        public float shoulderAngle;
        public float kneeAngle;
        public bool isValid; // true ถ้าจุดที่ใช้คำนวณครบและ confidence พอ
    }

    // เก็บค่า confidence ล่าสุดไว้ให้สคริปต์อื่นอ่านได้ (เช่น เอาไปโชว์บนจอตอน debug)
    [HideInInspector] public float lastShoulderConf;
    [HideInInspector] public float lastElbowConf;
    [HideInInspector] public float lastWristConf;
    [HideInInspector] public float lastHipConf;
    [HideInInspector] public float lastKneeConf;
    [HideInInspector] public float lastAnkleConf;

    // ======================================================
    // เรียกใช้จากภายนอก ส่ง keypoints (จาก MoveNetTester) เข้ามา
    // ======================================================
    public PoseAngles CalculateRightSideAngles(Vector3[] keypoints)
    {
        PoseAngles angles = new PoseAngles();

        if (keypoints == null || keypoints.Length < 17)
        {
            Debug.LogWarning("PoseAnalyzer: keypoints ไม่ครบ");
            angles.isValid = false;
            return angles;
        }

        // เก็บค่า confidence ไว้เสมอ (ก่อนเช็คว่าผ่านเกณฑ์หรือไม่)
        lastShoulderConf = keypoints[RIGHT_SHOULDER].z;
        lastElbowConf = keypoints[RIGHT_ELBOW].z;
        lastWristConf = keypoints[RIGHT_WRIST].z;
        lastHipConf = keypoints[RIGHT_HIP].z;
        lastKneeConf = keypoints[RIGHT_KNEE].z;
        lastAnkleConf = keypoints[RIGHT_ANKLE].z;

        Debug.Log($"[Confidence] Shoulder={lastShoulderConf:F2} Elbow={lastElbowConf:F2} Wrist={lastWristConf:F2} Hip={lastHipConf:F2} Knee={lastKneeConf:F2} Ankle={lastAnkleConf:F2}");

        // เช็คว่าจุดที่จำเป็นมี confidence พอไหม
        bool confidenceOk =
            lastShoulderConf > MIN_CONFIDENCE &&
            lastElbowConf > MIN_CONFIDENCE &&
            lastWristConf > MIN_CONFIDENCE &&
            lastHipConf > MIN_CONFIDENCE &&
            lastKneeConf > MIN_CONFIDENCE &&
            lastAnkleConf > MIN_CONFIDENCE;

        if (!confidenceOk)
        {
            Debug.LogWarning("PoseAnalyzer: บางจุดมี confidence ต่ำเกินไป อาจตรวจจับไม่แม่นยำ");
            angles.isValid = false;
            return angles;
        }

        // ดึงตำแหน่ง (x, y) ของแต่ละจุด (ไม่เอา confidence ตรงนี้)
        Vector2 shoulder = new Vector2(keypoints[RIGHT_SHOULDER].x, keypoints[RIGHT_SHOULDER].y);
        Vector2 elbow = new Vector2(keypoints[RIGHT_ELBOW].x, keypoints[RIGHT_ELBOW].y);
        Vector2 wrist = new Vector2(keypoints[RIGHT_WRIST].x, keypoints[RIGHT_WRIST].y);
        Vector2 hip = new Vector2(keypoints[RIGHT_HIP].x, keypoints[RIGHT_HIP].y);
        Vector2 knee = new Vector2(keypoints[RIGHT_KNEE].x, keypoints[RIGHT_KNEE].y);
        Vector2 ankle = new Vector2(keypoints[RIGHT_ANKLE].x, keypoints[RIGHT_ANKLE].y);

        // คำนวณมุมแต่ละจุด
        angles.elbowAngle = CalculateAngle(shoulder, elbow, wrist);
        angles.shoulderAngle = CalculateAngle(hip, shoulder, elbow);
        angles.kneeAngle = CalculateAngle(hip, knee, ankle);
        angles.isValid = true;

        Debug.Log($"มุมศอก: {angles.elbowAngle:F1}°, มุมไหล่: {angles.shoulderAngle:F1}°, มุมเข่า: {angles.kneeAngle:F1}°");

        return angles;
    }

    // ======================================================
    // คำนวณมุมที่จุด "vertex" ระหว่างเวกเตอร์ vertex→pointA กับ vertex→pointB
    // ======================================================
    private float CalculateAngle(Vector2 pointA, Vector2 vertex, Vector2 pointB)
    {
        Vector2 vectorA = pointA - vertex;
        Vector2 vectorB = pointB - vertex;

        float dot = Vector2.Dot(vectorA, vectorB);
        float magnitudeA = vectorA.magnitude;
        float magnitudeB = vectorB.magnitude;

        if (magnitudeA == 0 || magnitudeB == 0)
        {
            return 0f;
        }

        float cosAngle = dot / (magnitudeA * magnitudeB);
        cosAngle = Mathf.Clamp(cosAngle, -1f, 1f);

        float angleRad = Mathf.Acos(cosAngle);
        float angleDeg = angleRad * Mathf.Rad2Deg;

        return angleDeg;
    }
}