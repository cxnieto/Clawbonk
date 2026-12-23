using UnityEngine;

[CreateAssetMenu(menuName = "Clawbonk/Mallet")]
public class MalletCard : ScriptableObject
{
    public string title, text;
    [Tooltip("Picture in Resources/Icons")] public string icon;
    public GameObject prefab;
}
