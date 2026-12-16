using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Mallet : MonoBehaviour
{
    const float Rest = -74f;

    public Transform pivot, aim;
    public Rect field = new(-3.6f, -3.1f, 7.2f, 6.2f);
    public Action<Vector3> impact;

    public bool Active { get; set; }

    static readonly Key[] HoleKeys = { Key.Z, Key.X, Key.C, Key.A, Key.S, Key.D, Key.Q, Key.W, Key.E };

    Vector3[] holes;
    Vector3 target, cursor;
    float swing = -1f, squash;
    bool impactSent;
    Camera cam;

    public void SetHoles(Vector3[] positions) => holes = positions;

    void Start()
    {
        cam = Camera.main;
        target = cursor = Vector3.zero;
    }

    void Update()
    {
        if (Active) ReadInput();
        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-Time.deltaTime * 28f));

        float raised = Rest;
        if (swing >= 0f)
        {
            swing += Time.deltaTime;
            const float down = 0.07f, back = 0.16f;
            if (swing < down) raised = Mathf.Lerp(Rest, 8f, swing / down);
            else
            {
                if (!impactSent)
                {
                    impactSent = true;
                    squash = 1f;
                    impact?.Invoke(new Vector3(target.x, 0f, target.z));
                }
                raised = Mathf.Lerp(8f, Rest, (swing - down) / back);
                if (swing >= down + back) swing = -1f;
            }
        }
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 6f);
        pivot.localRotation = Quaternion.Euler(raised, 0f, 0f);
        pivot.localScale = new Vector3(1f + squash * 0.2f, 1f - squash * 0.3f, 1f);
        aim.position = new Vector3(target.x, aim.position.y, target.z);
        aim.localScale = Vector3.one * (1.5f - squash * 0.5f);
    }

    void ReadInput()
    {
        var mouse = Mouse.current;
        var pad = Gamepad.current;
        var keys = Keyboard.current;
        bool strike = false;

        if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0.5f)
        {
            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) cursor = ray.GetPoint(d);
        }
        if (pad != null)
        {
            Vector2 stick = pad.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.02f) cursor += new Vector3(stick.x, 0f, stick.y) * (Time.deltaTime * 9f);
            strike |= pad.buttonSouth.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;
        }
        if (keys != null && holes != null)
            for (int i = 0; i < HoleKeys.Length && i < holes.Length; i++)
                if (keys[HoleKeys[i]].wasPressedThisFrame)
                {
                    cursor = holes[i];
                    transform.position = new Vector3(cursor.x, 0f, cursor.z);
                    strike = true;
                }
        if (mouse != null) strike |= mouse.leftButton.wasPressedThisFrame;
        if (keys != null) strike |= keys.spaceKey.wasPressedThisFrame;

        cursor.x = Mathf.Clamp(cursor.x, field.xMin, field.xMax);
        cursor.z = Mathf.Clamp(cursor.z, field.yMin, field.yMax);
        target = new Vector3(cursor.x, 0f, cursor.z);

        if (strike && (swing < 0f || swing > 0.12f))
        {
            swing = 0f;
            impactSent = false;
            Sfx.Swish();
        }
    }
}
