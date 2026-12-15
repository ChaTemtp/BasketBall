using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Text;

public class PhotoCapture : MonoBehaviour
{
    public Texture2D capturedPhoto;
    public RawImage previewImage;
    public GameObject captureButton;

    [Header("MoveNet")]
    public MoveNetTester moveNetTester;

    [Header("Skeleton Overlay")]
    public SkeletonOverlayRenderer skeletonOverlayRenderer;

    [Header("Pose Analysis")]
    public PoseAnalyzer poseAnalyzer;

    [Header("Comparison")]
    public ReferencePose referencePose;
    public PoseComparer poseComparer;

    [Header("Result UI")]
    public TMP_Text resultText;
    public TextFadeIn resultTextFade;

    [Header("Score Display (new)")]
    public ScoreCountUp scorePercentText;
    public TMP_Text bestScoreText;
    public TMP_Text historyText;
    public SessionStats sessionStats;

    [Header("Audio (new)")]
    public AudioSource audioSource;
    public AudioClip shutterSound;
    public AudioClip successSound;

    [Header("Loading")]
    public LoadingSpinner loadingSpinner;

    [Header("Swipe Control")]
    public SwipeToClose previewSwipe;

    [Header("Tip Thresholds")]
    public float tipThreshold = 8f;

    private bool isProcessing = false;

    void Start()
    {
        if (previewImage != null)
        {
            previewImage.gameObject.SetActive(false);
        }
        if (resultText != null)
        {
            resultText.text = "Stand 2-3m away\nShow full body";
            resultText.color = Color.white;
        }
        if (loadingSpinner != null)
        {
            loadingSpinner.Hide();
        }
        if (bestScoreText != null)
        {
            bestScoreText.text = "";
        }
        if (historyText != null)
        {
            historyText.text = "";
        }
    }

    public void OnCaptureButtonPressed()
    {
        if (isProcessing)
        {
            Debug.LogWarning("กำลังประมวลผลอยู่ กดถ่ายซ้ำไม่ได้ตอนนี้");
            return;
        }
        StartCoroutine(CapturePhoto());
    }

    public void ShowCaptureButton()
    {
        if (captureButton != null)
        {
            captureButton.SetActive(true);
        }
    }

    private IEnumerator CapturePhoto()
    {
        isProcessing = true;

        if (previewSwipe != null)
        {
            previewSwipe.enabled = false;
        }

        if (previewImage != null)
        {
            previewImage.gameObject.SetActive(false);
        }
        if (captureButton != null)
        {
            captureButton.SetActive(false);
        }
        if (resultText != null)
        {
            resultText.text = "";
        }
        if (loadingSpinner != null)
        {
            loadingSpinner.Hide();
        }

        if (skeletonOverlayRenderer != null)
        {
            skeletonOverlayRenderer.Clear();
        }

        yield return new WaitForEndOfFrame();

        // เสียงชัตเตอร์ตอนถ่าย
        if (audioSource != null && shutterSound != null)
        {
            audioSource.PlayOneShot(shutterSound);
        }

        Texture2D screenTexture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        screenTexture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        screenTexture.Apply();

        capturedPhoto = screenTexture;

        if (previewImage != null)
        {
            previewImage.texture = capturedPhoto;
            previewImage.gameObject.SetActive(true);
        }

        Debug.Log("ถ่ายภาพสำเร็จ: " + capturedPhoto.width + "x" + capturedPhoto.height);

        if (loadingSpinner != null)
        {
            loadingSpinner.Show();
        }
        if (resultText != null)
        {
            resultText.text = "";
        }

        yield return null;
        yield return new WaitForEndOfFrame();

        if (moveNetTester != null)
        {
            Vector3[] keypoints = null;
            yield return moveNetTester.RunPoseDetectionAsync(capturedPhoto, k => keypoints = k);

            if (keypoints != null)
            {
                Debug.Log("ตรวจจับท่าทางสำเร็จ: ได้ " + keypoints.Length + " จุด");

                if (skeletonOverlayRenderer != null)
                {
                    skeletonOverlayRenderer.DrawSkeleton(keypoints);
                }

                if (poseAnalyzer != null)
                {
                    PoseAnalyzer.PoseAngles userAngles = poseAnalyzer.CalculateRightSideAngles(keypoints);

                    if (userAngles.isValid)
                    {
                        Debug.Log("คำนวณมุมสำเร็จ พร้อมเทียบกับท่าต้นแบบ");

                        if (referencePose != null && poseComparer != null)
                        {
                            PoseAnalyzer.PoseAngles refAngles = referencePose.GetReferenceAngles();
                            PoseComparer.ComparisonResult result = poseComparer.Compare(userAngles, refAngles);

                            if (loadingSpinner != null) loadingSpinner.Hide();

                            // เสียงตอนคะแนนดี
                            if (audioSource != null && successSound != null && result.overallAccuracy >= 80f)
                            {
                                audioSource.PlayOneShot(successSound);
                            }

                            // บันทึกสถิติ (Best Score + History)
                            if (sessionStats != null)
                            {
                                sessionStats.AddScore(result.overallAccuracy);

                                if (bestScoreText != null)
                                {
                                    bestScoreText.text = $"Best: {sessionStats.GetBestScore():F0}%";
                                }
                                if (historyText != null)
                                {
                                    historyText.text = sessionStats.GetHistoryString();
                                }
                            }

                            // คะแนนใหญ่นับขึ้น
                            if (scorePercentText != null)
                            {
                                scorePercentText.AnimateTo(result.overallAccuracy);
                            }

                            if (resultText != null)
                            {
                                resultText.text = BuildResultText(userAngles, refAngles, result);
                                resultText.color = GetOverallColor(result.overallAccuracy);
                                if (resultTextFade != null) resultTextFade.ShowWithFade();
                            }
                        }
                        else
                        {
                            Debug.LogWarning("ยังไม่ได้ผูก ReferencePose หรือ PoseComparer");
                            if (loadingSpinner != null) loadingSpinner.Hide();
                        }
                    }
                    else
                    {
                        Debug.LogWarning("คำนวณมุมไม่สำเร็จ (angles.isValid = false)");
                        if (loadingSpinner != null) loadingSpinner.Hide();

                        if (resultText != null)
                        {
                            resultText.text = "Pose not clear\nTry again";
                            resultText.color = new Color(0.9f, 0.2f, 0.2f);
                            if (resultTextFade != null) resultTextFade.ShowWithFade();
                        }
                    }
                }
            }
            else
            {
                Debug.LogWarning("MoveNet ตรวจจับท่าทางไม่สำเร็จ (keypoints เป็น null)");
                if (loadingSpinner != null) loadingSpinner.Hide();
            }
        }
        else
        {
            Debug.LogWarning("ยังไม่ได้ผูก MoveNetTester ใน Inspector");
            if (loadingSpinner != null) loadingSpinner.Hide();
        }

        if (previewSwipe != null)
        {
            previewSwipe.enabled = true;
        }

        isProcessing = false;
    }

