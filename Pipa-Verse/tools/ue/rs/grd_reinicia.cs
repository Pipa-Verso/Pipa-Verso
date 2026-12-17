// [07/10/2026] Reinicia o GPU Resident Drawer (desliga numa chamada, liga na seguinte): o cache do GRD no editor não vê troca de
// malha/desligamento de objeto já registrado; as fotos de conferência saíam com a cena velha. Não mexe no Play.
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  rp.gpuResidentDrawerMode = rp.gpuResidentDrawerMode == GPUResidentDrawerMode.Disabled ? GPUResidentDrawerMode.InstancedDrawing : GPUResidentDrawerMode.Disabled;
  EditorApplication.QueuePlayerLoopUpdate(); return "GRD " + rp.gpuResidentDrawerMode;
} }
