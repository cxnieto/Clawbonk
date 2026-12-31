using System;
using System.Collections.Generic;

namespace Bonk.Core
{
    public enum What { Pop, Bonk, Crack, Zap, Miss, Escape, Gold, Power, PowerEnd, Guard, BossUp, BossHit, BossShield, BossHeal, BossDown, BossDuck, Fake, Level, Drained, Over, Perfect, Good, Quake, Swap }

    public struct Note { public What what; public int hole, value; public Role role; }

    public enum Life { Empty, Rising, Up, Sinking, Bonked }

    public sealed class Hole
    {
        public Life life;
        public Role role;
        public Power power;
        /// 1 the boss, 2 one of its helpers, 3 a fake boss.
        public int part, hits;
        public float t, stay, due;
        public bool moved, scared;
        public bool Busy => life != Life.Empty;
        public bool Hittable => life is Life.Rising or Life.Up;
        /// 0 down, 1 all the way up.
        public float Height => life switch { Life.Rising => Math.Min(1f, t / Round.Rise), Life.Up => 1f, Life.Sinking => 1f - Math.Min(1f, t / Round.Sink), Life.Bonked => 1f - Math.Min(1f, Math.Max(0f, t - Round.Hold) / Round.Sink), _ => 0f };
    }

    /// One game of bonking, with no Unity in it. The screen only shows what happens here.
    public sealed class Round
    {
        public const int Slips = 5;
        public const float Rise = 0.14f, Sink = 0.18f, Hold = 0.16f, Reach = 0.95f;
        public static readonly float[] X = { -2.5f, 0f, 2.5f }, Z = { -2.2f, 0f, 2.2f };
        public static readonly int[] Worth = { 10, 30, 25, 0 };

        public readonly Plan plan;
        public readonly Mallet mallet;
        public readonly Hole[] holes = new Hole[9];
        public readonly List<Note> news = new List<Note>();
        public readonly int[] bonked = new int[4];
        public readonly float[] left = new float[6];

        public int score, streak, bestStreak, hits, landed, swings, batteries, most, level = 1, zaps, slips, powers, perfect, good, toughs, golds;
        public float clock, elapsed;
        /// Seconds the mallet takes to come down. On the beat it counts when it was sent, not when it lands.
        public float lag;
        public bool over, dead, forgiven;

        // the boss
        public int health, healthMax, guards, bossHole = -1, dents;
        public bool Boss => plan.boss >= 0;
        public bool BossOut => bossHole >= 0;
        float bossWait = 2.2f;

        readonly Dice dice;
        readonly Beat.Note[] chart;
        int nextNote;
        float wait = 0.4f, x, z;

        public Round(Plan plan, Mallet mallet)
        {
            this.plan = plan;
            this.mallet = mallet;
            dice = new Dice(plan.seed);
            for (int i = 0; i < 9; i++) holes[i] = new Hole();
            most = batteries = mallet == Mallet.Cell ? 4 : 3;
            clock = plan.seconds;
            if (plan.mode == Mode.Rhythm) { chart = Beat.Chart(plan.toy); clock = plan.seconds; }
            if (Boss) health = healthMax = Bosses.All[plan.boss].health;
        }

        public static (float x, float z) At(int hole) => (X[hole % 3], Z[hole / 3]);
        public int StepSize => mallet == Mallet.Wand ? 4 : 5;
        public int Times => Math.Min(4, 1 + streak / StepSize);
        public int Notes => chart?.Length ?? 0;
        public bool Has(Power p) => left[(int)p] > 0f;
        float Hard => plan.mode == Mode.Endless ? Math.Min(1f, elapsed / 150f) : plan.seconds <= 0f ? 0f : Math.Min(1f, elapsed / plan.seconds);
        float Mix(float a, float b) => a + (b - a) * Hard;
        void Tell(What w, int hole = -1, int value = 0, Role role = Role.Plain) => news.Add(new Note { what = w, hole = hole, value = value, role = role });

