using UnityEditor;
using UnityEngine;

public static class FixHeroPortraitsAndRuaYeu
{
    public static string Run()
    {
        var mappings = new (string heroId, string portraitPath)[]
        {
            ("hero_yeuho", "Assets/AssetChuan/yeu3-Photoroom.png"),
            ("hero_conhau", "Assets/AssetChuan/yeu1-Photoroom.png"),
            ("hero_hoyeu", "Assets/AssetChuan/yeu5-Photoroom.png"),
            ("hero_quancu", "Assets/AssetChuan/yeu7.png"),
            ("hero_ruayeu", "Assets/AssetChuan/yeu2.png"),
            ("hero_thantrung", "Assets/AssetChuan/yeu6.png"),
            ("hero_yeuke", "Assets/AssetChuan/yeu4.png"),
            ("hero_quanma", "Assets/AssetChuan/ma2.png"),
            ("hero_macay", "Assets/AssetChuan/quy1.png"),
            ("hero_mamecon", "Assets/AssetChuan/ma1.png"),
            ("hero_bachmuc", "Assets/AssetChuan/quy3.png"),
            ("hero_quydaxoa", "Assets/AssetChuan/quy4.png"),
            ("hero_quytannuong", "Assets/AssetChuan/quy2.png"),
        };

        int updated = 0;
        foreach (var (heroId, portraitPath) in mappings)
        {
            string heroPath = $"Assets/Resources/Data/Heroes/{heroId}.asset";
            var hero = AssetDatabase.LoadAssetAtPath<HeroDataSO>(heroPath);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(portraitPath);
            if (hero == null || sprite == null)
            {
                return $"ERR: missing hero or sprite for {heroId} ({portraitPath})";
            }

            bool changed = false;
            if (hero.portraitSprite != sprite)
            {
                hero.portraitSprite = sprite;
                changed = true;
            }
            if (heroId == "hero_ruayeu" && hero.heroName != "Rùa Yêu")
            {
                hero.heroName = "Rùa Yêu";
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(hero);
                updated++;
            }
        }

        var ruaHero = AssetDatabase.LoadAssetAtPath<HeroDataSO>("Assets/Resources/Data/Heroes/hero_ruayeu.asset");
        var fragRua = AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/Resources/Data/Items/frag_ruayeu.asset");
        if (ruaHero != null && fragRua != null)
        {
            fragRua.itemName = "Mảnh Rùa Yêu";
            fragRua.description = $"Mảnh hồn Rùa Yêu ({ruaHero.rarity}). Dùng {fragRua.requiredFragments} mảnh để ghép tướng hoặc tăng sao.";
            EditorUtility.SetDirty(fragRua);
            updated++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return $"OK: updated={updated}";
    }
}
