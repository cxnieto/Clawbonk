using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PushButton : Button
{
    const float Travel = 10f;

    [System.NonSerialized] public Text label;
    public RectTransform Cap => cap;
    RectTransform cap;
    Image socket;
    Vector2 rest;
    float press;
    bool lit, held;

    public void Set(RectTransform capRect, Image socketImage)
    {
        cap = capRect;
        socket = socketImage;
        rest = cap.anchoredPosition;
        transition = Transition.None;
    }

    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public override void OnPointerDown(PointerEventData e)
    {
        base.OnPointerDown(e);
        held = true;
        press = 1f;
    }

    public override void OnPointerUp(PointerEventData e)
    {
        base.OnPointerUp(e);
        held = false;
    }

    public override void OnSubmit(BaseEventData e)
    {
        press = 1f;
        base.OnSubmit(e);
    }

    public override void OnSelect(BaseEventData e)
    {
        base.OnSelect(e);
        lit = true;
    }

    public override void OnDeselect(BaseEventData e)
    {
        base.OnDeselect(e);
        lit = false;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        lit = held = false;
        press = 0f;
    }

    void Update()
    {
        if (!cap) return;
        press = held ? 1f : Mathf.MoveTowards(press, 0f, Time.unscaledDeltaTime * 8f);
        cap.anchoredPosition = rest + Vector2.down * (press * Travel);
        socket.color = lit ? Color.white : Ui.Ink;
        transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, lit ? 1.03f : 1f, Time.unscaledDeltaTime * 0.4f);
    }
}
