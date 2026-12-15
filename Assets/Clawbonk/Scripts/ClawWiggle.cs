using UnityEngine;

public class ClawWiggle : MonoBehaviour
{
    public float speed = 7f, angle = 18f;
    Quaternion start;
    float phase;

    void Awake()
    {
        start = transform.localRotation;
        phase = Random.value * 6f;
    }

    void Update() => transform.localRotation = start * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed + phase) * angle);
}
