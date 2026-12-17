// Pedido 11/12 item 9: entalhes escuros que sobraram na curva da img07 (Play 02:40). Lista as faces verticais da guia (Meio_fio) das Calcada_quadra_*
// na caixa da curva (x 262–292, z 462–492) que ficam NA FRENTE da guia velha (lado da rua), com a distância e a posição.
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var mv = GameObject.Find("MalhaViaria/Calcadas"); var cen = GameObject.Find("ReeloCityBairros/Bairro_Centro");
    var mm = mv.GetComponent<MeshFilter>().sharedMesh; var MW = mv.transform.localToWorldMatrix; var mvv = mm.vertices.Select(p => MW.MultiplyPoint3x4(p)).ToArray();
    var velhas = new List<(Vector3 q, Vector3 n)>(); var t4 = mm.GetTriangles(4);
    for (int i = 0; i < t4.Length; i += 3) { var a = mvv[t4[i]]; var b = mvv[t4[i+1]]; var c = mvv[t4[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize(); if (Mathf.Abs(n.y) > 0.3f) continue;
      var q = (a + b + c) / 3f; if (q.x < 258 || q.x > 296 || q.z < 458 || q.z > 496) continue; velhas.Add((q, n)); }
    string r = $"guia velha na caixa: {velhas.Count} faces | "; int tot = 0;
    foreach (Transform t in cen.transform) { if (!t.name.StartsWith("Calcada_quadra_")) continue; var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>(); if (!mf || !mr) continue;
      var m = mf.sharedMesh; var W = t.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
      for (int s = 0; s < m.subMeshCount; s++) { var tr = m.GetTriangles(s); string mat = s < mr.sharedMaterials.Length && mr.sharedMaterials[s] ? mr.sharedMaterials[s].name : "?";
        for (int i = 0; i < tr.Length; i += 3) { var a = v[tr[i]]; var b = v[tr[i+1]]; var c = v[tr[i+2]]; var n = Vector3.Cross(b - a, c - a); if (n.sqrMagnitude < 1e-12f) continue; n.Normalize();
          var q = (a + b + c) / 3f; if (q.x < 262 || q.x > 292 || q.z < 462 || q.z > 492) continue;
          var o = velhas.OrderBy(x => new Vector2(x.q.x - q.x, x.q.z - q.z).sqrMagnitude).FirstOrDefault(); if (o.n == Vector3.zero) continue; float hd = new Vector2(o.q.x - q.x, o.q.z - q.z).magnitude; if (hd > 0.6f) continue;
          // pontos da face na frente do plano da guia velha (lado para onde a normal dela aponta) e acima do asfalto
          float fr = new[]{ a, b, c }.Max(p => Vector3.Dot(p - o.q, o.n)); float ymax = Mathf.Max(a.y, b.y, c.y);
          if (fr > 0.003f) { tot++; if (tot <= 25) r += $"{t.name}/{mat} ({q.x:F2};{q.y:F2};{q.z:F2}) frente {fr * 100:F1} cm n.y {n.y:F2} cos {Vector3.Dot(n, o.n):F2}; "; } } } }
    return $"faces de quadra na frente da guia velha: {tot} | " + r; } }
