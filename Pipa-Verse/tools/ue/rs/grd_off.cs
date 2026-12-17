// GPU Resident Drawer off (foto.sh: o cache do GRD no editor não vê mudança em objeto já registrado; fotos com ele desligado).
using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset; rp.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled; return "GRD " + rp.gpuResidentDrawerMode; } }
