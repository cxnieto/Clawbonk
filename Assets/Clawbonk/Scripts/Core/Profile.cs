using System;
using System.Collections.Generic;
using System.Linq;

namespace Bonk.Core
{
    [Serializable]
    public class Profile
    {
        public int[] stars = new int[Plan.Total], best = new int[Plan.Total], bonked = new int[24], bosses = new int[6], endless = new int[6], rhythm = new int[6], rhythmStars = new int[6];
        public int tickets, mallets = 1, mallet, prizes, dailyDay, dailyBest, dailies, rounds, hits, swings, zaps, powers, bestStreak, level, perfect, earned, flawless;
        public List<int> feats = new List<int>();

        public int Stars => stars.Sum();
        public int Prizes { get { int n = 0; for (int i = 0; i < 30; i++) n += prizes >> i & 1; return n; } }
        public int MalletCount { get { int n = 0; for (int i = 0; i < 8; i++) n += mallets >> i & 1; return n; } }
        public bool Open(int step) => step == 0 || stars[step - 1] > 0 || stars[step] > 0;
        public bool ToyOpen(int toy) => Open(toy * Plan.Rounds);
        public bool Owns(int m) => (mallets >> m & 1) == 1;
        public bool HasPrize(int p) => (prizes >> p & 1) == 1;
        /// The critters can be bought once you have bonked one; the big ones are won.
        public bool CanWant(int p) => p < 24 && bonked[p] > 0;

        /// Puts the round in the book and gives back the tickets it paid.
        public int Book(Round r)
        {
            var p = r.plan;
            rounds++;
            hits += r.hits;
            swings += r.swings;
            zaps += r.zaps;
            powers += r.powers;
            perfect += r.perfect;
            bestStreak = Math.Max(bestStreak, r.bestStreak);
            for (int k = 0; k < 4; k++) bonked[p.toy * 4 + k] += r.bonked[k];
            int pay = r.score / 40;
            if (!r.dead && r.zaps == 0 && r.hits > 20) flawless++;
            switch (p.mode)
            {
                case Mode.Campaign:
                    int s = r.Stars;
                    pay += Math.Max(0, s - stars[p.step]) * 15;
                    if (r.Boss && s > 0) { bosses[p.toy]++; prizes |= 1 << 24 + p.toy; }
                    stars[p.step] = Math.Max(stars[p.step], s);
                    best[p.step] = Math.Max(best[p.step], r.score);
                    break;
                case Mode.Endless: endless[p.toy] = Math.Max(endless[p.toy], r.score); level = Math.Max(level, r.level); break;
                case Mode.Rhythm:
                    rhythm[p.toy] = Math.Max(rhythm[p.toy], r.score);
                    rhythmStars[p.toy] = Math.Max(rhythmStars[p.toy], RhythmStars(r));
                    break;
                case Mode.Daily:
                    if (dailyDay != p.seed) { dailyDay = p.seed; dailyBest = 0; dailies++; }
                    dailyBest = Math.Max(dailyBest, r.score);
                    break;
            }
            tickets += pay;
            earned += pay;
            return pay;
        }

        /// The share of notes hit in time: 50, 75 and 92 out of a hundred.
        public static int RhythmStars(Round r)
        {
            if (r.dead || r.Notes == 0) return 0;
            float k = (r.perfect + r.good) / (float)r.Notes;
            return k >= 0.92f ? 3 : k >= 0.75f ? 2 : k >= 0.5f ? 1 : 0;
        }

        public bool BuyMallet(int m) { if (Owns(m) || tickets < Shop.Mallets[m]) return false; tickets -= Shop.Mallets[m]; mallets |= 1 << m; mallet = m; return true; }
        public bool BuyPrize(int p) { if (HasPrize(p) || !CanWant(p) || tickets < Shop.Prize(p)) return false; tickets -= Shop.Prize(p); prizes |= 1 << p; return true; }
    }

    public static class Shop
    {
        public static readonly int[] Mallets = { 0, 120, 160, 200, 240, 300, 380, 450 };
        static readonly int[] byRole = { 25, 60, 45, 35 };
        public static int Prize(int p) => p >= 24 ? 0 : byRole[p % 4] + p / 4 * 10;
    }

