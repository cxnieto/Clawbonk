using UnityEngine;

[CreateAssetMenu(menuName = "Clawbonk/Toy")]
public class ToyCard : ScriptableObject
{
    [Tooltip("Scene with the board and what is around it")] public string scene;
    public string title;
    [TextArea] public string text;
    [Tooltip("Plain, golden, with a helmet and the one to leave alone")] public string[] names;
    [Tooltip("Model of each one, and its picture in Resources/Icons")] public string[] models;
    [Tooltip("Names of the four normal rounds")] public string[] rounds;
    [Tooltip("Points for one, two and three stars, round after round")] public int[] goals;
    public Color backdrop, sun, sky, equator, ground;
    public AudioClip song;

    public int[] Goals(int round) => new[] { goals[round * 3], goals[round * 3 + 1], goals[round * 3 + 2] };
}
