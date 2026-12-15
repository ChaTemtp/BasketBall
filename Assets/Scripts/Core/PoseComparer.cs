using UnityEngine;

public class PoseComparer : MonoBehaviour
{
    [Header("ค่าความคลาดเคลื่อนสูงสุดที่ยอมรับได้ต่อจุด (องศา)")]
    [Tooltip("ถ้าต่างจาก reference เกินนี้ = ได้ 0 คะแนนสำหรับจุดนั้น")]
    public float maxAllowedDifference = 45f;

    [Header("น้ำหนักคะแนนแต่ละจุด (รวมกันควรเป็น 1.0)")]
    public float elbowWeight = 0.4f;
    public float shoulderWeight = 0.3f;
    public float kneeWeight = 0.3f;

    public struct ComparisonResult
    {
        public float elbowScore;
        public float shoulderScore;
        public float kneeScore;
        public float overallAccuracy; // 0-100%
    }

    public ComparisonResult Compare(PoseAnalyzer.PoseAngles userAngles, PoseAnalyzer.PoseAngles referenceAngles)
    {
        ComparisonResult result = new ComparisonResult();

        result.elbowScore = CalculateScore(userAngles.elbowAngle, referenceAngles.elbowAngle);
        result.shoulderScore = CalculateScore(userAngles.shoulderAngle, referenceAngles.shoulderAngle);
        result.kneeScore = CalculateScore(userAngles.kneeAngle, referenceAngles.kneeAngle);

        result.overallAccuracy =
            (result.elbowScore * elbowWeight) +
            (result.shoulderScore * shoulderWeight) +
            (result.kneeScore * kneeWeight);

        Debug.Log($"📊 ผลเปรียบเทียบ:\n" +
                   $"ศอก: {userAngles.elbowAngle:F1}° vs {referenceAngles.elbowAngle:F1}° → {result.elbowScore:F1}%\n" +
                   $"ไหล่: {userAngles.shoulderAngle:F1}° vs {referenceAngles.shoulderAngle:F1}° → {result.shoulderScore:F1}%\n" +
                   $"เข่า: {userAngles.kneeAngle:F1}° vs {referenceAngles.kneeAngle:F1}° → {result.kneeScore:F1}%\n" +
                   $"✅ คะแนนรวม: {result.overallAccuracy:F1}%");

        return result;
    }

    private float CalculateScore(float userAngle, float referenceAngle)
    {
        float difference = Mathf.Abs(userAngle - referenceAngle);
        float score = 100f * (1f - (difference / maxAllowedDifference));
        return Mathf.Clamp(score, 0f, 100f);
    }
}