using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  // faixa de 1 m em volta do traçado dos muros do campinho, acima do chão (y 3,05..4,6): triângulos de QUALQUER malha que não seja dos muros T04
  System.Func<Vector3, bool> NaFaixa = g => { bool lx = g.z > -8.7f && g.z < 24.7f, lz = g.x > 21.3f && g.x < 52.7f;
    return (lx && (Mathf.Abs(g.x - 22.05f) < 0.7f || Mathf.Abs(g.x - 51.95f) < 0.7f)) || (lz && (Mathf.Abs(g.z + 7.95f) < 0.7f || Mathf.Abs(g.z - 23.95f) < 0.7f)); };
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Muros_T04").transform; var area = new Bounds(new Vector3(37, 3.8f, 8), new Vector3(33, 2, 35));
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.Intersects(area) && !r.transform.IsChildOf(raiz))) {
    var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; if (!mf.sharedMesh.isReadable) { sb.AppendLine("ilegível " + r.name); continue; }
    var M = r.transform.localToWorldMatrix; var v = mf.sharedMesh.vertices; var t = mf.sharedMesh.triangles; var caixas = new List<Bounds>();
    for (int i = 0; i < t.Length; i += 3) { var a = M.MultiplyPoint3x4(v[t[i]]); var b = M.MultiplyPoint3x4(v[t[i+1]]); var c = M.MultiplyPoint3x4(v[t[i+2]]); var g = (a+b+c)/3;
      if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < 3.10f || g.y > 4.8f || !NaFaixa(g)) continue;
      var tb = new Bounds(a, Vector3.zero); tb.Encapsulate(b); tb.Encapsulate(c);
      int k = caixas.FindIndex(q => { var e = q; e.Expand(0.02f); return e.Intersects(tb); }); if (k < 0) caixas.Add(tb); else { var q = caixas[k]; q.Encapsulate(tb); caixas[k] = q; } }
    // junta caixas que se tocam
    bool mudou = true; while (mudou) { mudou = false; for (int i = 0; i < caixas.Count && !mudou; i++) for (int j = i + 1; j < caixas.Count; j++) { var e = caixas[i]; e.Expand(0.02f); if (e.Intersects(caixas[j])) { var q = caixas[i]; q.Encapsulate(caixas[j]); caixas[i] = q; caixas.RemoveAt(j); mudou = true; break; } } }
    foreach (var q in caixas) sb.AppendLine($"{r.transform.parent?.name}/{r.name}: peça {q.min:F3}..{q.max:F3} (col={(r.GetComponent<Collider>()!=null)})"); }
  return sb.Length == 0 ? "nenhuma malha estranha na faixa" : sb.ToString(); } }
