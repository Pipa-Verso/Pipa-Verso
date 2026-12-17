// 28/10/2026 (Eduardo: HUD achatado): o editor estava com Override Max Texture Size = 128 e ForceFastCompressor nas Build Settings,
// e todas as texturas carregavam com no máximo 128 px. Volta para sem limite (como o projeto foi feito).
using UnityEditor; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  string antes = $"{EditorUserBuildSettings.overrideMaxTextureSize}/{EditorUserBuildSettings.overrideTextureCompression}";
  EditorUserBuildSettings.overrideMaxTextureSize = 0; EditorUserBuildSettings.overrideTextureCompression = default;
  return $"antes {antes} -> agora {EditorUserBuildSettings.overrideMaxTextureSize}/{EditorUserBuildSettings.overrideTextureCompression}"; } }
