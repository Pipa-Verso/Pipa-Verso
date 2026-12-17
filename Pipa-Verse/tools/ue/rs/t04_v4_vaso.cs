using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new System.Text.StringBuilder(); var caixa = new Bounds(new Vector3(10.0f, 9.6f, 40.2f), new Vector3(3f, 2.4f, 2.4f));
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      if (!r.enabled || !r.bounds.Intersects(caixa) || r.bounds.size.magnitude <= 30f) continue;
      var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) { sb.AppendLine("sem malha legível: " + P(r.transform)); continue; }
      var M = r.transform.localToWorldMatrix; int n = 0; Vector3 mn = Vector3.one * 1e9f, mx = -mn; Vector3[] vs; try { vs = mf.sharedMesh.vertices; } catch { continue; }
      foreach (var v in vs) { var w = M.MultiplyPoint3x4(v); if (caixa.Contains(w)) { n++; mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } }
      if (n > 0) sb.AppendLine($"{P(r.transform)} {n} vértices na caixa {mn:F2}..{mx:F2} mats={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))} malha={mf.sharedMesh.name} v={vs.Length}");
    }
    return sb.ToString(); } }
