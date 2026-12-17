using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  return $"overrideMaxTextureSize={EditorUserBuildSettings.overrideMaxTextureSize} overrideTextureCompression={EditorUserBuildSettings.overrideTextureCompression} alvo={EditorUserBuildSettings.activeBuildTarget} | quality mipLimit={QualitySettings.globalTextureMipmapLimit} nível={QualitySettings.GetQualityLevel()}:{QualitySettings.names[QualitySettings.GetQualityLevel()]} | perfil ativo={UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile()?.name}"; } }
