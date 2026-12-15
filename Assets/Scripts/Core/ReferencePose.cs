using UnityEngine;

public class ReferencePose : MonoBehaviour
{
    public enum ShootingMode
    {
        SetPoint = 0,
        ShootingMotion = 1
    }

    [Header("Mode 1: Set Point (self-calibrated)")]
    public float setPointElbow = 65f;
    public float setPointShoulder = 2.5f;
    public float setPointKnee = 112f;
    public Sprite setPointExampleImage;

    [Header("Mode 2: Shooting Motion (research-based)")]
    public float shootingElbow = 90f;
    public float shootingShoulder = 100f;
    public float shootingKnee = 165f;
    public Sprite shootingExampleImage;

    [Header("Current Mode")]
    public ShootingMode currentMode = ShootingMode.SetPoint;

    public PoseAnalyzer.PoseAngles GetReferenceAngles()
    {
        PoseAnalyzer.PoseAngles angles = new PoseAnalyzer.PoseAngles();

        if (currentMode == ShootingMode.SetPoint)
        {
            angles.elbowAngle = setPointElbow;
            angles.shoulderAngle = setPointShoulder;
            angles.kneeAngle = setPointKnee;
        }
        else
        {
            angles.elbowAngle = shootingElbow;
            angles.shoulderAngle = shootingShoulder;
            angles.kneeAngle = shootingKnee;
        }

        angles.isValid = true;
        return angles;
    }

    public Sprite GetExampleImage()
    {
        return currentMode == ShootingMode.SetPoint ? setPointExampleImage : shootingExampleImage;
    }

    public void SetMode(int modeIndex)
    {
        currentMode = (ShootingMode)modeIndex;
        Debug.Log($"Reference mode set to: {currentMode}");
    }
}