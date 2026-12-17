using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
// T14: triângulos virados para BAIXO na altura do tornozelo (0–0,6 m acima do chão de verdade) em colisores de prédio:
// funcionam como "teto" baixo e prendem a cápsula na calçada (Above). Só lê e conta.
public static class Script { public static string Run() {
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); var sb = new StringBuilder(); int n = 0, nm = 0; long vt = 0;
  var raizes = new[] { "ReeloCityBairros/Bairro_Centro", "ReeloCityBairros/CasasNovas", "ReeloCityBairros/Bairro_LajeNova", "ReeloCityBairros/Bairro_Parque", "ReeloCityBairros/Bairro_Praca", "ReeloCityBairros/Bairro_Arena", "Lojas_Rodas" };
  foreach (var rz in raizes) { var r = GameObject.Find(rz); if (!r) continue;
  foreach (var mc in r.GetComponentsInChildren<MeshCollider>(false)) {
    if (!mc.enabled || mc.convex || !mc.sharedMesh || !mc.sharedMesh.isReadable) continue;
    if (mc.name.StartsWith("Calcada") || mc.name.StartsWith("Rua") || mc.name.StartsWith("Asfalto") || mc.name.StartsWith("Chao") || mc.name.StartsWith("Piso")) continue;
    var m = mc.sharedMesh; var v = m.vertices; var t = m.triangles; var mt = mc.transform.localToWorldMatrix; int ruins = 0;
    for (int i = 0; i < t.Length; i += 3) {
      var a = mt.MultiplyPoint3x4(v[t[i]]); var b = mt.MultiplyPoint3x4(v[t[i+1]]); var c = mt.MultiplyPoint3x4(v[t[i+2]]);
      var cr = Vector3.Cross(b - a, c - a); if (cr.sqrMagnitude < 1e-10f) continue; var nn = cr.normalized; if (nn.y > -0.7f) continue;
      var ce = (a + b + c) / 3f; if (ce.y > 1.2f) continue;
      if (Physics.Raycast(ce + Vector3.up * 0.01f, Vector3.down, out var h, 1.2f, mask, QueryTriggerInteraction.Ignore) && h.collider != mc) { float alt = ce.y - h.point.y; if (alt > -0.005f && alt < 0.6f) ruins++; }
    }
    if (ruins > 0) { nm++; n += ruins; vt += v.Length; sb.AppendLine($"{Caminho(mc.transform)}\ttris={ruins}\tv={v.Length}\tmesh={m.name}"); }
  } }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T14_preso_predios/tetos_baixos.txt", sb.ToString());
  return $"malhas={nm} triangulos={n} vertices_total={vt}";
}
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
