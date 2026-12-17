// 19/10/2026 (skate, grinds): fora do Play, mede o PERFIL DE VERDADE de cada trilho "Grind_*" na MALHA visível (não no colisor:
// o da pista é uma caixa em volta do flatbar inteiro, com as sapatas). Para cada gatilho: a linha a→b igual ao Skate.Trilhos(); em
// 5 pontos ao longo dele, raios verticais de −8 a +8 cm para o lado (2,5 mm) contra os triângulos das malhas que passam ali; fica a
// altura mais alta (em relação à linha) de cada faixa entre os 5 pontos. Grava Resources/perfis_grind.json (caminho do gatilho →
// alturas; −9 = nada sólido) e relatório em tools/ue/perfis_grind.txt. Malha combinada (static batching) = vértices no mundo + subMeshStartIndex.
using UnityEngine; using System.Text; using System.Collections.Generic;
public static class Script {
  const float MEIO = 0.08f, PASSO = 0.0025f;
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (Application.isPlaying) return "em Play: não";
    int n = Mathf.RoundToInt(2f * MEIO / PASSO) + 1; var rel = new StringBuilder(); var json = new StringBuilder("{\"passo\":0.0025,\"meio\":0.08,\"trilhos\":[");
    var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None); int nt = 0, sem = 0;
    foreach (var bc in Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None)) {
      if (!bc.isTrigger || !bc.name.StartsWith("Grind_")) continue;
      var t = bc.transform; var c = t.TransformPoint(bc.center); var meio = t.forward * (bc.size.z * t.lossyScale.z * 0.5f);
      Vector3 A = c - meio, B = c + meio, dir = (B - A).normalized; float len = (B - A).magnitude;
      var lat = Vector3.Cross(Vector3.up, dir); lat = lat.sqrMagnitude > 1e-6f ? lat.normalized : Vector3.right;
      var caixa = new Bounds(c, Vector3.zero); foreach (var p in new[] { A, B }) { caixa.Encapsulate(p + Vector3.up * 0.3f + lat * 0.12f); caixa.Encapsulate(p - Vector3.up * 0.3f - lat * 0.12f); }
      // triângulos das malhas visíveis perto do trilho, no mundo
      var tris = new List<Vector3>();
      foreach (var r in rends) {
        if (!r.enabled || !r.gameObject.activeInHierarchy || !r.bounds.Intersects(caixa)) continue;
        var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var m = mf.sharedMesh;
        Vector3[] vs; try { vs = m.vertices; } catch { continue; } if (vs == null || vs.Length == 0) continue;
        bool comb = m.name.StartsWith("Combined Mesh"); var M = comb ? Matrix4x4.identity : r.transform.localToWorldMatrix;
        int s0 = comb ? r.subMeshStartIndex : 0, s1 = comb ? s0 + r.sharedMaterials.Length : m.subMeshCount;
        for (int sm = s0; sm < s1 && sm < m.subMeshCount; sm++) {
          var ix = m.GetTriangles(sm);
          for (int k = 0; k < ix.Length; k += 3) {
            Vector3 a = M.MultiplyPoint3x4(vs[ix[k]]), b = M.MultiplyPoint3x4(vs[ix[k + 1]]), d = M.MultiplyPoint3x4(vs[ix[k + 2]]);
            var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(d); if (!tb.Intersects(caixa)) continue;
            tris.Add(a); tris.Add(b); tris.Add(d);
          }
        }
      }
      var alt = new float[n]; for (int i = 0; i < n; i++) alt[i] = float.NaN;
      foreach (float f in new[] { 0.15f, 0.3f, 0.5f, 0.7f, 0.85f }) {
        var pt = A + dir * (len * f);
        for (int i = 0; i < n; i++) {
          var o = pt + lat * (-MEIO + i * PASSO); float melhor = float.NaN;
          for (int k = 0; k < tris.Count; k += 3) {
            // raio vertical × triângulo (baricêntrico no plano XZ)
            Vector3 a = tris[k], b = tris[k + 1], d = tris[k + 2];
            float den = (b.z - d.z) * (a.x - d.x) + (d.x - b.x) * (a.z - d.z); if (Mathf.Abs(den) < 1e-12f) continue;
            float l1 = ((b.z - d.z) * (o.x - d.x) + (d.x - b.x) * (o.z - d.z)) / den, l2 = ((d.z - a.z) * (o.x - d.x) + (a.x - d.x) * (o.z - d.z)) / den, l3 = 1f - l1 - l2;
            if (l1 < -1e-5f || l2 < -1e-5f || l3 < -1e-5f) continue;
            float y = l1 * a.y + l2 * b.y + l3 * d.y - pt.y; if (y > 0.3f || y < -0.3f) continue;
            if (float.IsNaN(melhor) || y > melhor) melhor = y;
          }
          if (!float.IsNaN(melhor) && (float.IsNaN(alt[i]) || melhor > alt[i])) alt[i] = melhor;
        }
      }
      float centro = alt[n / 2]; bool ok = !float.IsNaN(centro) && Mathf.Abs(centro) <= 0.05f; if (!ok) sem++;
      if (nt > 0) json.Append(","); nt++;
      json.Append("{\"nome\":\"").Append(Caminho(t).Replace("\"", "")).Append("\",\"ok\":").Append(ok ? 1 : 0).Append(",\"alturas\":[");
      for (int i = 0; i < n; i++) { if (i > 0) json.Append(","); json.Append(float.IsNaN(alt[i]) ? "-9" : alt[i].ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture)); }
      json.Append("]}");
      // largura do topo (faixas a até 5 mm da altura do meio) para o relatório
      int la = 0; if (ok) for (int i = 0; i < n; i++) if (!float.IsNaN(alt[i]) && alt[i] >= centro - 0.005f) la++;
      rel.AppendLine($"{Caminho(t)}: {len:0.00} m | {tris.Count / 3} triângulos | meio {(ok ? (centro * 1000).ToString("0.0") + " mm" : "SEM PERFIL")} | topo ~{la * PASSO * 100:0.0} cm | " +
                     $"−4 cm {Fmt(alt[n / 2 - 16])} −2 {Fmt(alt[n / 2 - 8])} +2 {Fmt(alt[n / 2 + 8])} +4 {Fmt(alt[n / 2 + 16])}");
    }
    json.Append("]}");
    System.IO.File.WriteAllText(Application.dataPath + "/PipaVerse/Resources/perfis_grind.json", json.ToString());
    System.IO.File.WriteAllText(Application.dataPath + "/../../tools/ue/perfis_grind.txt", rel.ToString());
    UnityEditor.AssetDatabase.ImportAsset("Assets/PipaVerse/Resources/perfis_grind.json");
    return $"{nt} trilhos, {sem} sem perfil";
  }
  static string Fmt(float v) => float.IsNaN(v) ? "—" : (v * 1000).ToString("0") + "mm";
}