        /// Where the mallet hovers, for the shy ones.
        public void Hover(float x, float z) { this.x = x; this.z = z; }

        public void Tick(float dt)
        {
            if (over) return;
            elapsed += dt;
            if (plan.seconds > 0f && !(plan.mode == Mode.Campaign && Boss && health <= 0))
            {
                clock -= dt;
                if (clock <= 0f) { clock = 0f; End(false); return; }
            }
            for (int p = 1; p < 6; p++) if (left[p] > 0f && (left[p] -= dt) <= 0f) { left[p] = 0f; Tell(What.PowerEnd, -1, p); }
            float slow = Has(Power.Freeze) ? 0.35f : 1f;
            for (int i = 0; i < 9; i++) Grow(i, dt * slow);
            if (plan.mode == Mode.Rhythm) { Dance(); return; }
            if (plan.mode == Mode.Endless && elapsed > level * 20f) { level++; Tell(What.Level, -1, level); }
            if (Boss) TickBoss(dt * slow);
            wait -= dt * slow;
            if (wait > 0f) return;
            float every = plan.mode == Mode.Endless ? Math.Max(0.3f, 1f - level * 0.075f) : Mix(plan.every, plan.everyLast);
            wait = every * dice.In(0.8f, 1.2f) * (Boss ? 1.7f : 1f);
            Spawn();
        }

        float Stay => (plan.mode == Mode.Endless ? Math.Max(0.6f, 1.45f - level * 0.085f) : Mix(plan.stay, plan.stayLast)) * (mallet == Mallet.Ice ? 1.18f : 1f);

        Role Roll()
        {
            float r = dice.Value, gold = plan.gold * (mallet == Mallet.Magnet ? 2f : 1f), tough = plan.tough, bad = plan.bad;
            if (plan.mode == Mode.Endless) { tough = Math.Min(0.18f, 0.03f * level); bad = Math.Min(0.24f, 0.05f + 0.02f * level); }
            return r < gold ? Role.Gold : r < gold + tough ? Role.Tough : r < gold + tough + bad ? Role.Bad : Role.Plain;
        }

        int Free()
        {
            int n = 0;
            foreach (var h in holes) if (!h.Busy) n++;
            if (n == 0) return -1;
            int pick = dice.Next(n);
            for (int i = 0; i < 9; i++) if (!holes[i].Busy && pick-- == 0) return i;
            return -1;
        }

        int Count() { int n = 0; foreach (var h in holes) if (h.Busy && h.part == 0) n++; return n; }

        void Spawn()
        {
            int limit = plan.mode == Mode.Endless ? Math.Min(5, 2 + level / 3) : plan.most;
            if (Boss) limit = 2;
            if (Count() >= limit) return;
            int at = Free();
            if (at < 0) return;
            if (dice.Value < plan.power * (mallet == Mallet.Drumstick ? 2f : 1f)) { Show(at, Role.Plain, Stay * 1.2f).power = (Power)(1 + dice.Next(5)); return; }
            var role = Roll();
            // a bad one never comes up on top of the last thing you can hit
            Show(at, role, Stay * (role == Role.Bad ? 1.3f : role == Role.Plain && plan.trait == Trait.Quick ? 0.78f : 1f));
            if (role == Role.Plain && plan.trait == Trait.Pairs && Count() < limit + 1) { int two = Free(); if (two >= 0 && dice.Value < 0.45f) Show(two, Role.Plain, Stay); }
        }

        Hole Show(int i, Role role, float stay, int part = 0, int hits = 0)
        {
            var h = holes[i];
            (h.life, h.role, h.power, h.part, h.t, h.stay, h.due, h.moved, h.scared) = (Life.Rising, role, Power.None, part, 0f, stay, 0f, false, false);
            h.hits = hits > 0 ? hits : role == Role.Tough ? 2 : 1;
            Tell(What.Pop, i, part, role);
            return h;
        }

