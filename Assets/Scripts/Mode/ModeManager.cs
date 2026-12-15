using UnityEngine;

public class ModeManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject modeSelectPanel;

    [Header("Main Screen UI (shown after mode selected)")]
    public GameObject[] mainUIObjects;

    [Header("Reference")]
    public ReferencePose referencePose;

    void Start()
    {
        ShowModeSelect();
    }

    public void SelectMode(int modeIndex)
    {
        if (referencePose != null)
        {
            referencePose.SetMode(modeIndex);
        }
        ShowMainUI();
    }

    public void ShowModeSelect()
    {
        if (modeSelectPanel != null)
        {
            modeSelectPanel.SetActive(true);
        }
        SetMainUIActive(false);
    }

    public void ShowMainUI()
    {
        if (modeSelectPanel != null)
        {
            modeSelectPanel.SetActive(false);
        }
        SetMainUIActive(true);
    }

    private void SetMainUIActive(bool active)
    {
        foreach (GameObject obj in mainUIObjects)
        {
            if (obj != null)
            {
                obj.SetActive(active);
            }
        }
    }
}