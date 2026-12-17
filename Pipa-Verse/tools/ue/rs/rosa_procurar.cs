// 20/10/2026: "texturas rosa chapado" (Eduardo): materiais da cena sem shader, com o shader de erro ou sem suporte, e materiais
// vazios (null) em renderers ligados. Lista por shader/objeto.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var ruins = new Dictionary<string, List<string>>(); int nulos = 0; var exNulo = new List<string>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    foreach (var m in r.sharedMaterials) {
      if (m == null) { nulos++; if (exNulo.Count < 8) exNulo.Add(r.name); continue; }
      var s = m.shader; string k = s == null ? "(sem shader)" : (s.name == "Hidden/InternalErrorShader" || !s.isSupported) ? s.name : null;
      if (k == null) continue; if (!ruins.TryGetValue(k, out var l)) ruins[k] = l = new List<string>(); if (l.Count < 6) l.Add(m.name + "@" + r.name); } }
  return $"materiais vazios: {nulos} ({string.Join(", ", exNulo)}) || shader ruim: " + string.Join(" ; ", ruins.Select(kv => kv.Key + ": " + string.Join(", ", kv.Value)));
} }
