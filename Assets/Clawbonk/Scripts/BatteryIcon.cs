using UnityEngine;

public class BatteryIcon : MonoBehaviour
{
    public GameObject charge;
    float shake;

    public void Set(bool full)
    {
        if (charge.activeSelf && !full) shake = 1f;
        charge.SetActive(full);
    }

    void Update()
    {
        shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 1.6f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 55f) * shake * 12f);
        transform.localScale = Vector3.one * (1f + shake * 0.25f);
    }
}
