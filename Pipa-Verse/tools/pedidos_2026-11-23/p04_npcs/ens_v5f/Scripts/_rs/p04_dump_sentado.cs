// 25/11/2026 (P04_V5, item único: NPC SENTADO DENTRO DO BANCO/CADEIRA). Grava para a reprodução FORA do Unity, de cada NPC sentado (clipe
// "sentado*") a até 40 m do jogador: a malha REAL do corpo assada no quadro (todas as peles visíveis, mundo), os triângulos, a REGIÃO de cada
// vértice (osso dominante, peles Genies "<Osso>Bind": mao, antebraco, braco, coxa, quadril, canela, pe, tronco, cabeca) e a malha do assento no
// mundo (a mesma escolha do censo: prop "banquinho" do Morador, senão os objetos sob o quadril), mais quadril, frente e o estado do AssentoNpc.
// Saída: medidas/sentado_<tag>.json (P/T/R do corpo, A/AT do assento). @ARG@ = "<tag> [<banco>]" (25/11 V5c: um arquivo por assento,
// sem sobrescrever; com <banco>, só a malha desse banco — o despejo da V5b juntou o Banco_027 com o Banco_passeio_012 vizinho).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script_p04_dump_sentado { const string ARG = "@ARG@";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture;
  static string Regiao(string osso) {
    var n = osso.EndsWith("Bind") ? osso.Substring(0, osso.Length - 4) : osso;
    if (n.Contains("Hand") || n.Contains("Thumb") || n.Contains("Index") || n.Contains("Middle") || n.Contains("Ring") || n.Contains("Pinky")) return "mao";
    if (n.Contains("ForeArm")) return "antebraco"; if (n.Contains("Arm") || n.Contains("Shoulder")) return "braco";
    if (n.Contains("UpLeg")) return "coxa"; if (n.Contains("Foot") || n.Contains("Toe")) return "pe"; if (n.Contains("Leg")) return "canela";
    if (n.StartsWith("Hips")) return "quadril"; if (n.Contains("Spine") || n.Contains("Chest")) return "tronco"; return "cabeca";
  }
  static void V(System.Text.StringBuilder sb, Vector3 p) { sb.Append(p.x.ToString("0.#####", CI)).Append(',').Append(p.y.ToString("0.#####", CI)).Append(',').Append(p.z.ToString("0.#####", CI)); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero; var res = new List<string>();
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None)) {
      if (p == null || !p.enabled || p.Animator == null || !p.Animator.isHuman || (p.Animacao ?? "").IndexOf("sentado", System.StringComparison.Ordinal) < 0) continue;
      if ((p.transform.position - pj).sqrMagnitude > 40f * 40f) continue;
      var an = p.Animator; var hq = an.GetBoneTransform(HumanBodyBones.Hips); if (hq == null) continue;
      var sb = new System.Text.StringBuilder(); var bake = new Mesh(); var P = new List<Vector3>(); var T = new List<int>(); var R = new List<string>();
      foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>(false)) {
        if (!r.enabled || r.sharedMesh == null || !r.gameObject.activeInHierarchy) continue;
        r.BakeMesh(bake, true); var mt = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); var vs = bake.vertices; var tr = bake.triangles;
        BoneWeight[] bw = null; try { bw = r.sharedMesh.boneWeights; } catch { } var bs = r.bones; int b0 = P.Count;
        for (int i = 0; i < vs.Length; i++) {
          P.Add(mt.MultiplyPoint3x4(vs[i]));
          string reg = "cabeca"; if (bw != null && i < bw.Length && bs != null && bw[i].boneIndex0 < bs.Length && bs[bw[i].boneIndex0] != null) reg = Regiao(bs[bw[i].boneIndex0].name);
          R.Add(reg);
        }
        foreach (var t in tr) T.Add(b0 + t);
      }
      // assento: prop "banquinho" do Morador; senão o que está sob o quadril (como o censo)
      var mfs = new List<MeshFilter>(); var mor = p.GetComponentInParent<PipaVerse.Morador>(); string tipo = "banco";
      if (mor != null) foreach (var o in mor.props) if (o != null && o.prop == "banquinho" && o.pivot != null) { mfs.AddRange(o.pivot.GetComponentsInChildren<MeshFilter>()); tipo = "cadeira"; }
      if (mfs.Count == 0)
        foreach (var k in Physics.OverlapBox(hq.position + Vector3.down * 0.2f, new Vector3(0.9f, 0.6f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
          if (k.GetComponentInParent<PipaVerse.Morador>() != null || k.GetComponentInParent<PipaVerse.Jogador>() != null) continue;
          var bb = k.bounds; if (bb.size.x > 7f || bb.size.z > 7f || bb.size.y > 2.5f || bb.max.y < p.transform.position.y + 0.12f) continue;
          var mf = k.GetComponent<MeshFilter>();
          if (mf == null && k.name.EndsWith("_colisor")) { var vis = GameObject.Find(k.name.Substring(0, k.name.Length - 8)); if (vis != null) mf = vis.GetComponent<MeshFilter>(); }
          if (mf != null && !mfs.Contains(mf)) mfs.Add(mf);
        }
      var args = ARG.Split(' '); string tagArq = args[0], soBanco = args.Length > 1 && args[1].Trim() != "" ? args[1].Trim() : null;   // 25/11 V5c: banco vazio = sem filtro (cadeira)
      if (soBanco != null) mfs = mfs.Where(mf => mf.name == soBanco || mf.transform.name == soBanco).ToList();
      var A = new List<Vector3>(); var AT = new List<int>();
      foreach (var mf in mfs) { var m = mf.sharedMesh; if (m == null || !m.isReadable) continue; int a0 = A.Count; foreach (var v in m.vertices) A.Add(mf.transform.TransformPoint(v)); foreach (var t in m.triangles) AT.Add(a0 + t); }
      var ass = p.GetComponentInParent<PipaVerse.AssentoNpc>();
      // 25/11 V5b: a subida MEDIDA chega ao corpo? elevação aplicada pelo PesNoChaoNpc e o corte do LimitarSentado (CorrecaoSentado)
      string pesInfo = "sem PesNoChaoNpc"; var pes = p.GetComponentInParent<PipaVerse.Morador>() != null ? p.GetComponentInParent<PipaVerse.Morador>().GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true) : null;
      if (pes == null) pes = an.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
      if (pes != null) { var tp = pes.GetType(); var bf = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        pesInfo = string.Join(" ", new[] { "elevacao", "suspenso", "CorrecaoSentado", "SentadosCorrigidos", "ajuste" }.Select(nm => { var f = tp.GetField(nm, bf); var pr = tp.GetProperty(nm, bf); object v = f != null ? f.GetValue(f.IsStatic ? null : pes) : pr != null ? pr.GetValue(pr.GetGetMethod(true).IsStatic ? null : pes) : null; return nm + "=" + (v is float fv ? fv.ToString("0.0000", CI) : v?.ToString() ?? "?"); })); }
      sb.Append("{\"nome\":\"").Append(p.name.Replace("\"", "'")).Append("\",\"clipe\":\"").Append(p.Animacao).Append("\",\"tipo\":\"").Append(tipo)
        .Append("\",\"assento\":\"").Append(string.Join(",", mfs.Select(m => m.name)).Replace("\"", "'")).Append("\",\"quadril\":["); V(sb, hq.position);
      var fw = p.transform.forward; sb.Append("],\"frente\":["); V(sb, fw); sb.Append("],\"raiz\":["); V(sb, p.transform.position);
      sb.Append("],\"assentoNpc\":\"").Append(ass != null ? $"medido={ass.Medido} semSolucao={ass.SemSolucao} dentro={ass.Dentro} bumbum={ass.Bumbum.ToString("0.0000", CI)} valendo={ass.Valendo}" : "sem").Append("\",\"pes\":\"").Append(pesInfo).Append("\",\"P\":[");
      for (int i = 0; i < P.Count; i++) { if (i > 0) sb.Append(','); V(sb, P[i]); }
      sb.Append("],\"T\":[").Append(string.Join(",", T)).Append("],\"R\":[").Append(string.Join(",", R.Select(x => "\"" + x + "\""))).Append("],\"A\":[");
      for (int i = 0; i < A.Count; i++) { if (i > 0) sb.Append(','); V(sb, A[i]); }
      sb.Append("],\"AT\":[").Append(string.Join(",", AT)).Append("]}");
      var arq = PASTA + "sentado_" + tagArq + "_" + p.name.Replace(' ', '_').Replace("/", "_") + "_" + System.DateTime.Now.ToString("HHmmss") + ".json"; System.IO.File.WriteAllText(arq, sb.ToString());
      res.Add($"{p.name} ({tipo}: {A.Count} vért do assento, corpo {P.Count} vért)");
    }
    return res.Count == 0 ? "nenhum sentado a 40 m" : "gravados: " + string.Join("; ", res);
  }
}
