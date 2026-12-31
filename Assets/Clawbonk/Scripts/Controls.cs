using UnityEngine;
using UnityEngine.InputSystem;

public static class Controls
{
    static bool had;
    static float until;

    /// True on the frame a gamepad goes away.
    public static bool Unplugged()
    {
        bool here = Gamepad.current != null, gone = had && !here;
        had = here;
        return gone;
    }

    public static void Rumble(float low, float high, float seconds)
    {
        if (!Save.Vibration || Gamepad.current is not { } g) return;
        g.SetMotorSpeeds(low, high);
        until = Time.unscaledTime + seconds;
    }

    /// Each frame: a motor nobody stops goes on forever.
    public static void Calm(bool now = false)
    {
        if (until <= 0f || !now && Time.unscaledTime < until) return;
        until = 0f;
        Gamepad.current?.SetMotorSpeeds(0f, 0f);
    }

    static readonly Key[] holes = { Key.Z, Key.X, Key.C, Key.A, Key.S, Key.D, Key.Q, Key.W, Key.E }, pad = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };

    /// Keyboard rows as the board: QWE on top and ZXC below, or the number pad.
    public static int Hole
    {
        get
        {
            if (Keyboard.current is not { } k) return -1;
            for (int i = 0; i < 9; i++) if (k[holes[i]].wasPressedThisFrame || k[pad[i]].wasPressedThisFrame) return i;
            return -1;
        }
    }

    public static bool Strike => Mouse.current is { } m && m.leftButton.wasPressedThisFrame || Keyboard.current is { } k && k.spaceKey.wasPressedThisFrame
        || Gamepad.current is { } g && (g.buttonSouth.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame);

    public static Vector3 Stick
    {
        get
        {
            if (Gamepad.current is not { } g) return Vector3.zero;
            Vector2 s = g.leftStick.ReadValue();
            return s.sqrMagnitude > 0.02f ? new Vector3(s.x, 0f, s.y) : Vector3.zero;
        }
    }

    public static bool Pointed(Camera cam, out Vector3 at)
    {
        at = default;
        if (Mouse.current is not { } m || m.delta.ReadValue().sqrMagnitude <= 0.5f) return false;
        var ray = cam.ScreenPointToRay(m.position.ReadValue());
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) return false;
        at = ray.GetPoint(d);
        return true;
    }

    public static bool Pause => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame || Gamepad.current is { } g && g.startButton.wasPressedThisFrame;
    public static bool Back => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame || Gamepad.current is { } g && g.buttonEast.wasPressedThisFrame;
}
