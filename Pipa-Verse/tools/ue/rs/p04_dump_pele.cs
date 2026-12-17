// 25/11/2026 (P04, para provar FORA do Unity a coxa alta com a PELE de verdade): grava de um NPC sentado (o mais perto, clipe "sentado*") a pele para
// recalcular por skinning linear fora do Unity: por SkinnedMeshRenderer, os vértices da malha (pose de ligação), os 4 pesos/ossos de cada vértice, as
// bindposes, a matriz mundo de cada osso NO QUADRO e o pai de cada osso; mais o nome do osso, a malha do banco do lugar (mundo) e o quadril.
// @ARG@ = "<tag> [<banco>]". Saída: medidas/pele_<tag>_<NPC>_<hora>.json
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { const string ARG = "@ARG@"; static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static string F(float v) => v.ToString("0.#####", CI);
  static void M4(System.Text.StringBuilder sb, Matrix4x4 m) { sb.Append('['); for (int i = 0; i < 16; i++) { if (i > 0) sb.Append(','); sb.Append(F(m[i % 4, i / 4])); } sb.Append(']'); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(' '); string tag = a[0], banco = a.Length > 1 && a[1].Trim() != "" ? a[1].Trim() : null;
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    // 25/11 (P04, depois da V5e): com <banco>, o NPC é o que está usando ESSE lugar (AssentoNpc.Lugar), não o sentado mais perto do jogador
    // (a pele da alameda da V5d veio com "banco 0 vért": o mais perto estava em outro banco)
    System.Func<PipaVerse.Personagem, PipaVerse.LugaresCidade.Lugar> lugarDe = x => { var mo = x.GetComponentInParent<PipaVerse.Morador>(); var asn = (mo != null ? mo.GetComponent<PipaVerse.AssentoNpc>() : null) ?? x.GetComponentInParent<PipaVerse.AssentoNpc>(); return asn != null ? asn.Lugar : null; };
    var sentados = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.enabled && x.Animator != null && x.Animator.isHuman && (x.Animacao ?? "").StartsWith("sentado")).ToList();
    var p = banco != null ? sentados.FirstOrDefault(x => { var l = lugarDe(x); return l != null && l.nome != null && l.nome.StartsWith(banco); }) : null;
    if (p == null) p = sentados.OrderBy(x => (x.transform.position - pj).sqrMagnitude).FirstOrDefault();
    if (p == null) return "nenhum sentado";
    var an = p.Animator; var hq = an.GetBoneTransform(HumanBodyBones.Hips);
    var sb = new System.Text.StringBuilder("{\"nome\":\"" + p.name.Replace("\"", "'") + "\",\"quadril\":[" + F(hq.position.x) + "," + F(hq.position.y) + "," + F(hq.position.z) + "],\"frente\":[" + F(p.transform.forward.x) + ",0," + F(p.transform.forward.z) + "],\"peles\":[");
    // ossos de todas as peles: lista única com pai
    var ossos = new List<Transform>(); var idx = new Dictionary<Transform, int>();
    int k = 0;
    foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
      if (!r.enabled || r.sharedMesh == null || !r.sharedMesh.isReadable) continue;
      var m = r.sharedMesh; var bs = r.bones; var bw = m.boneWeights; var bp = m.bindposes; var vs = m.vertices;
      foreach (var b in bs) if (b != null && !idx.ContainsKey(b)) { idx[b] = ossos.Count; ossos.Add(b); }
      if (k++ > 0) sb.Append(',');
      sb.Append("{\"r\":\"" + r.name.Replace("\"", "'") + "\",\"ossos\":[" + string.Join(",", bs.Select(b => b != null ? idx[b] : -1)) + "],\"bind\":[");
      for (int i = 0; i < bp.Length; i++) { if (i > 0) sb.Append(','); M4(sb, bp[i]); }
      sb.Append("],\"v\":["); for (int i = 0; i < vs.Length; i++) { if (i > 0) sb.Append(','); sb.Append(F(vs[i].x)).Append(',').Append(F(vs[i].y)).Append(',').Append(F(vs[i].z)); }
      sb.Append("],\"w\":["); for (int i = 0; i < bw.Length; i++) { var w = bw[i]; if (i > 0) sb.Append(','); sb.Append($"{w.boneIndex0},{w.boneIndex1},{w.boneIndex2},{w.boneIndex3},{F(w.weight0)},{F(w.weight1)},{F(w.weight2)},{F(w.weight3)}"); }
      sb.Append("],\"mundo_r\":"); M4(sb, r.transform.localToWorldMatrix); sb.Append('}');
    }
    sb.Append("],\"osso_nome\":[" + string.Join(",", ossos.Select(o => "\"" + o.name + "\"")) + "],\"osso_pai\":[" + string.Join(",", ossos.Select(o => o.parent != null && idx.ContainsKey(o.parent) ? idx[o.parent] : -1)) + "],\"osso_mundo\":[");
    for (int i = 0; i < ossos.Count; i++) { if (i > 0) sb.Append(','); M4(sb, ossos[i].localToWorldMatrix); }
    sb.Append("],\"A\":[");
    var mfs = new List<MeshFilter>();
    var lp = lugarDe(p); var centro = lp != null ? lp.pos + Vector3.up * 0.05f : hq.position + Vector3.down * 0.2f;   // como o GradeAssento.DoBanco
    foreach (var c in Physics.OverlapBox(centro, new Vector3(0.95f, 0.6f, 0.95f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
      if (!c.enabled) continue;   // o _colisor do núcleo fica desligado desde o P03 (25/11): o banco do setor tem o próprio
      var mf = c.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { var nm = c.name.EndsWith("_colisor") ? c.name.Substring(0, c.name.Length - 8) : c.name; var vis = GameObject.Find(nm); if (vis != null) mf = vis.GetComponent<MeshFilter>(); }
      if (mf != null && mf.sharedMesh != null && mf.sharedMesh.isReadable && !mfs.Contains(mf) && (banco == null || mf.name.StartsWith(banco))) mfs.Add(mf);
    }
    var A = new List<Vector3>(); var AT = new List<int>();
    foreach (var mf in mfs) { int a0 = A.Count; foreach (var v in mf.sharedMesh.vertices) A.Add(mf.transform.TransformPoint(v)); foreach (var t in mf.sharedMesh.triangles) AT.Add(a0 + t); }
    sb.Append(string.Join(",", A.Select(v => F(v.x) + "," + F(v.y) + "," + F(v.z)))).Append("],\"AT\":[").Append(string.Join(",", AT)).Append("]}");
    var arq = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/pele_" + tag + "_" + p.name.Replace(' ', '_') + "_" + System.DateTime.Now.ToString("HHmmss") + ".json";
    System.IO.File.WriteAllText(arq, sb.ToString()); return $"pele de {p.name} (lugar {(lp != null ? lp.nome : "-")}): {k} peles, {ossos.Count} ossos, banco {A.Count} vért -> {arq}";
  }
}