        void Grow(int i, float dt)
        {
            var h = holes[i];
            if (!h.Busy) return;
            h.t += dt;
            switch (h.life)
            {
                case Life.Rising: if (h.t >= Rise) { h.life = Life.Up; h.t = 0f; } break;
                case Life.Up:
                    if (h.part == 0 && h.role == Role.Plain && h.power == Power.None && !h.moved)
                    {
                        if (plan.trait == Trait.Hop && h.t > h.stay * 0.5f) { Move(i, true); return; }
                        if (plan.trait == Trait.Shy && h.t > 0.25f && Near(i) < 1.1f) { h.scared = true; Move(i, false); return; }
                    }
                    if (h.t >= h.stay) { h.life = Life.Sinking; h.t = 0f; }
                    break;
                case Life.Sinking:
                    if (h.t < Sink) break;
                    h.life = Life.Empty;
                    Gone(i);
                    break;
                case Life.Bonked: if (h.t >= Hold + Sink) h.life = Life.Empty; break;
            }
        }

        float Near(int i) { var (hx, hz) = At(i); return (float)Math.Sqrt((hx - x) * (hx - x) + (hz - z) * (hz - z)); }

        /// Goes down here and comes up in another hole, once.
        void Move(int i, bool next)
        {
            var h = holes[i];
            h.moved = true;
            int to = -1, n = 0;
            for (int j = 0; j < 9; j++)
            {
                if (holes[j].Busy || j == i) continue;
                int far = Math.Abs(j % 3 - i % 3) + Math.Abs(j / 3 - i / 3);
                if (next && far != 1) continue;
                if (dice.Next(++n) == 0) to = j;
            }
            if (to < 0) return;
            h.life = Life.Bonked;
            h.t = Hold;
            var o = Show(to, Role.Plain, h.stay * (next ? 0.6f : 0.9f));
            o.moved = true;
            Tell(What.Swap, to, i);
        }

        void Gone(int i)
        {
            var h = holes[i];
            if (h.part == 2)
            {
                if (Bosses.All[plan.boss].eggs > 0) { if (health < healthMax && health > 0) { health++; Tell(What.BossHeal, i); } }
                else guards = Math.Max(0, guards - 1);
                return;
            }
            if (h.part != 0 || h.power != Power.None || h.role == Role.Bad) return;
            if (plan.trait == Trait.Tunnel && h.role == Role.Plain && !h.moved && dice.Value < 0.6f)
            {
                int to = Free();
                if (to >= 0) { Show(to, Role.Plain, Stay * 0.9f).moved = true; Tell(What.Swap, to, i); return; }
            }
            Tell(What.Escape, i, 0, h.role);
            Break();
            if (plan.mode != Mode.Endless) return;
            // nobody watches the clock here, so the ones that get away count
            if (++slips < Slips) return;
            slips = 0;
            batteries--;
            Tell(What.Zap, -1, batteries);
            if (batteries > 0) return;
            Tell(What.Drained);
            End(true);
        }

        void Break()
        {
            if (streak > 0 && mallet == Mallet.Chicken && !forgiven) { forgiven = true; return; }
            forgiven = false;
            streak = 0;
        }

        // ---- the mallet ---------------------------------------------------------------------------------

        /// Hits what is under the point. Gives back the hole, or -1.
        public int Strike(float sx, float sz)
        {
            if (over) return -1;
            swings++;
            float reach = Reach * (mallet == Mallet.Pan ? 1.25f : 1f) * (Has(Power.Wide) ? 1.9f : 1f), best = reach;
            int at = -1;
            for (int i = 0; i < 9; i++)
            {
                if (!holes[i].Hittable) continue;
                var (hx, hz) = At(i);
                float d = (float)Math.Sqrt((hx - sx) * (hx - sx) + (hz - sz) * (hz - sz));
                if (holes[i].part == 1) d -= 0.35f;
                if (d < best) { best = d; at = i; }
            }
            if (at < 0) { Tell(What.Miss); if (!Boss || !BossOut) Break(); return -1; }
            Hit(at);
            // the wide mallet also gets the good ones around, and leaves the bad ones alone
            if (Has(Power.Wide)) for (int i = 0; i < 9; i++)
            {
                var (hx, hz) = At(i);
                if (i != at && holes[i].Hittable && holes[i].part == 0 && holes[i].role != Role.Bad && Math.Sqrt((hx - sx) * (hx - sx) + (hz - sz) * (hz - sz)) < 2.6f) Hit(i);
            }
            return at;
        }

