using UnityEngine;
using UnityEngine.UI;

public class Clock : MonoBehaviour
{
    public Image pie;
    public Text label;
    int shown;
    float pop;

    public void Set(float left)
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, left));
        pie.fillAmount = left / Rules.RoundLength;
        bool hurry = seconds <= 10;
        label.color = hurry ? Ui.CoralDark : Ui.Ink;
        if (seconds == shown) return;
        shown = seconds;
        label.text = seconds.ToString();
        if (!hurry || seconds == 0) return;
        pop = 1f;
        Sfx.Tick();
    }

    void Update()
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        transform.localScale = Vector3.one * (1f + pop * 0.1f);
    }
}
