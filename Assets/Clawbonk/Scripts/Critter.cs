using System;
using UnityEngine;

public class Critter : MonoBehaviour
{
    enum State { Hidden, Rising, Up, Sinking, Bonked }

    const float HiddenY = -1.2f, RiseTime = 0.14f, SinkTime = 0.18f;

    public Transform rig;
    public Transform[] looks;
    public Action<Critter> escaped;

    public CritterKind Kind { get; private set; }
    public bool Busy => state != State.Hidden;
    public bool Hittable => state is State.Rising or State.Up;

    State state;
    float timer, upTime, squash, wobble, phase;
    int hitsLeft;

    void Awake()
    {
        phase = UnityEngine.Random.value * 10f;
        Hide();
    }

    void Hide()
    {
        state = State.Hidden;
        rig.localPosition = new Vector3(0f, HiddenY, 0f);
        rig.gameObject.SetActive(false);
    }

    public void Show(CritterKind kind, float time)
    {
        Kind = kind;
        for (int i = 0; i < looks.Length; i++) looks[i].gameObject.SetActive(i == (int)kind);
        var shell = looks[(int)CritterKind.Hermit].Find("Body");
        if (shell) shell.gameObject.SetActive(true);
        hitsLeft = Rules.HitsNeeded(kind);
        upTime = time;
        timer = 0f;
        squash = wobble = 0f;
        rig.localScale = Vector3.one;
        rig.localRotation = Quaternion.identity;
        rig.gameObject.SetActive(true);
        state = State.Rising;
    }

    public bool Hit()
    {
        hitsLeft--;
        if (hitsLeft > 0)
        {
            wobble = 1f;
            upTime += 0.35f;
            var body = looks[(int)Kind].Find("Body");
            if (body) body.gameObject.SetActive(false);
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

    void Update()
    {
        if (state == State.Hidden) return;
        timer += Time.deltaTime;
        float y = 0f;
        switch (state)
        {
            case State.Rising:
                float k = Mathf.Clamp01(timer / RiseTime);
                y = Mathf.LerpUnclamped(HiddenY, 0f, 1f - (1f - k) * (1f - k) * (1f - 2.2f * k));
                if (k >= 1f)
                {
                    state = State.Up;
                    timer = 0f;
                }
                break;
            case State.Up:
                y = Mathf.Sin((Time.time + phase) * 9f) * 0.04f;
                if (timer >= upTime)
                {
                    state = State.Sinking;
                    timer = 0f;
                }
                break;
            case State.Sinking:
                y = Mathf.Lerp(0f, HiddenY, timer / SinkTime);
                if (timer >= SinkTime)
                {
                    Hide();
                    escaped?.Invoke(this);
                    return;
                }
                break;
            case State.Bonked:
                y = Mathf.Lerp(0f, HiddenY, Mathf.Clamp01((timer - 0.16f) / SinkTime));
                if (timer >= 0.16f + SinkTime)
                {
                    Hide();
                    return;
                }
                break;
        }

        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
        wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 3f);
        float s = 1f - squash * 0.55f;
        rig.localScale = new Vector3(1f + squash * 0.35f, s, 1f + squash * 0.35f);
        rig.localPosition = new Vector3(0f, y, 0f);
        rig.localRotation = Quaternion.Euler(0f, Mathf.Sin((Time.time + phase) * 2.3f) * 12f, Mathf.Sin(Time.time * 40f) * wobble * 14f);
    }
}
