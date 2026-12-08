using UnityEditor;

public static class RefreshHelper
{
    public static string Go()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        return "Refreshed";
    }
}