        void Hit(int i)
        {
            var h = holes[i];
            if (h.part == 1) { HitBoss(i); return; }
            if (h.part == 3) { Down(h); Tell(What.Fake, i); Break(); return; }
            if (h.power != Power.None) { Down(h); landed++; powers++; Use(h.power, i); return; }
            if (h.role == Role.Bad) { Down(h); Zap(i); return; }
            landed++;
            if (--h.hits > 0) { h.t = Math.Min(h.t, h.stay - 0.5f); Tell(What.Crack, i, 0, h.role); return; }
            Down(h);
            if (h.part == 2)
            {
                guards = Math.Max(0, guards - 1);
                Pay(i, 15, h.role);
                Tell(What.Guard, i, guards);
                return;
            }
            int worth = Worth[(int)h.role];
            if (plan.mode == Mode.Rhythm)
            {
                float off = Math.Abs(elapsed - lag - h.due);
                if (off <= Beat.Perfect) { perfect++; worth *= 2; Tell(What.Perfect, i); }
                else if (off <= Beat.Good) { good++; Tell(What.Good, i); }
                else { worth /= 2; }
            }
            Pay(i, worth, h.role);
            bonked[(int)h.role]++;
            if (h.role == Role.Tough) toughs++;
            if (h.role != Role.Gold) return;
            golds++;
            if (plan.mode is Mode.Campaign or Mode.Daily) clock += 2f;
            Tell(What.Gold, i);
        }

        void Pay(int i, int worth, Role role)
        {
            int got = worth * Times * (Has(Power.Double) ? 2 : 1);
            score += got;
            hits++;
            streak++;
            bestStreak = Math.Max(bestStreak, streak);
            Tell(What.Bonk, i, got, role);
        }

        static void Down(Hole h) { h.life = Life.Bonked; h.t = 0f; }

        void Zap(int i)
        {
            zaps++;
            batteries--;
            streak = 0;
            forgiven = false;
            wait = Math.Max(wait, 0.7f);
            Tell(What.Zap, i, batteries);
            if (batteries > 0) return;
            Tell(What.Drained);
            End(true);
        }

        void Use(Power p, int i)
        {
            Tell(What.Power, i, (int)p);
            switch (p)
            {
                case Power.Charge: if (batteries < most) batteries++; else score += 50; break;
                case Power.Quake:
                    Tell(What.Quake);
                    for (int j = 0; j < 9; j++) if (holes[j].Hittable && holes[j].part == 0 && holes[j].power == Power.None && holes[j].role != Role.Bad) { holes[j].hits = 1; Hit(j); }
                    if (BossOut && guards == 0) HitBoss(bossHole);
                    break;
                default: left[(int)p] = p == Power.Freeze ? 5f : 8f; break;
            }
        }

        void End(bool drained)
        {
            over = true;
            dead = drained || Boss && health > 0;
            foreach (var h in holes) if (h.Hittable) { h.life = Life.Sinking; h.t = 0f; }
            Tell(What.Over);
        }

        /// 0 to 3.
        public int Stars
        {
            get
            {
                if (dead) return 0;
                if (Boss) return clock > 45f ? 3 : clock > 28f ? 2 : 1;
                int n = 0;
                foreach (int g in plan.goals) if (score >= g) n++;
                return n;
            }
        }

        // ---- the boss -----------------------------------------------------------------------------------

