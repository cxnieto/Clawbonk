using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class Mallet : MonoBehaviour
{
    public Transform pivot;
    public Rect field = new(-3.6f, -3.1f, 7.2f, 6.2f);
    public Action<Vector3> impact;

    public bool Active { get; set; }

    static readonly Key[] HoleKeys = { Key.Z, Key.X, Key.C, Key.A, Key.S, Key.D, Key.Q, Key.W, Key.E };

    Vector3[] holes;
    Vector3 target, cursor;
    float swing = -1f;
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

        float raised = -42f;
        if (swing >= 0f)
        {
            swing += Time.deltaTime;
            const float down = 0.07f, back = 0.16f;
            if (swing < down) raised = Mathf.Lerp(-42f, 8f, swing / down);
            else
            {
                if (!impactSent)
                {
                    impactSent = true;
                    impact?.Invoke(new Vector3(target.x, 0f, target.z));
                }
                raised = Mathf.Lerp(8f, -42f, (swing - down) / back);
                if (swing >= down + back) swing = -1f;
            }
        }
        pivot.localRotation = Quaternion.Euler(raised, 0f, 0f);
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
