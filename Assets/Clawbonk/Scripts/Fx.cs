using UnityEngine;

public static class Fx
{
    static ParticleSystem sand, stars, sparkle, zap;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, string material)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = gravity;
        main.maxParticles = 300;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.25f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size01 = ps.sizeOverLifetime;
        size01.enabled = true;
        size01.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        ps.Play();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("FX/" + material);
        return ps;
    }

    static void Ensure()
    {
        if (sand) return;
        sand = Make("FX Sand", new Color(0.98f, 0.88f, 0.66f, 0.9f), new Color(0.9f, 0.76f, 0.52f, 0.7f), 0.5f, 3.2f, 0.6f, 0.6f, "M_Soft");
        stars = Make("FX Stars", new Color(1f, 0.92f, 0.35f), new Color(1f, 1f, 0.85f), 0.45f, 5f, 0.5f, 0.4f, "M_Star");
        sparkle = Make("FX Sparkle", new Color(1f, 0.85f, 0.2f), new Color(1f, 0.98f, 0.7f), 0.35f, 6f, 0.9f, -0.1f, "M_Star");
        zap = Make("FX Zap", new Color(0.55f, 0.95f, 1f), new Color(1f, 0.6f, 0.95f), 0.4f, 4f, 0.4f, 0f, "M_Soft");
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        ps.transform.position = at;
        ps.Emit(count);
    }

    public static void Sand(Vector3 at, int count = 14) { Ensure(); Emit(sand, at, count); }
    public static void Stars(Vector3 at) { Ensure(); Emit(stars, at, 10); }
    public static void Sparkle(Vector3 at) { Ensure(); Emit(sparkle, at, 30); }
    public static void Zap(Vector3 at) { Ensure(); Emit(zap, at, 24); }
}
