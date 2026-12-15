using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using Unity.InferenceEngine;

public class MoveNetTester : MonoBehaviour
{
    [Header("MoveNet Model")]
    public ModelAsset modelAsset;

    [Header("Test Image (optional, for testing only)")]
    public Texture2D testImage;

    [Header("Pose Analysis (optional, for testing only)")]
    public PoseAnalyzer poseAnalyzer;

    [Header("Comparison (optional, for testing only)")]
    public ReferencePose referencePose;
    public PoseComparer poseComparer;

    [Header("Visual Test (optional)")]
    public RawImage testPreviewImage;              // ลาก PhotoPreview ตัวเดียวกับที่ PhotoCapture ใช้
    public SkeletonOverlayRenderer skeletonOverlayRenderer; // ลาก SkeletonOverlay ตัวเดียวกัน

    [Header("Result (readable by other scripts)")]
    public Vector3[] lastKeypoints;

    private Worker worker;

    private const int INPUT_SIZE = 256;
    private const int KEYPOINT_COUNT = 17;

    void Start()
    {
        if (modelAsset == null)
        {
            Debug.LogError("MoveNetTester: Model Asset is not assigned.");
            return;
        }

        try
        {
            Model model = ModelLoader.Load(modelAsset);
            worker = new Worker(model, BackendType.CPU);
            Debug.Log("MoveNet model loaded successfully.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("MoveNet initialization failed:\n" + e);
            return;
        }

        // ไม่รัน testImage อัตโนมัติแล้ว - ต้องกดปุ่มเลือกโหมดก่อน (เรียก RunTestWithCurrentMode())
    }

    // ======================================================
    // เรียกจาก ModeManager หลังเลือกโหมด - รัน testImage แล้วเทียบกับโหมดปัจจุบัน
    // (log ลง Console + โชว์ภาพ/วาด skeleton ทับให้ดูด้วย)
    // ======================================================
    public void RunTestWithCurrentMode()
    {
        if (testImage == null)
        {
            Debug.LogWarning("ยังไม่ได้ใส่ Test Image");
            return;
        }

        Vector3[] keypoints = RunPoseDetection(testImage);

        if (testPreviewImage != null)
        {
            testPreviewImage.texture = testImage;
            testPreviewImage.gameObject.SetActive(true);
        }

        if (skeletonOverlayRenderer != null)
        {
            skeletonOverlayRenderer.Clear();
            if (keypoints != null)
            {
                skeletonOverlayRenderer.DrawSkeleton(keypoints);
            }
        }

        if (keypoints != null && poseAnalyzer != null)
        {
            Debug.Log("========== ทดสอบ PoseAnalyzer ==========");
            PoseAnalyzer.PoseAngles userAngles = poseAnalyzer.CalculateRightSideAngles(keypoints);

            if (userAngles.isValid)
            {
                Debug.Log($"✅ มุมศอก: {userAngles.elbowAngle:F1}°, มุมไหล่: {userAngles.shoulderAngle:F1}°, มุมเข่า: {userAngles.kneeAngle:F1}°");

                if (referencePose != null && poseComparer != null)
                {
                    Debug.Log($"========== ทดสอบ PoseComparer (Mode: {referencePose.currentMode}) ==========");
                    PoseAnalyzer.PoseAngles refAngles = referencePose.GetReferenceAngles();
                    PoseComparer.ComparisonResult result = poseComparer.Compare(userAngles, refAngles);

                    Debug.Log($"✅ คะแนนรวม (test): {result.overallAccuracy:F0}%");
                }
                else
                {
                    Debug.LogWarning("ยังไม่ได้ผูก ReferencePose หรือ PoseComparer สำหรับทดสอบ");
                }
            }
            else
            {
                Debug.LogWarning("⚠️ คำนวณมุมไม่สำเร็จ - บางจุดอาจ confidence ต่ำเกินไปในรูปนี้");
            }
            Debug.Log("==========================================");
        }
    }

    public Vector3[] RunPoseDetection(Texture2D inputImage)
    {
        if (worker == null)
        {
            Debug.LogError("MoveNetTester: Worker not initialized.");
            return null;
        }

        if (inputImage == null)
        {
            Debug.LogError("MoveNetTester: Input image is null.");
            return null;
        }

        Texture2D resizedImage = ResizeTexture(inputImage, INPUT_SIZE, INPUT_SIZE);

        Color32[] pixels = resizedImage.GetPixels32();
        int[] inputData = new int[INPUT_SIZE * INPUT_SIZE * 3];
        int index = 0;

        for (int y = 0; y < INPUT_SIZE; y++)
        {
            int flippedY = INPUT_SIZE - 1 - y;

            for (int x = 0; x < INPUT_SIZE; x++)
            {
                Color32 pixel = pixels[flippedY * INPUT_SIZE + x];
                inputData[index++] = pixel.r;
                inputData[index++] = pixel.g;
                inputData[index++] = pixel.b;
            }
        }

        TensorShape inputShape = new TensorShape(1, INPUT_SIZE, INPUT_SIZE, 3);
        Tensor<int> inputTensor = new Tensor<int>(inputShape, inputData);

        worker.Schedule(inputTensor);

        Tensor<float> outputTensor = worker.PeekOutput() as Tensor<float>;

        if (outputTensor == null)
        {
            Debug.LogError("MoveNet output is not a Tensor<float>.");
            inputTensor.Dispose();
            Destroy(resizedImage);
            return null;
        }

        Tensor<float> result = outputTensor.ReadbackAndClone();

        Vector3[] keypoints = new Vector3[KEYPOINT_COUNT];

        for (int i = 0; i < KEYPOINT_COUNT; i++)
        {
            float y = result[0, 0, i, 0];
            float x = result[0, 0, i, 1];
            float confidence = result[0, 0, i, 2];

            keypoints[i] = new Vector3(x, y, confidence);

            Debug.Log($"Keypoint {i}: X={x:F3}, Y={y:F3}, Confidence={confidence:F3}");
        }

        lastKeypoints = keypoints;

        result.Dispose();
        inputTensor.Dispose();
        Destroy(resizedImage);

        Debug.Log("MoveNet pose detection finished.");

        return keypoints;
    }

    public IEnumerator RunPoseDetectionAsync(Texture2D inputImage, System.Action<Vector3[]> onDone, int layersPerFrame = 1)
    {
        if (worker == null || inputImage == null)
        {
            Debug.LogError("MoveNetTester: Worker or input image is null.");
            onDone?.Invoke(null);
            yield break;
        }

        Texture2D resizedImage = ResizeTexture(inputImage, INPUT_SIZE, INPUT_SIZE);
        yield return null;

        Color32[] pixels = resizedImage.GetPixels32();
        Destroy(resizedImage);

        int[] inputData = new int[INPUT_SIZE * INPUT_SIZE * 3];
        int index = 0;
        for (int y = 0; y < INPUT_SIZE; y++)
        {
            int flippedY = INPUT_SIZE - 1 - y;
            for (int x = 0; x < INPUT_SIZE; x++)
            {
                Color32 pixel = pixels[flippedY * INPUT_SIZE + x];
                inputData[index++] = pixel.r;
                inputData[index++] = pixel.g;
                inputData[index++] = pixel.b;
            }
        }
        yield return null;

        Tensor<int> inputTensor = new Tensor<int>(new TensorShape(1, INPUT_SIZE, INPUT_SIZE, 3), inputData);

        IEnumerator schedule = worker.ScheduleIterable(inputTensor);
        int count = 0;
        while (schedule.MoveNext())
        {
            if (++count % layersPerFrame == 0)
                yield return null;
        }

        Tensor<float> outputTensor = worker.PeekOutput() as Tensor<float>;
        if (outputTensor == null)
        {
            Debug.LogError("MoveNet output is not a Tensor<float>.");
            inputTensor.Dispose();
            onDone?.Invoke(null);
            yield break;
        }

        outputTensor.ReadbackRequest();
        while (!outputTensor.IsReadbackRequestDone())
            yield return null;

        Tensor<float> result = outputTensor.ReadbackAndClone();

        Vector3[] keypoints = new Vector3[KEYPOINT_COUNT];
        for (int i = 0; i < KEYPOINT_COUNT; i++)
        {
            keypoints[i] = new Vector3(result[0, 0, i, 1], result[0, 0, i, 0], result[0, 0, i, 2]);
        }

        lastKeypoints = keypoints;
        result.Dispose();
        inputTensor.Dispose();

        Debug.Log("MoveNet pose detection (async) finished.");

        onDone?.Invoke(keypoints);
    }

    Texture2D ResizeTexture(Texture2D source, int width, int height)
    {
        RenderTexture renderTexture = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        RenderTexture previous = RenderTexture.active;

        Graphics.Blit(source, renderTexture);
        RenderTexture.active = renderTexture;

        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        result.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        result.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(renderTexture);

        return result;
    }

    void OnDestroy()
    {
        if (worker != null)
        {
            worker.Dispose();
            worker = null;
        }
    }
}