using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public class CameraFrame : MonoBehaviour
{
    [Header("Window Settings")]
    [Tooltip("ความสูงแถบดำด้านบน (พิกเซล) - กันรอยบาก/กล้องหน้า")]
    public float topBarHeight = 150f;

    [Tooltip("ระยะขอบซ้าย-ขวาของช่องถ่าย (พิกเซล)")]
    public float sideMargin = 20f;

    [Tooltip("สัดส่วนช่องถ่าย กว้าง/สูง เช่น 0.75 = อัตราส่วน 3:4")]
    public float windowAspect = 0.75f;

    [Tooltip("ความสูงขั้นต่ำของแถบดำด้านล่าง (พิกเซล) - เผื่อพื้นที่ปุ่มถ่าย")]
    public float minBottomBarHeight = 220f;

    [Header("Corner & Grid Style")]
    public Color barColor = new Color(0f, 0f, 0f, 0.6f);
    public Color cornerColor = Color.white;
    public Color gridColor = new Color(1f, 1f, 1f, 0.35f);
    public float cornerThickness = 4f;
    public float cornerLength = 28f;
    public float gridThickness = 1.5f;

    private RectTransform rt;
    private Image topBar, bottomBar, leftBar, rightBar;
    private RectTransform cornersParent;
    private RectTransform gridParent;

    // ช่องถ่าย ในพิกัดแบบเดียวกับ ReadPixels (origin ซ้ายล่าง)
    private Rect currentWindowRect;

    // ช่องถ่าย ในพิกัด "จากมุมบนซ้าย" (ใช้คำนวณตำแหน่ง UI)
    private float winLeft, winTop, winW, winH;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        BuildUI();
    }

    void Start()
    {
        Recalculate();
    }

    void OnRectTransformDimensionsChange()
    {
        if (topBar != null)
        {
            Recalculate();
        }
    }

    void BuildUI()
    {
        topBar = CreateBar("TopBar");
        bottomBar = CreateBar("BottomBar");
        leftBar = CreateBar("LeftBar");
        rightBar = CreateBar("RightBar");

        cornersParent = CreateFullStretchChild("Corners");
        gridParent = CreateFullStretchChild("Grid");

        for (int i = 0; i < 8; i++)
        {
            CreateLine(cornersParent, "CornerLine" + i, cornerColor);
        }
        for (int i = 0; i < 4; i++)
        {
            CreateLine(gridParent, "GridLine" + i, gridColor);
        }
    }

    Image CreateBar(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(rt, false);
        Image img = go.GetComponent<Image>();
        img.color = barColor;
        img.raycastTarget = false;
        return img;
    }

    RectTransform CreateFullStretchChild(string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(rt, false);
        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return r;
    }

    void CreateLine(RectTransform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    public void Recalculate()
    {
        float screenW = Screen.width;
        float screenH = Screen.height;

        float windowWidth = screenW - sideMargin * 2f;
        float windowHeight = windowWidth / windowAspect;

        float availableHeight = screenH - topBarHeight - minBottomBarHeight;
        if (windowHeight > availableHeight)
        {
            windowHeight = availableHeight;
            windowWidth = windowHeight * windowAspect;
        }

        winLeft = (screenW - windowWidth) / 2f;
        winTop = topBarHeight;
        winW = windowWidth;
        winH = windowHeight;

        float bottomFromScreenBottom = screenH - (winTop + winH);
        currentWindowRect = new Rect(winLeft, bottomFromScreenBottom, winW, winH);

        PositionBars(screenW, screenH);
        PositionCorners();
        PositionGrid();
    }

    void PositionBars(float screenW, float screenH)
    {
        SetRectTopLeft(topBar.rectTransform, 0, 0, screenW, winTop);
        SetRectTopLeft(bottomBar.rectTransform, 0, winTop + winH, screenW, screenH - (winTop + winH));
        SetRectTopLeft(leftBar.rectTransform, 0, winTop, winLeft, winH);
        SetRectTopLeft(rightBar.rectTransform, winLeft + winW, winTop, screenW - (winLeft + winW), winH);
    }

    void PositionCorners()
    {
        float[] cornerX = { winLeft, winLeft + winW - cornerLength, winLeft, winLeft + winW - cornerLength };
        float[] cornerY_h = { winTop, winTop, winTop + winH - cornerThickness, winTop + winH - cornerThickness };
        float[] cornerX_v = { winLeft, winLeft + winW - cornerThickness, winLeft, winLeft + winW - cornerThickness };
        float[] cornerY_v = { winTop, winTop, winTop + winH - cornerLength, winTop + winH - cornerLength };

        for (int c = 0; c < 4; c++)
        {
            RectTransform hLine = cornersParent.GetChild(c * 2).GetComponent<RectTransform>();
            RectTransform vLine = cornersParent.GetChild(c * 2 + 1).GetComponent<RectTransform>();

            SetRectTopLeft(hLine, cornerX[c], cornerY_h[c], cornerLength, cornerThickness);
            SetRectTopLeft(vLine, cornerX_v[c], cornerY_v[c], cornerThickness, cornerLength);
        }
    }

    void PositionGrid()
    {
        float v1 = winLeft + winW / 3f;
        float v2 = winLeft + winW * 2f / 3f;
        float h1 = winTop + winH / 3f;
        float h2 = winTop + winH * 2f / 3f;

        RectTransform vLine1 = gridParent.GetChild(0).GetComponent<RectTransform>();
        RectTransform vLine2 = gridParent.GetChild(1).GetComponent<RectTransform>();
        RectTransform hLine1 = gridParent.GetChild(2).GetComponent<RectTransform>();
        RectTransform hLine2 = gridParent.GetChild(3).GetComponent<RectTransform>();

        SetRectTopLeft(vLine1, v1 - gridThickness / 2f, winTop, gridThickness, winH);
        SetRectTopLeft(vLine2, v2 - gridThickness / 2f, winTop, gridThickness, winH);
        SetRectTopLeft(hLine1, winLeft, h1 - gridThickness / 2f, winW, gridThickness);
        SetRectTopLeft(hLine2, winLeft, h2 - gridThickness / 2f, winW, gridThickness);
    }

    void SetRectTopLeft(RectTransform target, float x, float y, float width, float height)
    {
        target.anchorMin = new Vector2(0, 1);
        target.anchorMax = new Vector2(0, 1);
        target.pivot = new Vector2(0, 1);
        target.anchoredPosition = new Vector2(x, -y);
        target.sizeDelta = new Vector2(width, height);
    }

    // เรียกจาก PhotoCapture ก่อน ReadPixels เพื่อครอปเฉพาะช่องถ่าย
    public Rect GetCaptureRect()
    {
        return currentWindowRect;
    }

    // ซ่อน/โชว์ มุมกรอบ+กริด ตอนถ่ายภาพ (ไม่ให้ติดอยู่ในรูป)
    public void SetOverlayVisible(bool visible)
    {
        if (cornersParent != null) cornersParent.gameObject.SetActive(visible);
        if (gridParent != null) gridParent.gameObject.SetActive(visible);
    }

    // ปรับ RectTransform อื่น (เช่น PhotoPreview) ให้ตรงกับช่องถ่ายพอดี
    public void FitRectToWindow(RectTransform target)
    {
        if (target == null) return;
        SetRectTopLeft(target, winLeft, winTop, winW, winH);
    }
}