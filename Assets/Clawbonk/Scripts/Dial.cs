using UnityEngine;
using UnityEngine.UI;

public class Dial : MonoBehaviour
{
    public Image pie;
    public Text label;
    int shown = -1;
    float pop;

    public void Set(float left, float of)
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, left));
        pie.fillAmount = left / of;
        bool hurry = seconds <= 10;
        label.color = hurry ? Ui.CoralDark : Ui.Ink;
        if (seconds == shown) return;
        shown = seconds;
        label.text = seconds.ToString();
        if (!hurry || seconds == 0) return;
        pop = 1f;
        Sfx.Tick();
    }

    /// In Endless it counts levels.
    public void Level(int level, float part)
    {
        pie.fillAmount = part;
        if (shown == level) return;
        shown = level;
        label.color = Ui.Ink;
        label.text = level.ToString();
        pop = 1f;
    }

    void Update()
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        transform.localScale = Vector3.one * (1f + pop * 0.1f);
    }
}
