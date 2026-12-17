// Pedido 11/12 item 9: na curva da img07 (x 262–292, z 462–492), comprimento da guia da Calcada_quadra_21 virada para a rua x para dentro
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { const float C = 0.25f; static long K(int i, int k) => ((long)i << 32) ^ (uint)k;
  public static string Run() { var g = GameObject.Find("ReeloCityBairros/Bairro_Centro/Calcada_quadra_21"); var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var mats = g.GetComponent<Renderer>().sharedMaterials;
    var piso = new HashSet<long>();
    for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; if (Vector3.Cross(b - a, c - a).normalized.y < 0.5f) continue;
      for (int x = Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x) / C); x <= Mathf.FloorToInt(Mathf.Max(a.x, b.x, c.x) / C); x++) for (int z = Mathf.FloorToInt(Mathf.Min(a.z, b.z, c.z) / C); z <= Mathf.FloorToInt(Mathf.Max(a.z, b.z, c.z) / C); z++) piso.Add(K(x, z)); } }
    float rua = 0, dentro = 0, duvida = 0; int nR = 0, nD = 0;
    for (int s = 0; s < m.subMeshCount; s++) { if (!mats[s].name.StartsWith("Meio_fio")) continue; var tr = m.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
      var q = (a + b + c) / 3f; if (q.x < 262 || q.x > 292 || q.z < 462 || q.z > 492) continue;
      float larg = Mathf.Max(new Vector2(a.x - b.x, a.z - b.z).magnitude, new Vector2(b.x - c.x, b.z - c.z).magnitude, new Vector2(a.x - c.x, a.z - c.z).magnitude) / 2f;   // cada quad = 2 triângulos
      var nh = new Vector3(n.x, 0, n.z).normalized; var f = q + nh * 0.3f; var t = q - nh * 0.3f;
      bool fP = piso.Contains(K(Mathf.FloorToInt(f.x / C), Mathf.FloorToInt(f.z / C))), tP = piso.Contains(K(Mathf.FloorToInt(t.x / C), Mathf.FloorToInt(t.z / C)));
      if (!fP && tP) { rua += larg; nR++; } else if (fP && !tP) { dentro += larg; nD++; } else duvida += larg; } }
    return $"curva da img07: guia virada para a rua {rua:F2} m ({nR} tri), para dentro {dentro:F2} m ({nD} tri), sem decidir {duvida:F2} m"; } }
