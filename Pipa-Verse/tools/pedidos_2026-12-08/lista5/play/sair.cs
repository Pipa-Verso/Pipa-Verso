using UnityEditor; public static class Script { public static string Run() { EditorApplication.delayCall += () => EditorApplication.Exit(0); return "saindo"; } }
