// Pedido 11/12 item 6: triângulos da T35_Base_Cerca e da Laje_Principal_Base na faixa x ARG0..ARG1 (mundo): por triângulo z mín/máx, y mín/máx, normal
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';').Select(s => float.Parse(s, ci)).ToArray(); var sb = new StringBuilder();
  foreach (var nome in new[]{ "T35_Base_Cerca", "Laje_Principal_Base", "Escada_Laje" }) { var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/" + nome); if (!g) { sb.Append(nome + " não achado\n"); continue; }
    var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var bb = g.GetComponent<Renderer>().bounds;
    sb.Append($"{nome} bounds min={bb.min:F2} max={bb.max:F2} v={v.Length} sub={m.subMeshCount}\n"); int n = 0;
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var p = new[]{ v[t[i]], v[t[i+1]], v[t[i+2]] };
      float cx = (p[0].x + p[1].x + p[2].x) / 3; if (cx < a[0] || cx > a[1]) continue; float cz = (p[0].z + p[1].z + p[2].z) / 3; if (cz < a[2] || cz > a[3]) continue; var nn = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
      if (n++ < (int)a[4]) sb.Append($"  s{s} x {p.Min(q => q.x):F2}..{p.Max(q => q.x):F2} z {p.Min(q => q.z):F2}..{p.Max(q => q.z):F2} y {p.Min(q => q.y):F2}..{p.Max(q => q.y):F2} n=({nn.x:F2},{nn.y:F2},{nn.z:F2})\n"); } }
    sb.Append($"  tris na faixa {n}\n"); }
  return sb.ToString(); } }
