using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Reflection;
public static class Script { public static string Run() {
  var a = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; if (a == null) return "sem URP";
  var s = a.name + " addMode=" + a.additionalLightsRenderingMode + " perObj=" + a.maxAdditionalLightsCount + " sombraAdd=" + a.supportsAdditionalLightShadows;
  var f = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
  foreach (var r in (ScriptableRendererData[])f.GetValue(a)) { var u = r as UniversalRendererData; if (u != null) s += " | " + u.name + " mode=" + u.renderingMode; }
  return s; } }
