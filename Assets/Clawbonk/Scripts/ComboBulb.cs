using UnityEngine;
using UnityEngine.UI;

public class ComboBulb : MonoBehaviour
{
    public Image glass;
    public Text label;
    bool lit;
    float pop;

    public void Set(bool on)
    {
        if (on && !lit) pop = 1f;
        lit = on;
        glass.color = on ? Ui.Sun : Ui.TealDark;
        label.color = on ? Ui.Ink : Ui.Grey;
    }

    void Update()
    {
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        transform.localScale = Vector3.one * (1f + pop * 0.2f);
    }
}
