using UnityEditor;

public static class RunStatsSync
{
    public static string Go()
    {
        string framePath = "Assets/AssetChuan/khungqua.png";
        AssetDatabase.ImportAsset(framePath, ImportAssetOptions.ForceUpdate);
        var ti = AssetImporter.GetAtPath(framePath) as TextureImporter;
        if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.SaveAndReimport();
        }
        return GameDataGenerator.SyncRarityMonstersAndCampaignSafe();
    }
}
