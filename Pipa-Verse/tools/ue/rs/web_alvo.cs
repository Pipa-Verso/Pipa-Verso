using UnityEditor; using UnityEngine;
public static class Script { public static string Run() {
 return "alvo=" + EditorUserBuildSettings.activeBuildTarget + " play=" + EditorApplication.isPlaying + " compilando=" + EditorApplication.isCompiling + " atualizando=" + EditorApplication.isUpdating
  + " perfil=" + (UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile()?.name ?? "nenhum")
  + " webglMem=" + PlayerSettings.WebGL.initialMemorySize + "/" + PlayerSettings.WebGL.maximumMemorySize
  + " compr=" + PlayerSettings.WebGL.compressionFormat + " dataCache=" + PlayerSettings.WebGL.dataCaching
  + " gfx=" + string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL))
  + " stripping=" + PlayerSettings.GetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL)
  + " cenas=" + EditorBuildSettings.scenes.Length;
}}
