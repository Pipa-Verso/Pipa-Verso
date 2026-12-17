// T9: só lê — faces verticais de meio-fio (submalhas Meio_fio*) da MalhaViaria: quantas estão viradas para dentro da calçada
// (raio vertical 15 cm à frente da face bate em calçada/pedra ACIMA do pé da face = virada para dentro; bate embaixo = virada para a rua).
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    var sb = new StringBuilder();
    foreach (var go in GameObject.Find("ReeloCityBairros/MalhaViaria").GetComponentsInChildren<MeshFilter>()) {
      var mr = go.GetComponent<MeshRenderer>(); if (!mr) continue; var m = go.sharedMesh; if (!m || !m.isReadable) continue;
      var M = go.transform.localToWorldMatrix; var v = m.vertices; int dentro = 0, fora = 0, ind = 0; var exV = new List<string>(); var bVila = 0;
      for (int s = 0; s < m.subMeshCount && s < mr.sharedMaterials.Length; s++) {
        if (!mr.sharedMaterials[s] || !mr.sharedMaterials[s].name.StartsWith("Meio_fio")) continue;
        var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) {
          Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]);
          var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-8f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
          var ce = (a + b + c) / 3f; float ytopo = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
          var p = ce + n * 0.15f; p.y = ytopo + 1f; var q = ce - n * 0.15f; q.y = ytopo + 1f;
          bool hp = Physics.Raycast(p, Vector3.down, out var h1, 3f), hq = Physics.Raycast(q, Vector3.down, out var h2, 3f);
          if (!hp || !hq) { ind++; continue; }
          if (h1.point.y > h2.point.y + 0.05f) { dentro++; if (ce.x > -95 && ce.x < 90 && ce.z > -110 && ce.z < 74) bVila++; if (exV.Count < 6) exV.Add(ce.ToString("F1")); }
          else if (h2.point.y > h1.point.y + 0.05f) fora++; else ind++;
        }
      }
      if (dentro + fora + ind > 0) sb.AppendLine($"{go.name}: viradas p/ rua={fora} p/ DENTRO={dentro} (na Vila {bVila}) indefinidas={ind} ex={string.Join(" ", exV)}");
    }
    return sb.ToString();
  }
}
