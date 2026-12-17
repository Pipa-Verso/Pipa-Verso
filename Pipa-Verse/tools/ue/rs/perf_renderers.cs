// 04/11/2026: por que os objetos escapam do GPU Resident Drawer (desenho em lote) — conta renderers por motivo e shader
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  int mr=0, smr=0, outros=0, mpb=0, ativos=0, vis=0, lpProxy=0, multiMat=0, staticBatch=0, semSombra=0, motionVec=0;
  var porShader = new Dictionary<string,int[]>();   // [renderers, com MPB, srpCompat]
  var porMpbNome = new Dictionary<string,int>();
  foreach (var r in todos) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; ativos++;
    if (r.isVisible) vis++;
    if (r is MeshRenderer) mr++; else if (r is SkinnedMeshRenderer) smr++; else outros++;
    if (r.HasPropertyBlock()) { mpb++; var root = r.transform.root.name; porMpbNome[root] = porMpbNome.TryGetValue(root, out var c) ? c+1 : 1; }
    if (r.lightProbeUsage == UnityEngine.Rendering.LightProbeUsage.UseProxyVolume) lpProxy++;
    if (r.isPartOfStaticBatch) staticBatch++;
    if (r.motionVectorGenerationMode == MotionVectorGenerationMode.Object) motionVec++;
    if (r.sharedMaterials.Length > 1) multiMat++;
    foreach (var m in r.sharedMaterials) { if (m == null || m.shader == null) continue; var n = m.shader.name;
      if (!porShader.TryGetValue(n, out var a)) porShader[n] = a = new int[3]; a[0]++; if (r.HasPropertyBlock()) a[1]++; }
  }
  sb.AppendLine($"renderers ativos {ativos} (visíveis agora {vis}): MeshRenderer {mr}, Skinned {smr}, outros {outros}");
  sb.AppendLine($"com MaterialPropertyBlock {mpb} | static batch {staticBatch} | motion vector por objeto {motionVec} | vários materiais {multiMat} | light probe proxy {lpProxy}");
  sb.AppendLine("MPB por raiz: " + string.Join(", ", porMpbNome.OrderByDescending(k=>k.Value).Take(15).Select(k=>k.Key+"="+k.Value)));
  sb.AppendLine("shaders (submalhas | com MPB):");
  foreach (var k in porShader.OrderByDescending(k=>k.Value[0]).Take(30)) sb.AppendLine($"  {k.Value[0],6} | {k.Value[1],6} | {k.Key}");
  var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
  sb.AppendLine($"GRD modo {urp.gpuResidentDrawerMode} | SRP batcher {urp.useSRPBatcher} | far clip {Camera.main.farClipPlane} | layerCull {string.Join(",", Camera.main.layerCullDistances.Select((d,i)=>d>0?i+":"+d:null).Where(s=>s!=null))}");
  sb.AppendLine($"GRD ativo agora: {UnityEngine.Rendering.GPUResidentDrawer.IsInstanceOcclusionCullingEnabled()} ");
  return sb.ToString();
} }
