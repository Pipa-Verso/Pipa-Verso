// Pedido 11/12 item 9 (investigação das frestas): para cada ponto ARG "x,z;x,z": faces de cima (n.y > 0,8) de QUALQUER renderizador que CONTÊM o ponto
// (malha/material, y no ponto) e as faces de parede (|n.y| < 0,3) a < 15 cm (malha/material, normal, y).
using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var ci = System.Globalization.CultureInfo.InvariantCulture; string r = "";
  foreach (var s in "@ARG@".Split(';')) { var a = s.Split(','); var p = new Vector2(float.Parse(a[0], ci), float.Parse(a[1], ci)); r += $"## ({p.x:F2};{p.y:F2}): ";
    foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { var b = mr.bounds; if (p.x < b.min.x - 0.2f || p.x > b.max.x + 0.2f || p.y < b.min.z - 0.2f || p.y > b.max.z + 0.2f) continue; var mf = mr.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
      var m = mf.sharedMesh; var W = mr.transform.localToWorldMatrix; var v = m.vertices.Select(q => W.MultiplyPoint3x4(q)).ToArray(); int nt = 0, np = 0; string det = "";
      for (int sm = 0; sm < m.subMeshCount; sm++) { var t = m.GetTriangles(sm); string mat = sm < mr.sharedMaterials.Length && mr.sharedMaterials[sm] ? mr.sharedMaterials[sm].name : "?";
        for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]]; var n = Vector3.Cross(B - A, C - A); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
          var a2 = new Vector2(A.x, A.z); var b2 = new Vector2(B.x, B.z); var c2 = new Vector2(C.x, C.z);
          if (Mathf.Abs(n.y) > 0.8f) { float d1 = (p.x - b2.x) * (a2.y - b2.y) - (a2.x - b2.x) * (p.y - b2.y), d2 = (p.x - c2.x) * (b2.y - c2.y) - (b2.x - c2.x) * (p.y - c2.y), d3 = (p.x - a2.x) * (c2.y - a2.y) - (c2.x - a2.x) * (p.y - a2.y);
            if (!((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0))) { nt++; if (nt <= 3) det += $"[TOPO {mat} y{(A.y + B.y + C.y) / 3:F3} n.y{n.y:F2}] "; } }
          else if (Mathf.Abs(n.y) < 0.3f) { float dd = Mathf.Min(Seg(p, a2, b2), Seg(p, b2, c2), Seg(p, c2, a2)); if (dd < 0.15f) { np++; if (np <= 3) det += $"[PAREDE {mat} n({n.x:F2},{n.z:F2}) y{Mathf.Min(A.y, B.y, C.y):F2}-{Mathf.Max(A.y, B.y, C.y):F2} d{dd:F2}] "; } } } }
      if (nt + np > 0) r += $"{(mr.transform.parent ? mr.transform.parent.name + "/" : "")}{mr.name}{(UnityEditor.AssetDatabase.GetAssetPath(m).Contains("t18") ? "(t18)" : "")}: {det} "; } }
  return r; }
  static float Seg(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-9f, d.sqrMagnitude)); return (a + d * k - p).magnitude; } }
