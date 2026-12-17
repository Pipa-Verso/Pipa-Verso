// 29/10/2026 (cenário T03): SÓ LEITURA — atributos dos vértices da calçada no trecho do antigo obj5 (x 57,5..70,5, z 72,9..74,2):
// remendo (vértices novos da t03e) x vizinhos: normal, tangente, uv, cor, altura — para achar por que o remendo aparece mais escuro.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) {
      if (!(mf.name == "Preenchimento_frestas" || mf.name == "Calcadas")) continue;
      var m = mf.sharedMesh; if (m == null) continue;
      sb.AppendLine($"== {mf.name} mesh={m.name} v={m.vertexCount} sub={m.subMeshCount} readable={m.isReadable} path={AssetDatabase.GetAssetPath(m)}");
      if (!m.isReadable) continue;
      var v = m.vertices; var n = m.normals; var t = m.tangents; var uv = m.uv; var M = mf.transform.localToWorldMatrix;
      for (int s = 0; s < m.subMeshCount; s++) {
        var idx = m.GetTriangles(s); var usados = new HashSet<int>(idx);
        var dentro = usados.Where(i => { var w = M.MultiplyPoint3x4(v[i]); return w.x > 57.5f && w.x < 70.5f && w.z > 72.9f && w.z < 74.2f; }).ToList();
        if (dentro.Count == 0) continue;
        var mat = mf.GetComponent<MeshRenderer>().sharedMaterials.ElementAtOrDefault(s);
        sb.AppendLine($" sub{s} mat={mat?.name} vértices no trecho={dentro.Count}");
        // agrupa por (normal arredondada, tangente w)
        var grupos = dentro.GroupBy(i => $"n=({n[i].x:F2},{n[i].y:F2},{n[i].z:F2}) tw={(t.Length > 0 ? t[i].w : 0):F0} t=({(t.Length > 0 ? t[i].x : 0):F2},{(t.Length > 0 ? t[i].z : 0):F2})");
        foreach (var g in grupos.OrderByDescending(g => g.Count()).Take(8)) {
          var ex = g.First(); var w = M.MultiplyPoint3x4(v[ex]);
          var xs = g.Select(i => M.MultiplyPoint3x4(v[i]).x); var zs = g.Select(i => M.MultiplyPoint3x4(v[i]).z);
          sb.AppendLine($"   {g.Key} n={g.Count()} x {xs.Min():F2}..{xs.Max():F2} z {zs.Min():F2}..{zs.Max():F2} ex w=({w.x:F2},{w.y:F3},{w.z:F2}) uv=({uv[ex].x:F3},{uv[ex].y:F3})");
        }
        // uv x mundo (escala): compara 2 vértices de cada grupo
      }
    }
    return sb.ToString();
  }
}
