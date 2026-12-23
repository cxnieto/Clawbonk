using System;
using System.Collections.Generic;
using Bonk.Core;

/// Plays a round the way a person would: it needs time to see, time to move and sometimes misses.
public static class Player
{
    public static Round Play(Plan plan, Mallet mallet, float skill, int seed)
    {
        var r = new Round(plan, mallet);
        var d = new Dice(seed);
        float see = 0.42f - 0.2f * skill, move = 0.3f - 0.1f * skill, x = 0f, z = 0f, busy = 0f, age = 0f;
        var known = new Dictionary<int, float>();
        const float dt = 1f / 60f;
        for (int n = 0; n < 60 * 600 && !r.over; n++)
        {
            r.Hover(x, z);
            r.Tick(dt);
            age += dt;
            for (int i = 0; i < 9; i++) if (r.holes[i].Hittable) { if (!known.ContainsKey(i)) known[i] = age; } else known.Remove(i);
            r.news.Clear();
            busy -= dt;
            if (busy > 0f) continue;
            int best = -1;
            float want = 0f;
            foreach (var (i, since) in known)
            {
                var h = r.holes[i];
                if (age - since < see || h.role == Role.Bad && h.part == 0 && d.Value > 0.004f * (1.3f - skill)) continue;
                if (h.part == 3 && d.Value < 0.9f) continue;
                if (h.part == 1 && r.guards > 0 && Bosses.All[plan.boss].eggs == 0) continue;
                if (plan.mode == Mode.Rhythm && r.elapsed < h.due - 0.08f + 0.1f * (1f - skill) * d.Value) continue;
                var (hx, hz) = Round.At(i);
                float far = (float)Math.Sqrt((hx - x) * (hx - x) + (hz - z) * (hz - z)), v = (h.power != Power.None ? 40f : h.part == 1 ? 60f : h.part == 2 ? 50f : 10f + Round.Worth[(int)h.role]) / (1f + far * 0.3f);
                if (v > want) { want = v; best = i; }
            }
            if (best < 0) continue;
            var (tx, tz) = Round.At(best);
            float way = (float)Math.Sqrt((tx - x) * (tx - x) + (tz - z) * (tz - z));
            // a slip: it lands next to the hole
            float slip = d.Value < 0.09f * (1.1f - skill) ? 1.3f : 0f;
            (x, z) = (tx, tz);
            r.Hover(x, z);
            r.Strike(x + slip, z);
            busy = 0.13f + move * (0.4f + way * 0.16f);
        }
        return r;
    }
}
