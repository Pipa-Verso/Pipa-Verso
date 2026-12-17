// [07/10/2026] Item 7 (sombras piscando): a oclusão por GPU (ligada no passo 3 do desempenho) descarta projetores de sombra que a
// câmera não vê -> a sombra some e volta quando o objeto fica escondido. Desliga só a oclusão; o GPU Resident Drawer continua.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; rp.gpuResidentDrawerEnableOcclusionCullingInCameras = false; EditorUtility.SetDirty(rp); AssetDatabase.SaveAssets();
  return $"oclusão GPU {rp.gpuResidentDrawerEnableOcclusionCullingInCameras}, GRD {rp.gpuResidentDrawerMode}"; } }
