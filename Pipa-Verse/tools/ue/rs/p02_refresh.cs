// P02: AssetDatabase.Refresh (as cenas de setor e a fonte foram acertadas no texto, fora do editor)
using UnityEditor; public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "ERRO: em Play"; AssetDatabase.Refresh(); return "refresh ok"; } }
