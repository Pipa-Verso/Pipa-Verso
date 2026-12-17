// 05/11/2026 (agente J, CPU da Alta): quantos renderizadores ativos ficam FORA do GPU Resident Drawer e por quê, em números por motivo.
// Critérios do GRD (Unity 6 / URP 17): só MeshRenderer; shader com DOTS_INSTANCING_ON; sem MaterialPropertyBlock; sem light probe proxy;
// sem script de callback por objeto (OnWillRenderObject/OnRenderObject/OnBecameVisible...); sem DisallowGPUDrivenRendering; fora de static batch.
using UnityEngine; using UnityEngine.Rendering; using System.Text; using System.Linq; using System.Collections.Generic; using System.Reflection;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var todos = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var dotsCache = new Dictionary<Shader,bool>(); var cbCache = new Dictionary<System.Type,bool>();
  bool Dots(Shader s) { if (s == null) return false; if (!dotsCache.TryGetValue(s, out var ok)) dotsCache[s] = ok = s.keywordSpace.keywordNames.Contains("DOTS_INSTANCING_ON"); return ok; }
  string[] CB = { "OnWillRenderObject", "OnRenderObject", "OnBecameVisible", "OnBecameInvisible" };
  bool TemCb(System.Type t) { if (!cbCache.TryGetValue(t, out var ok)) cbCache[t] = ok = CB.Any(n => t.GetMethod(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null); return ok; }
  var mot = new Dictionary<string,int>(); var motVis = new Dictionary<string,int>(); var exShader = new Dictionary<string,int>(); var exMpbRaiz = new Dictionary<string,int>(); var exCbTipo = new Dictionary<string,int>();
  void Add(Dictionary<string,int> d, string k) { d[k] = d.TryGetValue(k, out var c) ? c + 1 : 1; }
  int ativos = 0, vis = 0, dentro = 0, dentroVis = 0, subDentroVis = 0, subForaVis = 0;
  var meshesDentroVis = new HashSet<int>();
  foreach (var r in todos) {
    if (!r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue; ativos++; bool v = r.isVisible; if (v) vis++;
    var m = new List<string>();
    if (r is SkinnedMeshRenderer) m.Add("SkinnedMesh");
    else if (!(r is MeshRenderer)) m.Add("outro tipo (" + r.GetType().Name + ")");
    else {
      if (r.HasPropertyBlock()) { m.Add("MaterialPropertyBlock"); Add(exMpbRaiz, r.transform.root.name); }
      foreach (var mt in r.sharedMaterials) if (mt != null && !Dots(mt.shader)) { m.Add("shader sem DOTS"); Add(exShader, mt.shader != null ? mt.shader.name : "null"); break; }
      if (r.sharedMaterials.Any(x => x == null)) m.Add("material nulo");
      if (r.lightProbeUsage == LightProbeUsage.UseProxyVolume) m.Add("light probe proxy");
      if (r.isPartOfStaticBatch) m.Add("static batch");
      foreach (var c0 in r.GetComponents<Component>()) if (c0 != null && c0.GetType().Name == "DisallowGPUDrivenRendering") { m.Add("DisallowGPUDrivenRendering"); break; }
      foreach (var c in r.GetComponents<MonoBehaviour>()) if (c != null && TemCb(c.GetType())) { m.Add("script com callback"); Add(exCbTipo, c.GetType().Name); break; }
      var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) m.Add("sem malha");
    }
    int subs = r.sharedMaterials.Length;
    if (m.Count == 0) { dentro++; if (v) { dentroVis++; subDentroVis += subs; var f = r.GetComponent<MeshFilter>(); meshesDentroVis.Add(f.sharedMesh.GetInstanceID()); } }
    else { if (v) subForaVis += subs; foreach (var k in m) { Add(mot, k); if (v) Add(motVis, k); } }
  }
  sb.AppendLine($"renderizadores ativos {ativos} (visíveis {vis}); dentro do GRD {dentro} (visíveis {dentroVis}, {subDentroVis} submalhas, {meshesDentroVis.Count} malhas distintas); fora: {ativos - dentro} (submalhas visíveis fora {subForaVis})");
  sb.AppendLine("motivo | total | visíveis");
  foreach (var k in mot.OrderByDescending(k => k.Value)) sb.AppendLine($"  {k.Key} | {k.Value} | {(motVis.TryGetValue(k.Key, out var c) ? c : 0)}");
  sb.AppendLine("shaders sem DOTS: " + string.Join("; ", exShader.OrderByDescending(k => k.Value).Take(15).Select(k => k.Key + "=" + k.Value)));
  sb.AppendLine("MPB por raiz: " + string.Join("; ", exMpbRaiz.OrderByDescending(k => k.Value).Take(12).Select(k => k.Key + "=" + k.Value)));
  sb.AppendLine("scripts com callback: " + string.Join("; ", exCbTipo.OrderByDescending(k => k.Value).Take(12).Select(k => k.Key + "=" + k.Value)));
  int lod = 0, lodFade = 0, lodAnim = 0; foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) { lod++; if (g.fadeMode != LODFadeMode.None) lodFade++; if (g.animateCrossFading) lodAnim++; }
  sb.AppendLine($"LODGroups {lod}, com crossfade {lodFade} (animado {lodAnim}) | lodBias {QualitySettings.lodBias} | play {Application.isPlaying}");
  var urp = GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
  sb.AppendLine($"GRD modo {urp.gpuResidentDrawerMode} | SRP batcher {urp.useSRPBatcher}");
  return sb.ToString();
} }
