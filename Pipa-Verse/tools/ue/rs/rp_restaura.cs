using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; rp.mainLightShadowmapResolution = 4096; rp.shadowCascadeCount = 4; rp.shadowDistance = 150; rp.renderScale = 1f; EditorUtility.SetDirty(rp); AssetDatabase.SaveAssets();
  return $"sombra {rp.mainLightShadowmapResolution}/{rp.shadowCascadeCount}/{rp.shadowDistance} escala {rp.renderScale}; editor interactionMode {EditorPrefs.GetInt("InteractionMode", -1)}";
} }
