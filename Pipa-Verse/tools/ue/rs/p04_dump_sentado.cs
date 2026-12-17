// 25/11/2026 (P04_V5, item único: NPC SENTADO DENTRO DO BANCO/CADEIRA). Grava para a reprodução FORA do Unity, de cada NPC sentado (clipe
// "sentado*") a até 40 m do jogador: a malha REAL do corpo assada no quadro (todas as peles visíveis, mundo), os triângulos, a REGIÃO de cada
// vértice (osso dominante, peles Genies "<Osso>Bind": mao, antebraco, braco, coxa, quadril, canela, pe, tronco, cabeca) e a malha do assento no
// mundo (a mesma escolha do censo: prop "banquinho" do Morador, senão os objetos sob o quadril), mais quadril, frente e o estado do AssentoNpc.
// Saída: medidas/sentado_<tag>.json (P/T/R do corpo, A/AT do assento). @ARG@ = "<tag> [<banco>]" (25/11 V5c: um arquivo por assento,
// sem sobrescrever; com <banco>, só a malha desse banco — o despejo da V5b juntou o Banco_027 com o Banco_passeio_012 vizinho).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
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
  // final7: fase REAL do assento (Morador.seatPhase; null = sentado desde o início)
  static string FaseAssento(Component p) { var m = p.GetComponentInParent<PipaVerse.Morador>(); if (m == null) return "-";
    var f = typeof(PipaVerse.Morador).GetField("seatPhase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
    var v = f != null ? f.GetValue(m) as string : null; return v ?? "sentado"; }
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
      // 25/11 (P04, depois da V5e): o banco é o LUGAR que o próprio NPC está usando (AssentoNpc.Lugar), procurado como o jogo procura
      // (GradeAssento.DoBanco: caixa em volta do lugar, colisor ligado do objeto do setor — o _colisor do núcleo fica desligado desde o P03
      // de 25/11 — e a malha legível do MeshFilter do próprio objeto, ou do visual com o nome sem "_colisor"); sem lugar, sob o quadril
      var assL = (mor != null ? mor.GetComponent<PipaVerse.AssentoNpc>() : null) ?? p.GetComponentInParent<PipaVerse.AssentoNpc>();
      var lugarReal = assL != null ? assL.Lugar : null; string nomeLugar = lugarReal != null ? lugarReal.nome : "-";
      Vector3 centro = lugarReal != null ? lugarReal.pos + Vector3.up * 0.05f : hq.position + Vector3.down * 0.2f;
      Vector3 meia = lugarReal != null ? new Vector3(0.95f, 0.6f, 0.95f) : new Vector3(0.9f, 0.6f, 0.9f);
      if (mfs.Count == 0)
        foreach (var k in Physics.OverlapBox(centro, meia, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) {
          if (!k.enabled) continue;
          if (k.GetComponentInParent<PipaVerse.Morador>() != null || k.GetComponentInParent<PipaVerse.Jogador>() != null) continue;
          var bb = k.bounds; if (bb.size.x > 7f || bb.size.z > 7f || bb.size.y > 2.5f || bb.max.y < p.transform.position.y + 0.12f) continue;
          var mf = k.GetComponent<MeshFilter>();
          if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) { var nm = k.name.EndsWith("_colisor") ? k.name.Substring(0, k.name.Length - 8) : k.name; var vis = GameObject.Find(nm); if (vis != null) mf = vis.GetComponent<MeshFilter>(); }
          if (mf != null && !mfs.Contains(mf)) mfs.Add(mf);
        }
      var args = ARG.Split(' '); string tagArq = args[0], soBanco = args.Length > 1 && args[1].Trim() != "" ? args[1].Trim() : null;   // 25/11 V5c: banco vazio = sem filtro (cadeira)
      // 25/11 V5e: os bancos trocaram as malhas (paredes fantasmas) — o nome exato pode não estar na MeshFilter: aceita o pai com o nome;
      // se nada casar, fica com as malhas sob o quadril (os nomes vão no campo "assento" para conferir)
      if (soBanco != null) { var fx = mfs.Where(mf => mf.name == soBanco || mf.transform.name == soBanco || (mf.transform.parent != null && mf.transform.parent.name == soBanco) || mf.name.StartsWith(soBanco)).ToList(); if (fx.Count > 0) mfs = fx; }
      var A = new List<Vector3>(); var AT = new List<int>();
      foreach (var mf in mfs) { var m = mf.sharedMesh; if (m == null || !m.isReadable) continue; int a0 = A.Count; foreach (var v in m.vertices) A.Add(mf.transform.TransformPoint(v)); foreach (var t in m.triangles) AT.Add(a0 + t); }
      var ass = p.GetComponentInParent<PipaVerse.AssentoNpc>();
      // 25/11 V5b: a subida MEDIDA chega ao corpo? elevação aplicada pelo PesNoChaoNpc e o corte do LimitarSentado (CorrecaoSentado)
      string pesInfo = "sem PesNoChaoNpc"; var pes = p.GetComponentInParent<PipaVerse.Morador>() != null ? p.GetComponentInParent<PipaVerse.Morador>().GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true) : null;
      if (pes == null) pes = an.GetComponentInParent<PipaVerse.Avatares.PesNoChaoNpc>();
      if (pes != null) { var tp = pes.GetType(); var bf = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        pesInfo = string.Join(" ", new[] { "elevacao", "suspenso", "CorrecaoSentado", "SentadosCorrigidos", "ajuste" }.Select(nm => { var f = tp.GetField(nm, bf); var pr = tp.GetProperty(nm, bf); object v = f != null ? f.GetValue(f.IsStatic ? null : pes) : pr != null ? pr.GetValue(pr.GetGetMethod(true).IsStatic ? null : pes) : null; return nm + "=" + (v is float fv ? fv.ToString("0.0000", CI) : v?.ToString() ?? "?"); })); }
      // 25/11 (P04, depois da V5d): Personagem.Animacao guarda o nome PEDIDO; o clipe que toca de verdade é o nomeReal (Resolver/Classificar)
      var fReal = typeof(PipaVerse.Personagem).GetField("nomeReal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
      string real = fReal != null ? (fReal.GetValue(p) as string ?? "-") : "?";
      // 25/11: o rig que toca (Genies montado = npcGenies+humanoideDireto; desmontado = VoltarAoRig, rig antigo) e se o Animator é o visível
      var fHum = typeof(PipaVerse.Personagem).GetField("humanoideDireto", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
      real += $"|genies={p.npcGenies}|direto={(fHum != null ? fHum.GetValue(p) : "?")}|animator={an.name}|ligado={an.enabled}";
      sb.Append("{\"nome\":\"").Append(p.name.Replace("\"", "'")).Append("\",\"clipe\":\"").Append(p.Animacao).Append("\",\"clipe_real\":\"").Append(real).Append("\",\"fase\":\"").Append(FaseAssento(p)).Append("\",\"lugar_real\":\"").Append(nomeLugar.Replace("\"", "'")).Append("\",\"tipo\":\"").Append(tipo)
        .Append("\",\"assento\":\"").Append(string.Join(",", mfs.Select(m => m.name)).Replace("\"", "'")).Append("\",\"quadril\":["); V(sb, hq.position);
      var fw = p.transform.forward; sb.Append("],\"frente\":["); V(sb, fw); sb.Append("],\"raiz\":["); V(sb, p.transform.position);
      sb.Append("],\"assentoNpc\":\"").Append(ass != null ? $"medido={ass.Medido} semSolucao={ass.SemSolucao} dentro={ass.Dentro} bumbum={ass.Bumbum.ToString("0.0000", CI)} valendo={ass.Valendo}" : "sem").Append("\",\"pes\":\"").Append(pesInfo).Append("\",\"P\":[");
      for (int i = 0; i < P.Count; i++) { if (i > 0) sb.Append(','); V(sb, P[i]); }
      sb.Append("],\"T\":[").Append(string.Join(",", T)).Append("],\"R\":[").Append(string.Join(",", R.Select(x => "\"" + x + "\""))).Append("],\"A\":[");
      for (int i = 0; i < A.Count; i++) { if (i > 0) sb.Append(','); V(sb, A[i]); }
      sb.Append("],\"AT\":[").Append(string.Join(",", AT)).Append("]}");
      var arq = PASTA + "sentado_" + tagArq + "_" + p.name.Replace(' ', '_').Replace("/", "_") + "_" + System.DateTime.Now.ToString("HHmmss") + ".json"; System.IO.File.WriteAllText(arq, sb.ToString());
      res.Add($"{p.name} ({tipo}: {A.Count} vért do assento [{string.Join(",", mfs.Select(m => m.name))}], lugar {nomeLugar}, corpo {P.Count} vért)");
    }
    return res.Count == 0 ? "nenhum sentado a 40 m" : "gravados: " + string.Join("; ", res);
  }
}