        void TickBoss(float dt)
        {
            if (health <= 0) return;
            var kind = Bosses.All[plan.boss];
            if (BossOut)
            {
                if (holes[bossHole].life == Life.Empty || holes[bossHole].part != 1) { bossHole = -1; bossWait = kind.away * Anger; }
                return;
            }
            bossWait -= dt;
            if (bossWait > 0f) return;
            for (int i = 0; i < 9; i++) if (holes[i].part is 2 or 3 && holes[i].Hittable && kind.eggs == 0) { holes[i].life = Life.Sinking; holes[i].t = 0f; }
            int at = -1, n = 0;
            for (int j = 0; j < 9; j++) if (!holes[j].Busy && dice.Next(++n) == 0) at = j;
            if (at < 0) { bossWait = 0.2f; return; }
            bossHole = at;
            dents = 0;
            float stay = kind.stay * Anger;
            Show(at, Role.Plain, stay, 1, 999);
            Tell(What.BossUp, at);
            guards = 0;
            for (int g = 0; g < kind.guards; g++) { int j = Free(); if (j < 0) break; Show(j, Role.Tough, stay + 0.3f, 2, kind.guardHits); guards++; }
            for (int g = 0; g < kind.bombs; g++) { int j = Free(); if (j >= 0 && Count() < 5) Show(j, Role.Bad, stay * 0.9f); }
            for (int g = 0; g < kind.fakes; g++) { int j = Free(); if (j >= 0) Show(j, Role.Plain, stay, 3); }
        }

        /// It hurries when it is losing.
        float Anger => 0.72f + 0.28f * health / healthMax;

        void HitBoss(int i)
        {
            var kind = Bosses.All[plan.boss];
            landed++;
            if (guards > 0 && kind.eggs == 0) { Tell(What.BossShield, i, guards); return; }
            dents++;
            if (dents % kind.armor != 0) { Tell(What.Crack, i, 0, Role.Tough); return; }
            health--;
            Pay(i, 40, Role.Tough);
            Tell(What.BossHit, i, health);
            if (health <= 0)
            {
                Down(holes[i]);
                bossHole = -1;
                score += (int)clock * 10;
                Tell(What.BossDown, i);
                End(false);
                return;
            }
            // two good hits and it runs
            if (dents < kind.armor * 2) return;
            var h = holes[i];
            h.life = Life.Sinking;
            h.t = 0f;
            Tell(What.BossDuck, i);
            if (kind.eggs > 0) for (int g = 0; g < kind.eggs; g++) { int j = Free(); if (j >= 0) Show(j, Role.Plain, 2.6f, 2, 1); }
        }

        // ---- rhythm -------------------------------------------------------------------------------------

        void Dance()
        {
            while (nextNote < chart.Length && chart[nextNote].at - Beat.Lead <= elapsed)
            {
                var n = chart[nextNote++];
                if (holes[n.hole].Busy) continue;
                Show(n.hole, n.role, Beat.Lead - Rise + Beat.Good).due = n.at;
            }
        }
    }

    public struct Boss { public string name; public int health, guards, guardHits, eggs, bombs, fakes, armor; public float stay, away; }

    public static class Bosses
    {
        public static readonly Boss[] All =
        {
            new Boss { name = "King Pinch", health = 14, guards = 2, guardHits = 1, armor = 1, stay = 3.6f, away = 2.4f },
            new Boss { name = "Sir Clucksworth", health = 18, eggs = 2, armor = 1, stay = 1.4f, away = 1.9f },
            new Boss { name = "Professor Gloop", health = 14, guards = 3, guardHits = 1, armor = 1, stay = 4.2f, away = 2.2f },
            new Boss { name = "Captain Chomp", health = 20, bombs = 2, armor = 1, stay = 1.9f, away = 2f },
            new Boss { name = "Rexy", health = 14, armor = 3, stay = 3f, away = 1.8f },
            new Boss { name = "The Great Boo", health = 22, fakes = 2, bombs = 1, armor = 1, stay = 1.8f, away = 1.9f }
        };
    }
}
