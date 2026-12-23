using Bonk.Core;
using UnityEngine;

/// Everything the game is made of.
[CreateAssetMenu(menuName = "Clawbonk/Catalog")]
public class Catalog : ScriptableObject
{
    public ToyCard[] toys;
    public MalletCard[] mallets;
    public AudioClip menuSong, bossSong;

    public Plan Round(int step)
    {
        var p = Plan.Campaign(step);
        p.goals = toys[p.toy].Goals(step % Plan.Rounds);
        return p;
    }

    public string RoundTitle(int step) => step % Plan.Rounds == 4 ? Bosses.All[step / Plan.Rounds].name : toys[step / Plan.Rounds].rounds[step % Plan.Rounds];
    public string PrizeName(int p) => p < 24 ? toys[p / 4].names[p % 4] : Bosses.All[p - 24].name;
    public string PrizeIcon(int p) => p < 24 ? toys[p / 4].models[p % 4] : BossIcons[p - 24];
    public static readonly string[] BossIcons = { "KingCrab", "Rooster", "Brain", "Shark", "TRex", "Phantom" };
}
