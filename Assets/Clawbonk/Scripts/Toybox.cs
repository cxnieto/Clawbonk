using UnityEngine;

/// The board of one toy, as it is laid out in its scene.
public class Toybox : MonoBehaviour
{
    [SerializeField] ToyCard card;
    [SerializeField] HoleView[] holes;
    [SerializeField] BulbRing bulbs;
    [SerializeField] Light sun;

    public static Toybox Here { get; private set; }
    public ToyCard Card => card;
    public HoleView[] Holes => holes;
    public BulbRing Bulbs => bulbs;

    void Awake()
    {
        Here = this;
        Light();
    }

    public void Light()
    {
        sun.color = card.sun;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (card.sky, card.equator, card.ground);
        if (Camera.main) Camera.main.backgroundColor = card.backdrop;
    }
}
