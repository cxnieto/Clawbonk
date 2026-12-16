using UnityEngine;
using UnityEngine.UI;

public class Drum : MonoBehaviour
{
    public Text now, old;
    float roll = 1f;

    public static void Show(Drum[] drums, int value, bool snap = false)
    {
        for (int i = drums.Length - 1; i >= 0; i--, value /= 10) drums[i].Set((value % 10).ToString(), snap);
    }

    void Set(string digit, bool snap)
    {
        if (now.text != digit)
        {
            old.text = now.text;
            now.text = digit;
            roll = 0f;
        }
        if (snap) roll = 1f;
        Place();
    }

    void Place()
    {
        float height = ((RectTransform)transform).sizeDelta.y, t = 1f - (1f - roll) * (1f - roll);
        now.rectTransform.anchoredPosition = new Vector2(0f, height * (1f - t) - 8f);
        old.rectTransform.anchoredPosition = new Vector2(0f, -height * t - 8f);
        old.enabled = roll < 1f;
    }

    void Update()
    {
        if (roll >= 1f) return;
        roll = Mathf.Min(1f, roll + Time.unscaledDeltaTime * 6f);
        Place();
    }
}
