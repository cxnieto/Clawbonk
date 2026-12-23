using UnityEngine;

public class BulbRing : MonoBehaviour
{
    public enum Mode { Chase, Meter, Flash, Dark }

    public Renderer[] bulbs;
    public Material on, off;

    Mode mode = Mode.Chase;
    int lit;
    float flash;

    public int Count => bulbs.Length;
    public void Chase() => mode = Mode.Chase;

    public void Dark() => mode = Mode.Dark;

    public void Meter(int count)
    {
        mode = Mode.Meter;
        lit = count;
    }

    public void Flash() => flash = 0.5f;

    void Update()
    {
        flash -= Time.deltaTime;
        for (int i = 0; i < bulbs.Length; i++)
        {
            bool glow = flash > 0f ? Mathf.Repeat(flash, 0.16f) > 0.08f
                : mode == Mode.Chase ? (i + (int)(Time.time * 6f)) % 3 == 0
                : mode == Mode.Meter && i < lit;
            bulbs[i].sharedMaterial = glow ? on : off;
        }
    }
}
