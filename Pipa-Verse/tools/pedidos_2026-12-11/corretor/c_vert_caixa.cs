// ARG "caminho|x0;x1;z0;z1": triângulos da malha com algum vértice na área: contagem, faixa de y, caixa
using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { var p = "@ARG@".Split('|'); var a = p[1].Split(';').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray();
  var g = GameObject.Find(p[0]); var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(q => W.MultiplyPoint3x4(q)).ToArray();
  string r = $"{m.name} sub={m.subMeshCount} mats={string.Join(",", g.GetComponent<Renderer>().sharedMaterials.Select(x => x ? x.name : "-"))} | ";
  for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); int n = 0; var b = new Bounds(); bool f = false;
    for (int i = 0; i < t.Length; i += 3) { bool in_ = false; for (int k = 0; k < 3; k++) { var q = v[t[i + k]]; if (q.x >= a[0] && q.x <= a[1] && q.z >= a[2] && q.z <= a[3]) in_ = true; }
      if (!in_) continue; n++; for (int k = 0; k < 3; k++) { if (!f) { b = new Bounds(v[t[i + k]], Vector3.zero); f = true; } else b.Encapsulate(v[t[i + k]]); } }
    if (n > 0) r += $"sub{s} tris={n} {b.min:F2}->{b.max:F2}; "; }
  return r; } }
