// [20/10/2026] T6 — só leitura: cada casa de CasasNovas/LajeNova e LajeNova_mais: base da casa (min y dos renderers perto) x chão
// medido por raio de cima (ignora os colisores da própria casa) no centro e 4 cantos (recuados 0,5 m). Grava casas_chao.tsv.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms(); var I = System.Globalization.CultureInfo.InvariantCulture; var sb = new System.Text.StringBuilder(); int n = 0;
  var raiz = GameObject.Find("ReeloCityBairros").transform;
  foreach (var g in new[] { "CasasNovas/LajeNova", "CasasNovas/LajeNova_mais" }) foreach (Transform casa in raiz.Find(g)) {
    if (!casa.gameObject.activeInHierarchy) continue;
    var rs = casa.GetComponentsInChildren<Renderer>().Where(r => r.transform.parent.name != "Longe").ToArray(); if (rs.Length == 0) { sb.Append($"{g}/{casa.name}\tSEM_RENDER\n"); continue; }
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var meus = new HashSet<Collider>(casa.GetComponentsInChildren<Collider>(true));
    var pts = new List<Vector3> { b.center }; float dx = Mathf.Max(0, b.extents.x - 0.5f), dz = Mathf.Max(0, b.extents.z - 0.5f);
    pts.Add(b.center + new Vector3(dx, 0, dz)); pts.Add(b.center + new Vector3(-dx, 0, dz)); pts.Add(b.center + new Vector3(dx, 0, -dz)); pts.Add(b.center + new Vector3(-dx, 0, -dz));
    var hs = new List<string>();
    foreach (var p in pts) { var hits = Physics.RaycastAll(new Vector3(p.x, b.max.y + 60, p.z), Vector3.down, 200, ~0, QueryTriggerInteraction.Ignore).Where(h => !meus.Contains(h.collider) && !h.collider.transform.IsChildOf(raiz.Find("CasasNovas"))).OrderBy(h => h.distance).ToList();
      // chão = primeiro acerto abaixo do topo da casa que seja de malha grande (chão/patamar/calçada/asfalto)
      hs.Add(hits.Count == 0 ? "nada" : string.Join(";", hits.Take(4).Select(h => h.point.y.ToString("F2", I) + ":" + h.collider.name))); }
    sb.Append(string.Join("\t", g + "/" + casa.name, b.min.y.ToString("F2", I), b.max.y.ToString("F2", I), b.center.x.ToString("F1", I), b.center.z.ToString("F1", I), b.size.x.ToString("F1", I), b.size.z.ToString("F1", I), string.Join("|", hs))); sb.Append("\n"); n++;
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T6_laje_lixo/casas_chao.tsv", sb.ToString());
  return "casas " + n;
} }