    private string BuildResultText(PoseAnalyzer.PoseAngles user, PoseAnalyzer.PoseAngles reference, PoseComparer.ComparisonResult result)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"{GetIcon(result.elbowScore)} Elbow: {result.elbowScore:F0}%");
        sb.AppendLine($"{GetIcon(result.shoulderScore)} Shoulder: {result.shoulderScore:F0}%");
        sb.AppendLine($"{GetIcon(result.kneeScore)} Knee: {result.kneeScore:F0}%");

        string tip = GetBestTip(user, reference, result);
        if (!string.IsNullOrEmpty(tip))
        {
            sb.AppendLine();
            sb.AppendLine($"💡 {tip}");
        }
        return sb.ToString();
    }

    private string GetIcon(float score)
    {
        if (score >= 80f) return "✅";
        if (score >= 50f) return "⚠️";
        return "❌";
    }

    private Color GetOverallColor(float accuracy)
    {
        if (accuracy >= 80f) return new Color(0.2f, 0.85f, 0.3f);
        if (accuracy >= 50f) return new Color(1f, 0.75f, 0.1f);
        return new Color(0.9f, 0.2f, 0.2f);
    }

    private string GetBestTip(PoseAnalyzer.PoseAngles user, PoseAnalyzer.PoseAngles reference, PoseComparer.ComparisonResult result)
    {
        float lowestScore = Mathf.Min(result.elbowScore, result.shoulderScore, result.kneeScore);
        if (lowestScore >= 80f) return "Great form! Keep it up.";

        if (lowestScore == result.elbowScore)
            return GetAngleTip("elbow", user.elbowAngle, reference.elbowAngle);
        else if (lowestScore == result.shoulderScore)
            return GetAngleTip("shoulder", user.shoulderAngle, reference.shoulderAngle);
        else
            return GetAngleTip("knee", user.kneeAngle, reference.kneeAngle);
    }

    private string GetAngleTip(string jointName, float userAngle, float refAngle)
    {
        float diff = userAngle - refAngle;
        if (Mathf.Abs(diff) < tipThreshold) return "";
        return diff > 0
            ? $"Try bending your {jointName} a bit more."
            : $"Try straightening your {jointName} a bit more.";
    }
}