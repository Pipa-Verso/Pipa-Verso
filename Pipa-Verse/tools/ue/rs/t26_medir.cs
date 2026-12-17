// 21/10/2026 T26: só leitura — o que há sob/sobre os pedaços do Patio_Festival_Piso
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  Physics.SyncTransforms();
  var p = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Patio_Festival_Piso"); var mf = p.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var M = p.transform.localToWorldMatrix;
  var sb = new StringBuilder(); var I = System.Globalization.CultureInfo.InvariantCulture;
  sb.AppendLine($"Patio pos={p.transform.position.ToString("F2")} rot={p.transform.eulerAngles} mesh={m.name} sub={m.subMeshCount} v={m.vertexCount} static={p.isStatic} layer={p.layer} filhos={p.transform.childCount} cols={string.Join(",", p.GetComponents<Collider>().Select(c => c.GetType().Name))}");
  var col = p.GetComponent<Collider>();
  // pontos amostrados dentro dos triângulos
  var tr = m.triangles; var V = m.vertices; var rnd = new System.Random(1); var hits = new Dictionary<string, int>(); float ymin = 99, ymax = -99; int nada = 0, n = 0;
  for (int i = 0; i < tr.Length; i += 3) { var a = M.MultiplyPoint3x4(V[tr[i]]); var b = M.MultiplyPoint3x4(V[tr[i+1]]); var c = M.MultiplyPoint3x4(V[tr[i+2]]);
    if (Mathf.Abs(Vector3.Cross(b - a, c - a).normalized.y) < 0.85f) continue;
    for (int k = 0; k < 6; k++) { float u = (float)rnd.NextDouble(), w = (float)rnd.NextDouble(); if (u + w > 1) { u = 1 - u; w = 1 - w; } var q = a + (b - a) * u + (c - a) * w; n++;
      var hs = Physics.RaycastAll(q + Vector3.up * 3, Vector3.down, 30, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Where(h => h.collider != col).ToArray();
      var h0 = hs.FirstOrDefault(h => h.point.y < q.y + 0.5f);
      if (!h0.collider) { nada++; continue; } var key = h0.collider.name; hits[key] = hits.TryGetValue(key, out var z) ? z + 1 : 1; ymin = Mathf.Min(ymin, h0.point.y - q.y); ymax = Mathf.Max(ymax, h0.point.y - q.y); } }
  sb.AppendLine($"amostras={n} sem_chao={nada} chao_abaixo(dy)={ymin:F3}..{ymax:F3} :: " + string.Join(", ", hits.Select(k => k.Key + " " + k.Value)));
  // objetos apoiados sobre o pátio
  var B = p.GetComponent<Renderer>().bounds; B.Expand(new Vector3(0, 0.6f, 0));
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { if (r.gameObject == p) continue; var b = r.bounds;
    if (b.min.y < 6.0f || b.min.y > 6.6f) continue; if (b.center.x < B.min.x || b.center.x > B.max.x || b.center.z < B.min.z || b.center.z > B.max.z) continue;
    string path = r.name; var t = r.transform.parent; while (t) { path = t.name + "/" + path; t = t.parent; }
    // está sobre o pátio? raio a partir do centro do pé
    var o = new Vector3(b.center.x, b.min.y + 0.3f, b.center.z); bool sobre = col.Raycast(new Ray(o, Vector3.down), out var hh, 1f);
    sb.AppendLine($"APOIO {path} minY={b.min.y:F2} c={b.center.x:F1},{b.center.z:F1} sobrePatio={sobre}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T26_calcadas_malfeitas/medicao_antes.txt", sb.ToString()); return "ok"; } }
