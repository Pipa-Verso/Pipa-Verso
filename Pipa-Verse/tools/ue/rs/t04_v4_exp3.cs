// T04 v4: exploração SÓ LEITURA — Hall (folga atrás do painel), canteiros da Arena (malha), colisores das lojas, bases da subestação, LODs das grades.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    var sb = new System.Text.StringBuilder(); Physics.SyncTransforms();
    var painel = GameObject.Find("ReeloCityBairros/Bairro_Praca/Hall_da_Fama/Hall_Exposicao/Painel_Exposicao_Fundo");
    var tp = painel.transform; sb.AppendLine($"Painel: pos={tp.position:F3} rot={tp.eulerAngles:F1} esc={tp.lossyScale:F3} local={tp.localScale:F3} pai={P(tp.parent)} paiRot={tp.parent.eulerAngles:F1} paiEsc={tp.parent.lossyScale:F3}");
    var m = painel.GetComponent<MeshFilter>().sharedMesh; sb.AppendLine($"  malha {m.name} bounds {m.bounds.min:F3}..{m.bounds.max:F3} uv={string.Join(" ", m.uv.Take(24).Select(u => u.ToString("F2")))}");
    sb.AppendLine("  normais: " + string.Join(" ", m.normals.Take(24).Select(u => u.ToString("F0"))));
    foreach (float x in new[] { -12f, -6f, 0f, 6f, 12f }) foreach (float y in new[] { 0.3f, 1.2f }) {
      var o = tp.position + tp.right * x + Vector3.up * (y - 0.9f); var f = tp.forward;
      string r = ""; foreach (var d in new[] { f, -f }) { if (Physics.Raycast(o, d, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) r += $" {(d == f ? "+f" : "-f")}:{h.distance:F2}({h.collider.name})"; else r += $" {(d == f ? "+f" : "-f")}:livre"; }
      sb.AppendLine($"  x={x} y={o.y:F2}:{r}"); }
    foreach (Transform c in tp.parent) { var r = c.GetComponent<Renderer>(); sb.AppendLine($"  irmão {c.name} pos={c.position:F2} esc={c.lossyScale:F3} col={c.GetComponents<Collider>().Length} b={(r ? r.bounds.size.ToString("F2") : "-")}"); }
    // canteiro
    var can = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo/Canteiro_palma_000"); var cm = can.GetComponent<MeshFilter>().sharedMesh;
    sb.AppendLine($"Canteiro_palma_000: pos={can.transform.position:F2} rot={can.transform.eulerAngles:F1} v={cm.vertexCount} sub={cm.subMeshCount} " + string.Join(" | ", Enumerable.Range(0, cm.subMeshCount).Select(i => $"s{i} t={cm.GetTriangles(i).Length / 3} b={cm.GetSubMesh(i).bounds.min:F2}..{cm.GetSubMesh(i).bounds.max:F2}")));
    sb.AppendLine("  verts: " + string.Join(" ", cm.vertices.Select(v => v.ToString("F2")).Distinct()));
    var pai = can.transform.parent; sb.AppendLine("  filhos Paisagismo: " + string.Join(", ", pai.Cast<Transform>().Select(t => t.name.Split('_')[0]).GroupBy(x => x).Select(g => g.Key + "x" + g.Count())));
    var palm = GameObject.Find("ReeloCityBairros/Bairro_Arena/Paisagismo/Palmeira_000"); if (palm) sb.AppendLine($"  Palmeira_000 pos={palm.transform.position:F2} col={string.Join(",", palm.GetComponents<Collider>().Select(c => c.GetType().Name))}");
    // lojas
    foreach (var raiz in new[] { "ReeloCityBairros/Bairro_Vila/Lojas_Reelo", "Lojas_Rodas" }) { var g = GameObject.Find(raiz); if (!g) continue;
      foreach (Transform loja in g.transform) {
        sb.AppendLine($"LOJA {P(loja)} pos={loja.position:F2} rot={loja.eulerAngles:F0}");
        foreach (var c in loja.GetComponentsInChildren<Collider>(true)) sb.AppendLine($"   col {c.name} {c.GetType().Name} trig={c.isTrigger} en={c.enabled} b={c.bounds.min:F2}..{c.bounds.max:F2}");
        foreach (var mf in loja.GetComponentsInChildren<MeshFilter>()) { if (!(mf.name.StartsWith("SM_Facade") || mf.name.StartsWith("SM_Interior_Estrutura"))) continue; var mm = mf.sharedMesh; var mats = mf.GetComponent<Renderer>().sharedMaterials;
          sb.AppendLine($"   malha {mf.name} t={mm.triangles.Length / 3} lodgroup={(mf.GetComponentInParent<LODGroup>() ? "sim" : "não")} " + string.Join(" ; ", Enumerable.Range(0, mm.subMeshCount).Select(i => $"{(i < mats.Length && mats[i] ? mats[i].name : "?")} t={mm.GetSubMesh(i).indexCount / 3}"))); }
      } }
    // subestação: bases sem colisor
    var se = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Subestacao");
    sb.AppendLine("Subestação filhos: " + string.Join(", ", se.transform.Cast<Transform>().Select(t => t.name + "(col " + t.GetComponentsInChildren<Collider>().Length + ")")));
    // LODs das grades
    int n0 = 0, nOut = 0, semLod = 0; var ex = new List<string>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) { var r = mf.GetComponent<Renderer>(); if (!r) continue; var mt = r.sharedMaterials.FirstOrDefault(); if (!mt || !(mt.name.StartsWith("Fer_forg") || mt.name.StartsWith("CF_Ferro_grade"))) continue;
      var lg = mf.GetComponentInParent<LODGroup>(); if (!lg) { semLod++; if (ex.Count < 6) ex.Add("semLOD " + P(mf.transform)); continue; }
      var lods = lg.GetLODs(); if (lods.Length > 0 && lods[0].renderers.Contains(r)) n0++; else { nOut++; if (ex.Count < 12) ex.Add("nãoLOD0 " + P(mf.transform) + " lods=" + lods.Length); } }
    sb.AppendLine($"grades: LOD0={n0} outrosLOD={nOut} semLOD={semLod}"); foreach (var e in ex) sb.AppendLine("   " + e);
    return sb.ToString();
  }
}
