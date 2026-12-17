// o12d: SÓ LÊ — valores do asset URP na memória do editor (fora do Play) e o limite de mip
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Reflection;
public static class Script { public static string Run() { var u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  var fs = typeof(UniversalRenderPipelineAsset).GetField("m_SoftShadowQuality", BindingFlags.Instance | BindingFlags.NonPublic);
  return $"play={Application.isPlaying} atlas {u.additionalLightsShadowmapResolution} soft {fs.GetValue(u)} HDR {u.supportsHDR} GRD {u.gpuResidentDrawerMode} sol {u.mainLightShadowmapResolution} dist {u.shadowDistance} render {u.renderScale} mip {QualitySettings.globalTextureMipmapLimit} dirty {UnityEditor.EditorUtility.IsDirty(u)}"; } }
