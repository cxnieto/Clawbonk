using Bonk.Core;
using UnityEngine;

/// Shows what is in one hole.
public class HoleView : MonoBehaviour
{
    const float HiddenY = -2.1f;

    [SerializeField] Transform rig, shell, ring;
    [Tooltip("Plain, golden, helmet, bad, boss, helper, and the five power-ups")] [SerializeField] GameObject[] looks;
    [SerializeField] Renderer ringFace;

    int shown = -1;
    float squash, wobble, phase, flight = -1f, before = HiddenY, stretch, fear, lean;
    Vector3 shellHome;
    MaterialPropertyBlock tint;

    void Awake()
    {
        phase = Random.value * 10f;
        shellHome = shell.localPosition;
        tint = new MaterialPropertyBlock();
        Clear();
    }

    public void Clear()
    {
        shown = -1;
        rig.gameObject.SetActive(false);
        ring.gameObject.SetActive(false);
    }

    static int Look(Hole h) => h.power != Power.None ? 5 + (int)h.power : h.part switch { 1 or 3 => 4, 2 => 5, _ => (int)h.role };

    public Vector3 Top => transform.position + Vector3.up * (shown == 4 ? 2f : 0.9f);

    public void Bonked() { squash = 1f; wobble = 0.4f; }
    public void Wobble() => wobble = 1f;
    public void Shed() { wobble = 1f; if (shown == 2) flight = 0f; }

    public void Follow(Hole h, float now, Vector3 hammer)
    {
        if (!h.Busy) { if (shown >= 0) Clear(); return; }
        int look = Look(h);
        if (look != shown || h.life == Life.Rising && h.t < 0.02f)
        {
            for (int i = 0; i < looks.Length; i++) if (looks[i]) looks[i].SetActive(i == look);
            shown = look;
            shell.gameObject.SetActive(look == 2);
            shell.SetLocalPositionAndRotation(shellHome, Quaternion.identity);
            shell.localScale = Vector3.one;
            flight = -1f;
            squash = wobble = stretch = fear = lean = 0f;
            before = HiddenY;
            rig.gameObject.SetActive(true);
        }
        float open = h.Height, y = Mathf.Lerp(HiddenY, 0f, open);
        // it jumps out a little too far and settles
        if (h.life == Life.Rising) y = Mathf.LerpUnclamped(HiddenY, 0f, 1f - (1f - open) * (1f - open) * (1f - 2.2f * open));
        if (h.life == Life.Up) y += Mathf.Sin((Time.time + phase) * 9f) * 0.04f;
        // a power-up spins, and the fake boss is see-through in the only way plastic can be: smaller
        float yaw = h.power != Power.None ? Mathf.Sin(Time.time * 4f) * 40f : Mathf.Sin((Time.time + phase) * 2.3f) * 12f, size = h.part == 3 ? 0.86f : 1f;
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 5f);
        wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 3f);
        // long while it moves fast, flat when it stops, and it bounces back after a bonk
        float dt = Mathf.Max(0.001f, Time.deltaTime), bounce = squash * Mathf.Cos((1f - squash) * Mathf.PI * 1.5f);
        stretch = Mathf.Lerp(stretch, Mathf.Clamp((y - before) / dt * 0.02f, -0.22f, 0.3f), 1f - Mathf.Exp(-dt * 24f));
        before = y;
        // it sees the hammer coming: it leans away, shrinks and shivers
        var away = transform.position - hammer;
        away.y = 0f;
        float near = h.life == Life.Up && h.power == Power.None ? Mathf.Clamp01(1.4f - away.magnitude / 2f) : 0f;
        fear = Mathf.Lerp(fear, near, 1f - Mathf.Exp(-dt * 12f));
        lean = Mathf.Lerp(lean, Mathf.Clamp(-away.x, -1f, 1f) * near * 11f, 1f - Mathf.Exp(-dt * 12f));
        float width = (Mathf.Lerp(0.62f, 1f, open) + bounce * 0.35f - stretch * 0.45f + fear * 0.05f) * size;
        rig.localScale = new Vector3(width, (1f - bounce * 0.55f + stretch - fear * 0.09f) * size, width);
        rig.localPosition = new Vector3(0f, shown == 4 ? y * 1.5f : y, 0f);
        rig.localRotation = Quaternion.Euler(0f, yaw, Mathf.Sin(Time.time * 40f) * (wobble * 14f + fear * 1.6f) + lean);
        Fly();
        bool timed = h.due > 0f && h.Hittable;
        if (ring.gameObject.activeSelf != timed) ring.gameObject.SetActive(timed);
        if (!timed) return;
        float left = h.due - now;
        ring.localScale = Vector3.one * (2.5f + Mathf.Max(0f, left) * 4.4f);
        tint.SetColor("_BaseColor", Mathf.Abs(left) < Beat.Perfect ? Ui.Sun : Color.white);
        ringFace.SetPropertyBlock(tint);
    }

    void Fly()
    {
        if (flight < 0f) return;
        flight += Time.deltaTime;
        float t = flight / 0.45f;
        shell.localPosition = shellHome + new Vector3(1.6f * t, 5f * t - 3.5f * t * t, 0.8f * t);
        shell.localRotation = Quaternion.Euler(0f, 0f, -420f * t);
        shell.localScale = Vector3.one * Mathf.Clamp01(1.6f - 1.6f * t);
        if (t < 1f) return;
        shell.gameObject.SetActive(false);
        flight = -1f;
    }
}
