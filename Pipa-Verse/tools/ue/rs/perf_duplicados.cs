// 04/11/2026: materiais e malhas repetidos (cópias de cada .glb): quantos distintos x quantos "iguais por conteúdo"
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var mats = new HashSet<Material>(); var meshes = new HashSet<Mesh>(); var usoPar = new Dictionary<(Mesh,Material),int>();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var mf = r.GetComponent<MeshFilter>(); var me = mf != null ? mf.sharedMesh : null; if (me != null) meshes.Add(me);
    foreach (var m in r.sharedMaterials) if (m != null) { mats.Add(m); if (me != null) usoPar[(me,m)] = usoPar.TryGetValue((me,m), out var c) ? c+1 : 1; } }
  string Assin(Material m) { var sb = new StringBuilder(m.shader.name); foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); sb.Append('|').Append(t != null ? t.GetInstanceID() : 0); }
    foreach (var p in new[]{"_BaseColor","baseColorFactor","_Color","emissiveFactor","_EmissionColor"}) if (m.HasProperty(p)) sb.Append('|').Append(m.GetColor(p).ToString("F3"));
    foreach (var p in new[]{"_Metallic","metallicFactor","_Smoothness","roughnessFactor","_Cutoff","alphaCutoff","_Surface"}) if (m.HasProperty(p)) sb.Append('|').Append(m.GetFloat(p).ToString("F3"));
    sb.Append('|').Append(string.Join(",", m.shaderKeywords.OrderBy(x=>x))).Append('|').Append(m.renderQueue); return sb.ToString(); }
  var assin = mats.GroupBy(Assin).ToList();
  string AssMesh(Mesh m) => m.vertexCount + "|" + m.subMeshCount + "|" + m.bounds.size.ToString("F3") + "|" + m.bounds.center.ToString("F3");
  var mGr = meshes.GroupBy(AssMesh).ToList();
  int pares = usoPar.Count, paresUnicos = usoPar.Keys.Select(k => AssMesh(k.Item1) + "#" + Assin(k.Item2)).Distinct().Count();
  var top = assin.OrderByDescending(g=>g.Count()).Take(8).Select(g => g.Count() + "x " + g.First().name);
  return $"materiais {mats.Count} -> {assin.Count} iguais por conteúdo; malhas {meshes.Count} -> {mGr.Count} iguais; pares malha×material {pares} -> {paresUnicos}\nmais repetidos: {string.Join("; ", top)}";
} }
