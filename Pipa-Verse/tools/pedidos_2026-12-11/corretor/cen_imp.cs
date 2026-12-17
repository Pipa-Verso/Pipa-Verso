public static class Script { public static string Run() { UnityEditor.AssetDatabase.ImportAsset("@ARG@", UnityEditor.ImportAssetOptions.ForceUpdate); return "importado @ARG@"; } }
