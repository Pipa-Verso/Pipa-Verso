// 25/11/2026 (P04_V5, só o sentar): UM morador por vez num assento. ir_rejeitado Banco_bosque =
//   "ir <Tipo>"            jogador vai para 5 m à frente do lugar livre de banco desse tipo (Banco, Banco_passeio, Banco_alameda, Banco_bosque,
//                          Banco_palco) mais perto de onde ele está; o lugar fica guardado (SessionState)
//   "mandar [nome]"        o morador "nome" (ou o AgendaNpc ativo mais perto do lugar) é posto a 2 m da chegada e mandado sentar (t29_banco5.Mandar)
//   "conferir"             devolve o clipe do morador mandado e a distância do quadril ao ponto de sentar (sentado = clipe "sentado*" e < 0,25 m)
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "ir_rejeitado Banco_bosque";
  [System.Serializable] public class Banco { public string nome; public float bx, bz, fx, fz, topo, comp, fundo; public float @base; public float basey => @base; }
  [System.Serializable] public class Tab { public Banco[] bancos; }
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  static System.Type tAg = typeof(PipaVerse.AgendaNpc);
  static FieldInfo fFase = tAg.GetField("fase", BF), fAtv = tAg.GetField("atv", BF), fTFim = tAg.GetField("tFim", BF), fTFase = tAg.GetField("tFase", BF), fLugar = tAg.GetField("lugar", BF);
  static string Tipo(string nome) => nome.TrimEnd('0','1','2','3','4','5','6','7','8','9').TrimEnd('_');
  static PipaVerse.LugaresCidade.Lugar Lugar() {
    var lc = PipaVerse.LugaresCidade.Instancia; var k = SessionState.GetString("p04_su_lugar", ""); if (lc == null || k == "") return null;
    return lc.lugares.FirstOrDefault(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Banco && (l.nome + "@" + l.pos.ToString("F2")) == k);
  }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var lc = PipaVerse.LugaresCidade.Instancia; if (lc == null || !lc.Pronto) return "LugaresCidade não pronto";
    var a = ARG.Split(new[] { ' ' }, 2); var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    if (a[0] == "ir") {
      var l = lc.lugares.Where(x => x.tipo == PipaVerse.LugaresCidade.Tipo.Banco && x.ocupado == 0 && Tipo(x.nome) == a[1]).OrderBy(x => (x.pos - pj).sqrMagnitude).FirstOrDefault();
      if (l == null) return "nenhum lugar livre do tipo " + a[1];
      SessionState.SetString("p04_su_lugar", l.nome + "@" + l.pos.ToString("F2"));
      var p = l.chegada + l.olhar * 4f; if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position; j.Teleportar(p);
      return $"jogador em {p:F1} diante de {l.nome} ({Tipo(l.nome)}) assento {l.pos:F2} altura {l.alturaAssento:F3}";
    }
    if (a[0] == "ir_rejeitado") {
      // 25/11 (V5): tipo cujos lugares o jogo REJEITA (bosque: assento 0,57 m > 0,52) — monta o lugar do banco medido mais perto (bancos_cidade.json:
      // borda bx,bz no topo, frente fx,fz), quadril 0,187 m atrás da borda, chegada 0,45 m à frente no NavMesh; põe na lista do jogo para o AgendaNpc
      var txt = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Resources/bancos_cidade.json").TrimStart('﻿');
      var lista = new System.Collections.Generic.List<Banco>(); var ci = System.Globalization.CultureInfo.InvariantCulture;
      foreach (System.Text.RegularExpressions.Match mm in System.Text.RegularExpressions.Regex.Matches(txt, @"\{[^{}]*""nome""[^{}]*\}")) {
        string S(string k) { var r = System.Text.RegularExpressions.Regex.Match(mm.Value, "\"" + k + @"""\s*:\s*""?([^,""}]+)"); return r.Success ? r.Groups[1].Value : "0"; }
        float F(string k) => float.Parse(S(k), ci);
        lista.Add(new Banco { nome = S("nome"), bx = F("bx"), bz = F("bz"), fx = F("fx"), fz = F("fz"), topo = F("topo"), comp = F("comp"), fundo = F("fundo"), @base = F("base") });
      }
      if (lista.Count == 0) return "bancos_cidade.json sem bancos";
      var b = lista.Where(x => Tipo(x.nome) == a[1]).OrderBy(x => (new Vector3(x.bx, pj.y, x.bz) - pj).sqrMagnitude).FirstOrDefault();
      if (b == null) return "nenhum banco medido do tipo " + a[1];
      var fr = new Vector3(b.fx, 0, b.fz).normalized; var borda = new Vector3(b.bx, b.topo, b.bz);
      var ch = new Vector3(b.bx, b.basey, b.bz) + fr * 0.45f; if (UnityEngine.AI.NavMesh.SamplePosition(ch, out var hc, 1f, UnityEngine.AI.NavMesh.AllAreas)) ch = hc.position;
      var l = new PipaVerse.LugaresCidade.Lugar { tipo = PipaVerse.LugaresCidade.Tipo.Banco, pos = borda - fr * 0.187f, olhar = fr, chegada = ch, nome = b.nome, borda = borda, alturaAssento = b.topo, encosto = b.fundo };
      lc.lugares.Add(l); SessionState.SetString("p04_su_lugar", l.nome + "@" + l.pos.ToString("F2"));
      var p = ch + fr * 4f; if (UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 4f, UnityEngine.AI.NavMesh.AllAreas)) p = h.position; j.Teleportar(p);
      return $"lugar REJEITADO pelo jogo montado: {b.nome} assento {l.pos:F2} topo {b.topo:F3} (base {b.basey:F3}: {(b.topo - b.basey):F3} m acima da base) chegada {ch:F2}; jogador em {p:F1}";
    }
    var lg = Lugar(); if (lg == null) return "sem lugar guardado (rode 'ir <Tipo>' antes)";
    if (a[0] == "mandar") {
      var ags = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None);
      PipaVerse.AgendaNpc ag = a.Length > 1 && a[1] != "*" ? ags.FirstOrDefault(x => x.name.Replace("(Clone)", "").Trim() == a[1])
        : ags.Where(x => x.isActiveAndEnabled && x.GetComponent<PipaVerse.GTA4.OcupanteCenario>() == null && x.GetComponent<PipaVerse.Morador>() != null)
             .OrderBy(x => (x.transform.position - lg.pos).sqrMagnitude).FirstOrDefault();
      // 25/11 (V5, ordem do coordenador): nome não achado -> o morador ativo mais perto do assento (ele é trazido para 2 m da chegada abaixo)
      if (ag == null) ag = ags.Where(x => x.isActiveAndEnabled && x.GetComponent<PipaVerse.GTA4.OcupanteCenario>() == null && x.GetComponent<PipaVerse.Morador>() != null && x.GetComponentInChildren<PipaVerse.Personagem>() != null)
                              .OrderBy(x => (x.transform.position - lg.pos).sqrMagnitude).FirstOrDefault();
      if (ag == null) return "morador não achado";
      if (!ag.gameObject.activeSelf) ag.gameObject.SetActive(true); ag.enabled = true;
      var oc = ag.GetComponent<PipaVerse.GTA4.OcupanteCenario>(); if (oc != null) { try { oc.Encerrar(true); } catch { } Object.Destroy(oc); }
      var nav = ag.GetComponent<PipaVerse.NavegacaoNpc>(); var m = ag.GetComponent<PipaVerse.Morador>(); if (nav == null || m == null) return "sem NavegacaoNpc/Morador";
      var perto = lg.chegada + lg.olhar * 2f; if (UnityEngine.AI.NavMesh.SamplePosition(perto, out var h2, 3f, UnityEngine.AI.NavMesh.AllAreas)) perto = h2.position;
      nav.Suspender(true); m.Reposicionar(perto, PipaVerse.Tri.YawDe(-lg.olhar)); nav.Suspender(false);
      var fl = (PipaVerse.LugaresCidade.Lugar)fLugar.GetValue(ag); if (fl != null) fl.ocupado = Mathf.Max(0, fl.ocupado - 1);
      fLugar.SetValue(ag, lg); lg.ocupado++;
      fAtv.SetValue(ag, System.Enum.Parse(fAtv.FieldType, "Sentar")); fFase.SetValue(ag, System.Enum.Parse(fFase.FieldType, "Indo")); fTFase.SetValue(ag, 0f);
      if (fTFim != null && fTFim.FieldType == typeof(float)) fTFim.SetValue(ag, Time.time + 600f);
      nav.IrPara(lg.chegada); SessionState.SetString("p04_su_mor", ag.name);
      return $"{ag.name} mandado sentar em {lg.nome}";
    }
    if (a[0] == "conferir") {
      var nome = SessionState.GetString("p04_su_mor", ""); var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == nome);
      if (ag == null) return "SENTADO=False (morador sumiu)";
      var p = ag.GetComponentInChildren<PipaVerse.Personagem>(); var an = p != null ? p.Animator : null; var hq = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null;
      string clipe = p != null ? p.Animacao ?? "-" : "-"; float d = hq != null ? Vector3.Distance(new Vector3(hq.position.x, 0, hq.position.z), new Vector3(lg.pos.x, 0, lg.pos.z)) : -1f;
      bool ok = clipe.StartsWith("sentado") && d >= 0f && d < 0.25f;
      return $"SENTADO={ok} {nome} clipe {clipe} quadril a {d:0.00} m (horizontal) do ponto de {lg.nome} fase {fFase.GetValue(ag)}";
    }
    return "comando?";
  }
}
