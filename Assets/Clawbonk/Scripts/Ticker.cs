using System;
using UnityEngine;

/// Gives a frame to things that are not components.
public class Ticker : MonoBehaviour
{
    public Action tick;
    void Update() => tick?.Invoke();
}
