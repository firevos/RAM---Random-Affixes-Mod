namespace WeaponAffixesProject;

internal static class ChallengeEvents
{
    internal static void UsedItem(string name)
    {
        var item = ItemClass.GetItemClass(name);
        if (item != null)
            QuestEventManager.Current?.UsedItem(new ItemValue(item.Id));
    }

    internal static void UsedToken(string tokenName, int amount = 1)
    {
        for (int i = 0; i < amount; i++)
        {
            UsedItem(tokenName);
            UsedItem("affixModEntityDamagePerc7");
        }
    }
}
