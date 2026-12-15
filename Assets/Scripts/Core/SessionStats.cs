using UnityEngine;
using System.Collections.Generic;
using System.Text;

public class SessionStats : MonoBehaviour
{
    [Tooltip("จำนวนรายการประวัติสูงสุดที่เก็บไว้")]
    public int maxHistoryCount = 5;

    private List<float> history = new List<float>();
    private float bestScore = 0f;

    public void AddScore(float score)
    {
        history.Add(score);
        if (history.Count > maxHistoryCount)
        {
            history.RemoveAt(0);
        }

        if (score > bestScore)
        {
            bestScore = score;
        }
    }

    public float GetBestScore()
    {
        return bestScore;
    }

    public string GetHistoryString()
    {
        if (history.Count == 0) return "";

        StringBuilder sb = new StringBuilder("History: ");
        for (int i = 0; i < history.Count; i++)
        {
            sb.Append($"{history[i]:F0}%");
            if (i < history.Count - 1) sb.Append(" • ");
        }
        return sb.ToString();
    }
}