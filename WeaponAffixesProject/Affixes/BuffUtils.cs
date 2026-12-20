using System;
using System.Collections.Generic;

namespace WeaponAffixesProject;

public static class BuffUtils
{
    private static readonly HashSet<string> PositiveBuffs = new(StringComparer.Ordinal)
    {
        "bufffoodstaminabonus", "buffdrugpainkillers", "buffdrugvitamins",
        "buffcoffee", "buffblackstrapcoffee", "buffyuccajuicesmoothie",
        "buffbeer", "buffburntsmoothierun", "buffoasissmoothierun",
        "bufffrostbitesmoothierun", "buffatomicsmoothierun", "buffmegacrush",
        "buffredtea", "buffdrunkgrandpasmoonshine", "buffdrunkgrandpasawesomesauce",
        "buffdrunkgrandpaslearningelixir", "buffpumpkincheesecake", "buffshamchowder",
        "buffchickennuggets", "buffchickenwings", "buffroadrunner",
        "buffdrugsteroids", "buffdrugrecog", "buffdrugfortbites",
        "buffdrugatomjunkies", "buffdrugcovertcats", "buffdrugeyekandy",
        "buffdrughackers", "buffdrughealthbar", "buffdrugjailbreakers",
        "buffdrugnerdtats", "buffdrugohshitzdrops", "buffdrugrockbusters",
        "buffdrugskullcrushers", "buffdrugsugarbutts",
    };

    private static readonly HashSet<string> NegativeBuffs = new(StringComparer.Ordinal)
    {
        "buffinjurybleeding", "buffinjuryabrasion", "buffinjuryabrasiontreated",
        "bufflegsprained", "bufflegbroken", "bufflegsplinted",
        "bufflegcast", "buffarmsprained", "buffarmbroken",
        "buffarmsplinted", "buffarmcast", "bufffatigued",
        "bufflaceration", "buffinjuryconcussion", "buffdysenterymain",
        "buffinfectionmain",
    };

    public static bool IsPositiveBuff(BuffValue buff) => PositiveBuffs.Contains(buff.BuffName);

    public static List<string> GetPositiveBuffs(EntityPlayer player) => GetActiveBuffs(player, PositiveBuffs);

    public static bool IsNegativeBuff(BuffValue buff) => NegativeBuffs.Contains(buff.BuffName);

    public static List<string> GetNegativeBuffs(EntityPlayer player) => GetActiveBuffs(player, NegativeBuffs);

    private static List<string> GetActiveBuffs(EntityPlayer player, HashSet<string> names)
    {
        var active = new List<string>();
        foreach (var buff in player.Buffs.ActiveBuffs)
            if (names.Contains(buff.BuffName))
                active.Add(buff.BuffName);
        return active;
    }
}
