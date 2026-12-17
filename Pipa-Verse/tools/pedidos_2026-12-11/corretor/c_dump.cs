// Pedido 11/12 item 9 (investigação): grava no arquivo ARG "x0,x1,z0,z1;arquivo" todos os triângulos (de qualquer renderizador baixo, < 3 m)
// que encostam na janela: malha | submalha | material | 9 coordenadas de mundo. Para desenhar a planta fora do Unity.
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var p = "@ARG@".Split(';'); var a = p[0].Split(',').Select(s => float.Parse(s, ci)).ToArray(); var sb = new System.Text.StringBuilder(); int n = 0;
  foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = mr.bounds; if (b.max.x < a[0] || b.min.x > a[1] || b.max.z < a[2] || b.min.z > a[3] || b.min.y > 1f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
    var m = mf.sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(q => W.MultiplyPoint3x4(q)).ToArray();
    for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); string mat = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : "?";
      for (int i = 0; i < t.Length; i += 3) { var P = new[]{ v[t[i]], v[t[i+1]], v[t[i+2]] }; if (P.Max(q => q.x) < a[0] || P.Min(q => q.x) > a[1] || P.Max(q => q.z) < a[2] || P.Min(q => q.z) > a[3] || P.Min(q => q.y) > 1f) continue;
        sb.Append(mr.name).Append('|').Append(s).Append('|').Append(mat); foreach (var q in P) sb.Append('|').Append(q.x.ToString("F4", ci)).Append(',').Append(q.y.ToString("F4", ci)).Append(',').Append(q.z.ToString("F4", ci)); sb.Append('\n'); n++; } } }
  System.IO.File.WriteAllText(p[1], sb.ToString()); return $"{n} triângulos em {p[1]}"; } }
