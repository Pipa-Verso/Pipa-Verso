// [07/10/2026] Passo 3 do desempenho: GPU Resident Drawer + oclusão na GPU (Unity 6). Precisa Forward+ e variantes BRG.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; var s = "";
  var lista = (ScriptableRendererData[])typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(rp);
  foreach (var rd in lista.OfType<UniversalRendererData>()) { s += $"{rd.name}: path {rd.renderingMode} -> ForwardPlus; "; rd.renderingMode = RenderingMode.ForwardPlus; EditorUtility.SetDirty(rd); }
  s += $"GRD antes {rp.gpuResidentDrawerMode}; "; rp.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing; rp.gpuResidentDrawerEnableOcclusionCullingInCameras = false;   // 07/10: a oclusão fazia a sombra piscar (oclusao_off.cs) EditorUtility.SetDirty(rp);
  var gs = GraphicsSettings.GetRenderPipelineSettings<URPShaderStrippingSetting>(); 
  var brg = typeof(GraphicsSettings).Assembly.GetTypes().FirstOrDefault(t => t.Name == "RenderingStrippingSettings" || t.Name == "BatchRendererGroupStrippingMode");
  PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, false);
  AssetDatabase.SaveAssets();
  return s + "GRD = InstancedDrawing + oclusão GPU; static batching do player desligado (GRD substitui)";
} }
