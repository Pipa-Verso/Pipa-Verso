using UnityEditor;
public static class Script { public static string Run() { AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); return "refresh"; } }
