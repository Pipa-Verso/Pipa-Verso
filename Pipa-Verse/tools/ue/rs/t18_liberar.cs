public static class Script { public static string Run() { UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); return "liberado"; } }
