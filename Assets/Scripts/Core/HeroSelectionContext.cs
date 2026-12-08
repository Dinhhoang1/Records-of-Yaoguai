/// <summary>
/// Holds the hero currently selected in heroscreen/formation so updatehero opens on that exact hero.
/// </summary>
public static class HeroSelectionContext
{
    public static string SelectedHeroInstanceId { get; set; }
    public static string SelectedHeroId { get; set; }

    public static void SelectOwnedHero(OwnedHeroData owned)
    {
        if (owned == null)
        {
            Clear();
            return;
        }
        SelectedHeroInstanceId = owned.instanceId;
        SelectedHeroId = owned.heroId;
    }

    public static void SelectHeroId(string heroId)
    {
        SelectedHeroInstanceId = string.Empty;
        SelectedHeroId = heroId;
    }

    public static void Clear()
    {
        SelectedHeroInstanceId = string.Empty;
        SelectedHeroId = string.Empty;
    }
}
