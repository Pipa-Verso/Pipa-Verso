// Pedido 11/12 item 6: por faixa de x (0,5 m) o z mínimo e máximo dos vértices da balaustrada (Guarda_corpos e Laje_Caixa_e_Floreiras) entre y 15,2 e 16,5 na borda da laje
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "Guarda_corpos" || r.name == "Laje_Caixa_e_Floreiras")) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) { sb.Append(r.name + " ilegível\n"); continue; } var W = r.transform.localToWorldMatrix; var f = new SortedDictionary<int, Vector2>();
    foreach (var p0 in mf.sharedMesh.vertices) { var p = W.MultiplyPoint3x4(p0); if (p.x < -92 || p.x > -55 || p.z < 368 || p.z > 372 || p.y < 15.2f || p.y > 16.6f) continue; int k = Mathf.FloorToInt(p.x * 2); if (!f.TryGetValue(k, out var a)) a = new Vector2(999, -999); f[k] = new Vector2(Mathf.Min(a.x, p.z), Mathf.Max(a.y, p.z)); }
    sb.Append(r.name + ": " + string.Join(" ", f.Select(kv => $"{kv.Key / 2f:F1}:{kv.Value.x:F2}-{kv.Value.y:F2}")) + "\n"); }
  return sb.ToString(); } }
