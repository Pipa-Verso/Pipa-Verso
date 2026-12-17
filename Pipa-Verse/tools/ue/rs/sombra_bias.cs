using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor; using System.Reflection;
public static class Script { public static string Run() {
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  rp.shadowDepthBias = 1.0f; rp.shadowNormalBias = 0.8f; rp.cascade4Split = new Vector3(0.067f, 0.2f, 0.47f);
  var f = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", BindingFlags.NonPublic | BindingFlags.Instance); if (f != null) f.SetValue(rp, System.Enum.ToObject(f.FieldType, 3));
  EditorUtility.SetDirty(rp);
  foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { l.shadows = LightShadows.Soft; l.shadowBias = 1f; l.shadowNormalBias = 0.8f; var d = l.GetComponent<UniversalAdditionalLightData>(); if (d) d.usePipelineSettings = true; EditorUtility.SetDirty(l); }
  AssetDatabase.SaveAssets(); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  return $"bias {rp.shadowDepthBias}/{rp.shadowNormalBias} split {rp.cascade4Split} soft {(f != null ? f.GetValue(rp) : "?")}";
} }
