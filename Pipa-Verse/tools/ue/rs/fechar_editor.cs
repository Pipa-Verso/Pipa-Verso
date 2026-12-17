using UnityEditor;
public static class Script { public static string Run() { AssetDatabase.SaveAssets(); EditorApplication.delayCall += () => EditorApplication.Exit(0); return "saindo"; } }
