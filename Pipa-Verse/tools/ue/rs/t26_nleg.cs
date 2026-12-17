// 21/10/2026 T26: só leitura — renderers de calçada com malha não legível
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; int n = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || mf.sharedMesh.isReadable) continue;
    if (!r.sharedMaterials.Any(m => m && (m.name.ToLower().Contains("calc") || m.name.ToLower().Contains("passeio") || m.name.ToLower().Contains("concre") || m.name.ToLower().Contains("piso")))) continue;
    n++; if (n < 60) s += r.name + "[" + string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name)) + "]@" + r.bounds.center.ToString("F0") + " s" + r.bounds.size.ToString("F0") + " | "; }
  return n + " :: " + s; } }
