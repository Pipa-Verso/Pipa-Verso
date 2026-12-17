// o12d (Play, só para medir): religa o GPU Resident Drawer e o HDR (como o -grd-on/-hdr-on da build) para separar o efeito das sombras
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
public static class Script { public static string Run() { var u = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
  u.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing; u.supportsHDR = true; return "grd " + u.gpuResidentDrawerMode + " hdr " + u.supportsHDR; } }
