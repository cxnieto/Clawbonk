using System;
using UnityEngine;

public class Hammer : MonoBehaviour
{
    const float Rest = -74f;

    [SerializeField] Transform pivot, aim;

    public Action<Vector3> Impact { get; set; }
    public bool Active { get; set; }
    public Vector3 Point => target;

    static readonly Rect field = new(-3.6f, -3.1f, 7.2f, 6.2f);
    Vector3 target, cursor;
    GameObject head;
    float swing = -1f, squash, wide = 1f;
    bool sent;
    Camera cam;

    void Awake() => cam = Camera.main;

    public void Wear(GameObject prefab)
    {
        if (head) Destroy(head);
        head = Instantiate(prefab, pivot);
        head.transform.localPosition = Vector3.zero;
        head.transform.localRotation = Quaternion.identity;
    }

    public void Wide(bool on) => wide = on ? 1.7f : 1f;

    void Update()
    {
        if (Active) Read();
        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-Time.deltaTime * 28f));
        float raised = Rest;
        if (swing >= 0f)
        {
            swing += Time.deltaTime;
            const float down = 0.07f, back = 0.16f;
            if (swing < down) raised = Mathf.Lerp(Rest, 8f, swing / down);
            else
            {
                if (!sent) { sent = true; squash = 1f; Impact?.Invoke(target); }
                raised = Mathf.Lerp(8f, Rest, (swing - down) / back);
                if (swing >= down + back) swing = -1f;
            }
        }
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);
        float size = Mathf.Lerp(pivot.localScale.z, wide, Time.deltaTime * 10f);
        pivot.localRotation = Quaternion.Euler(raised, 0f, 0f);
        pivot.localScale = new Vector3(size * (1f + squash * 0.2f), size * (1f - squash * 0.3f), size);
        aim.position = new Vector3(target.x, aim.position.y, target.z);
        aim.localScale = Vector3.one * (1.5f * wide - squash * 0.5f);
    }

    void Read()
    {
        if (Controls.Pointed(cam, out var at)) cursor = at;
        cursor += Controls.Stick * (Time.deltaTime * 9f);
        bool strike = Controls.Strike;
        int hole = Controls.Hole;
        if (hole >= 0)
        {
            var (x, z) = Bonk.Core.Round.At(hole);
            cursor = new Vector3(x, 0f, z);
            transform.position = cursor;
            strike = true;
        }
        cursor.x = Mathf.Clamp(cursor.x, field.xMin, field.xMax);
        cursor.z = Mathf.Clamp(cursor.z, field.yMin, field.yMax);
        target = new Vector3(cursor.x, 0f, cursor.z);
        if (strike) Swing();
    }

    public void Go(Vector3 at) { cursor = target = at; transform.position = at; Swing(); }

    void Swing()
    {
        if (swing is >= 0f and <= 0.12f) return;
        swing = 0f;
        sent = false;
        Sfx.Swish();
    }
}
