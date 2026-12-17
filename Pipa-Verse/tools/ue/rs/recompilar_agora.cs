// pede compilação (só fora do Play)
using UnityEditor; public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "RECUSADO: em Play"; AssetDatabase.Refresh(); return "ok"; } }
