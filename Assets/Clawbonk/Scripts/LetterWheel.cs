using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class LetterWheel : Selectable, ISubmitHandler
{
    [System.NonSerialized] public Image frame;
    [System.NonSerialized] public Text label;
    int letter;

    public char Letter
    {
        get => (char)('A' + letter);
        set
        {
            letter = (value - 'A' + 26) % 26;
            label.text = Letter.ToString();
        }
    }

    public void Turn(int step)
    {
        Letter = (char)('A' + (letter + step + 26) % 26);
        Sfx.Tick();
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public override void OnMove(AxisEventData e)
    {
        if (e.moveDir == MoveDirection.Up) Turn(-1);
        else if (e.moveDir == MoveDirection.Down) Turn(1);
        else base.OnMove(e);
    }

    public void OnSubmit(BaseEventData e)
    {
        var next = FindSelectableOnRight();
        if (next) next.Select();
    }

    public override void OnSelect(BaseEventData e)
    {
        base.OnSelect(e);
        frame.color = Ui.Coral;
    }

    public override void OnDeselect(BaseEventData e)
    {
        base.OnDeselect(e);
        frame.color = Ui.Ink;
    }
}
