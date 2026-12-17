// 20/10/2026: quais shaders os materiais da cena usam (quantos materiais/renderers), e se suportam o desenho agrupado (DOTS/GRD)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var mats = new Dictionary<Shader, (HashSet<Material> m, int r)>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var m in r.sharedMaterials) { if (m == null || m.shader == null) continue;
    if (!mats.TryGetValue(m.shader, out var v)) v = (new HashSet<Material>(), 0); v.m.Add(m); v.r++; mats[m.shader] = v; }
  return string.Join(" | ", mats.OrderByDescending(k => k.Value.r).Take(14).Select(k => $"{k.Key.name}: {k.Value.m.Count} mat, {k.Value.r} rend ({AssetDatabase.GetAssetPath(k.Key).Replace("Packages/","P/")})"));
} }