    public sealed class Feat
    {
        public readonly string Name, Text;
        public readonly int Goal;
        public readonly Func<Profile, int> Now;
        public Feat(string name, string text, int goal, Func<Profile, int> now) { Name = name; Text = text; Goal = goal; Now = now; }
    }

    public static class Feats
    {
        static int Toy(Profile p, int t) { int n = 0; for (int i = 0; i < Plan.Rounds; i++) if (p.stars[t * Plan.Rounds + i] > 0) n++; return n; }

        public static readonly Feat[] All =
        {
            new Feat("First bonk", "Bonk a critter", 1, p => p.hits),
            new Feat("Beach day", "Finish the five rounds of the beach", 5, p => Toy(p, 0)),
            new Feat("Farmhand", "Finish the five rounds of the farm", 5, p => Toy(p, 1)),
            new Feat("Lift off", "Finish the five rounds of space", 5, p => Toy(p, 2)),
            new Feat("Sea legs", "Finish the five rounds of the pirates", 5, p => Toy(p, 3)),
            new Feat("Older than dirt", "Finish the five rounds of the dinosaurs", 5, p => Toy(p, 4)),
            new Feat("Not scared", "Finish the five rounds of the ghosts", 5, p => Toy(p, 5)),
            new Feat("Shiny", "Get 30 stars", 30, p => p.Stars),
            new Feat("Shinier", "Get 60 stars", 60, p => p.Stars),
            new Feat("All of them", "Get the 90 stars", 90, p => p.Stars),
            new Feat("Big game", "Beat the six big ones", 6, p => p.bosses.Count(b => b > 0)),
            new Feat("Rematch", "Beat big ones 15 times", 15, p => p.bosses.Sum()),
            new Feat("Warm hands", "Bonk 500 critters", 500, p => p.hits),
            new Feat("Bonk legend", "Bonk 5000 critters", 5000, p => p.hits),
            new Feat("In the zone", "Get a streak of 25", 25, p => p.bestStreak),
            new Feat("Cannot miss", "Get a streak of 60", 60, p => p.bestStreak),
            new Feat("Gold digger", "Bonk 50 golden ones", 50, p => Kind(p, 1)),
            new Feat("Nutcracker", "Bonk 100 with a helmet", 100, p => Kind(p, 2)),
            new Feat("Careful", "Finish 10 rounds without a zap", 10, p => p.flawless),
            new Feat("Shocking", "Get zapped 25 times", 25, p => p.zaps),
            new Feat("Powered up", "Use 40 power-ups", 40, p => p.powers),
            new Feat("Still here", "Reach level 6 in Endless", 6, p => p.level),
            new Feat("Never ending", "Reach level 10 in Endless", 10, p => p.level),
            new Feat("On the beat", "Get 100 perfect hits in Rhythm", 100, p => p.perfect),
            new Feat("Band leader", "Get three stars in the six songs", 6, p => p.rhythmStars.Count(s => s == 3)),
            new Feat("Every day", "Play the toy of the day 7 times", 7, p => p.dailies),
            new Feat("Toolbox", "Own the eight mallets", 8, p => p.MalletCount),
            new Feat("Window shopping", "Put 10 prizes on the shelf", 10, p => p.Prizes),
            new Feat("Full shelf", "Put the 30 prizes on the shelf", 30, p => p.Prizes),
            new Feat("Ticket king", "Win 2000 tickets", 2000, p => p.earned)
        };

        static int Kind(Profile p, int k) { int n = 0; for (int t = 0; t < 6; t++) n += p.bonked[t * 4 + k]; return n; }

        /// The ones that have just been earned.
        public static List<int> Check(Profile p)
        {
            var fresh = new List<int>();
            for (int i = 0; i < All.Length; i++) if (!p.feats.Contains(i) && All[i].Now(p) >= All[i].Goal) { p.feats.Add(i); fresh.Add(i); }
            return fresh;
        }
    }
}
