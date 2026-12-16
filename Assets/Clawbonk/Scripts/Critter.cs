using System;
using UnityEngine;

public class Critter : MonoBehaviour
{
    enum State { Hidden, Rising, Up, Sinking, Bonked }

    const float HiddenY = -2.1f, RiseTime = 0.14f, SinkTime = 0.18f, BonkHold = 0.16f;

    public Transform rig, shell;
    public Transform[] looks;
    public Action<Critter> escaped;

    public CritterKind Kind { get; private set; }
    public bool Busy => state != State.Hidden;
    public bool Hittable => state is State.Rising or State.Up;

    State state;
    float timer, upTime, squash, wobble, phase, shellFlight;
    int hitsLeft;
    Vector3 shellHome;

    void Awake()
    {
        phase = UnityEngine.Random.value * 10f;
        shellHome = shell.localPosition;
        Hide();
    }

    void Hide()
    {
        state = State.Hidden;
        rig.gameObject.SetActive(false);
    }

    public void Show(CritterKind kind, float time)
    {
        Kind = kind;
        for (int i = 0; i < looks.Length; i++) looks[i].gameObject.SetActive(i == (int)kind);
        shell.gameObject.SetActive(true);
        shell.SetLocalPositionAndRotation(shellHome, Quaternion.identity);
        shell.localScale = Vector3.one;
        shellFlight = -1f;
        hitsLeft = Rules.HitsNeeded(kind);
        upTime = time;
        timer = squash = wobble = 0f;
        state = State.Rising;
        Pose(HiddenY, 0f);
        rig.gameObject.SetActive(true);
    }

    public bool Hit()
    {
        hitsLeft--;
        if (hitsLeft > 0)
        {
            wobble = 1f;
            upTime += 0.35f;
            shellFlight = 0f;
            return false;
        }
        state = State.Bonked;
        timer = 0f;
        squash = 1f;
        return true;
    }

    public void Clear()
    {
        if (state != State.Hidden) Hide();
    }

    public void Duck()
    {
        if (!Hittable) return;
        state = State.Sinking;
        timer = 0f;
    }

    void Update()
    {
        if (state == State.Hidden) return;
        timer += Time.deltaTime;
        float y = 0f, open = 1f;
        switch (state)
        {
            case State.Rising:
                float k = Mathf.Clamp01(timer / RiseTime);
                y = Mathf.LerpUnclamped(HiddenY, 0f, 1f - (1f - k) * (1f - k) * (1f - 2.2f * k));
                open = k;
                if (k >= 1f) Next(State.Up);
                break;
            case State.Up:
                y = Mathf.Sin((Time.time + phase) * 9f) * 0.04f;
                if (timer >= upTime) Next(State.Sinking);
                break;
            case State.Sinking:
                open = 1f - timer / SinkTime;
                y = Mathf.Lerp(HiddenY, 0f, open);
                if (open > 0f) break;
                Hide();
                escaped?.Invoke(this);
                return;
            case State.Bonked:
                open = 1f - Mathf.Clamp01((timer - BonkHold) / SinkTime);
                y = Mathf.Lerp(HiddenY, 0f, open);
                if (open > 0f) break;
                Hide();
                return;
        }
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
        wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 3f);
        Pose(y, open);
        FlyShell();
    }

    void Next(State next)
    {
        state = next;
        timer = 0f;
    }

    void Pose(float y, float open)
    {
        float width = Mathf.Lerp(0.62f, 1f, open) + squash * 0.35f;
        rig.localScale = new Vector3(width, 1f - squash * 0.55f, width);
        rig.localPosition = new Vector3(0f, y, 0f);
        rig.localRotation = Quaternion.Euler(0f, Mathf.Sin((Time.time + phase) * 2.3f) * 12f, Mathf.Sin(Time.time * 40f) * wobble * 14f);
    }

    void FlyShell()
    {
        if (shellFlight < 0f || !shell.gameObject.activeSelf) return;
        shellFlight += Time.deltaTime;
        float t = shellFlight / 0.45f;
        shell.localPosition = shellHome + new Vector3(1.6f * t, 5f * t - 3.5f * t * t, 0.8f * t);
        shell.localRotation = Quaternion.Euler(0f, 0f, -420f * t);
        shell.localScale = Vector3.one * Mathf.Clamp01(1.6f - 1.6f * t);
        if (t >= 1f) shell.gameObject.SetActive(false);
    }
}
