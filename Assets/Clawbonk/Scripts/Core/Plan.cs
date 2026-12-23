using System;

namespace Bonk.Core
{
    public enum Role { Plain, Gold, Tough, Bad }
    /// What the plain critter of each toy does that the others do not.
    public enum Trait { None, Tunnel, Pairs, Quick, Hop, Shy }
    public enum Power { None, Freeze, Double, Wide, Charge, Quake }
    public enum Mode { Campaign, Endless, Rhythm, Daily }
    public enum Mallet { Classic, Pan, Ice, Chicken, Drumstick, Magnet, Wand, Cell }

    /// Everything that is decided before the first critter comes up.
    [Serializable]
    public class Plan
    {
        public Mode mode;
        public int toy, step, seed;
        public Trait trait;
        public float seconds = 60f, every = 0.9f, everyLast = 0.4f, stay = 1.4f, stayLast = 0.7f, gold = 0.06f, tough = 0.1f, bad = 0.12f, power = 0.04f;
        public int most = 3, boss = -1;
        public int[] goals = { 0, 0, 0 };

        public const int Toys = 6, Rounds = 5, Total = Toys * Rounds;
        static float Lerp(float a, float b, float t) => a + (b - a) * Math.Min(1f, Math.Max(0f, t));

        public static Plan Campaign(int step)
        {
            int toy = step / Rounds, n = step % Rounds;
            float hard = step / (Total - 1f);
            return new Plan
            {
                mode = Mode.Campaign, toy = toy, step = step, seed = 400 + step, trait = (Trait)toy,
                seconds = n == 4 ? 75f : 45f,
                every = Lerp(1.05f, 0.72f, hard) - n * 0.03f, everyLast = Lerp(0.62f, 0.36f, hard) - n * 0.02f,
                stay = Lerp(1.6f, 1.15f, hard), stayLast = Lerp(1.05f, 0.68f, hard),
                gold = 0.06f, tough = n == 0 ? 0f : 0.08f + 0.03f * n, bad = step == 0 ? 0f : 0.07f + 0.025f * n + 0.05f * hard, power = step < 2 ? 0f : 0.05f,
                most = 2 + (n > 1 ? 1 : 0) + (toy > 2 ? 1 : 0), boss = n == 4 ? toy : -1
            };
        }

        /// Gets faster every twenty seconds and has no clock: it ends with the batteries.
        public static Plan Endless(int toy, int seed) => new Plan { mode = Mode.Endless, toy = toy, seed = seed, trait = (Trait)toy, seconds = 0f, power = 0.05f };

        public static Plan Daily(int day)
        {
            var d = new Dice(day);
            var p = new Plan
            {
                mode = Mode.Daily, toy = d.Next(Toys), seed = day, seconds = 60f, power = 0.05f + 0.05f * d.Next(2), trait = (Trait)d.Next(6),
                every = 0.9f, everyLast = 0.42f, stay = 1.35f, stayLast = 0.8f, gold = 0.05f + 0.03f * d.Next(3), tough = 0.05f + 0.06f * d.Next(4), bad = 0.08f + 0.04f * d.Next(4), most = 3 + d.Next(2)
            };
            return p;
        }

        public static Plan Rhythm(int toy) => new Plan { mode = Mode.Rhythm, toy = toy, seed = 90 + toy, seconds = Beat.Length(toy), trait = Trait.None };
    }

    public sealed class Dice
    {
        uint s;
        public Dice(int seed) { s = (uint)seed * 2654435769u + 1u; Raw(); Raw(); }
        uint Raw() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public int Next(int n) => (int)(Raw() % (uint)n);
        public float Value => (Raw() & 0xFFFFFF) / 16777216f;
        public float In(float a, float b) => a + (b - a) * Value;
    }

    /// The songs as the game needs them: when to come up so that the beat is the moment to hit.
    public static class Beat
    {
        public static readonly int[] Tempo = { 112, 116, 122, 126, 132, 138 };
        public const int Bars = 24;
        public const float Lead = 0.75f, Perfect = 0.09f, Good = 0.2f;
        public static float Step(int toy) => 60f / Tempo[toy];
        public static float Length(int toy) => Bars * 4 * Step(toy);

        public struct Note { public float at; public int hole; public Role role; }

        public static Note[] Chart(int toy)
        {
            var d = new Dice(700 + toy);
            var all = new System.Collections.Generic.List<Note>();
            int last = 4;
            for (int bar = 1; bar < Bars - 1; bar++)
                for (int half = 0; half < 8; half++)
                {
                    bool on = half % 2 == 0;
                    float chance = on ? (half % 4 == 0 ? 0.95f : 0.62f) : bar < 5 ? 0f : 0.1f + 0.045f * toy + (bar > 14 ? 0.12f : 0f);
                    if (d.Value > chance) continue;
                    // the next one is never far away when there is only half a beat to get there
                    int hole;
                    do hole = d.Next(9); while (hole == last || !on && Math.Abs(hole % 3 - last % 3) + Math.Abs(hole / 3 - last / 3) > 1);
                    all.Add(new Note { at = (bar * 4 + half * 0.5f) * Step(toy), hole = hole, role = d.Value < 0.07f ? Role.Gold : Role.Plain });
                    last = hole;
                }
            return all.ToArray();
        }
    }
}
