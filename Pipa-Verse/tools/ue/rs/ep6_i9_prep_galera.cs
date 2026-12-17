// 04/12/2026 (ep. 6, pedido do Eduardo): variante do prep que leva o jogador para o MEIO DA GALERA empinando (o lugar com mais crianças
// num raio de 35 m, preferindo o Bairro_Arena) e faz todas a até 70 m soltarem a pipa por 300 s.
// 29/10/2026 (item 9): teste em PLAY do corte no Rélo — pipa cortada embolada na linha de quem ganhou, aparar e o "plim".
// Nada grava (rodar com sem_gravar). ARG:
//   prep      — mundo livre, jogador na Praça do Vento, solta a pipa
//   piloto    — o piloto de teste (IA do Rival) leva a pipa do jogador para cima da linha da criança mais perto (linha do jogador 5× mais forte)
//   estado    — estado do corte/embolada/aparar, medições (nó × linha do vencedor, corda, rabiola presa) e o plim
//   olhar     — câmera do jogo olhando a pipa embolada (só yaw/pitch/fov da câmera do jogo; nada de câmera nova)
//   recolher  — desliga o piloto e recolhe a linha (como o F)
//   fim       — desliga o piloto, fov 60, força normal da linha
using UnityEngine; using System.Reflection; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string ARG = "prep"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  static object G(object o, string n) => o?.GetType().GetField(n, F)?.GetValue(o);
  static float DistLinha(PipaVerse.Pipa w, Vector3 p) {
    var pts = (Vector3[])G(w, "linePts"); float best = 1e9f;
    for (int i = 0; i + 1 < pts.Length; i++) { var a = pts[i]; var ab = pts[i + 1] - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-8f, ab.sqrMagnitude)); best = Mathf.Min(best, Vector3.Distance(p, a + ab * t)); }
    return best;
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var sb = new StringBuilder();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var mis = Object.FindFirstObjectByType<PipaVerse.Demo.Missao>();
    var p = mis.pipaJogador;
    var lista = ((System.Collections.IEnumerable)G(mis, "praca_"))?.Cast<object>().ToList() ?? new List<object>();
    var kites = lista.Select(e => (e, k: (PipaVerse.Pipa)G(e, "kite"), g: (int)G(e, "grupo"), nome: (string)G(e, "nome"))).Where(x => x.k != null).ToList();
    if (ARG == "prep") {
      PipaVerse.Demo.EstadoDemo.SemGravar = true;   // o protocolo já rodou sem_gravar.cs; garante a trava do save no runtime
      if (mis.fase != PipaVerse.Demo.Missao.Fase.Livre) mis.IniciarLivre();
      // 30/10: lugar aberto perto da Praça do Vento — o céu a favor do vento sem fio/poste/telhado (raios em leque até 60 m)
      var vt = (PipaVerse.Vento)G(j, "vento"); var dvw = vt != null ? vt.DirecaoBase() : Vector3.forward;
      var gos = lista.Select(e => G(e, "go") as GameObject).Where(g => g != null).ToList();
      var ar = GameObject.Find("ReeloCityBairros/Bairro_Arena"); Bounds ba = new Bounds(); bool temAr = false;
      if (ar != null) foreach (var rr in ar.GetComponentsInChildren<Renderer>()) { if (!temAr) { ba = rr.bounds; temAr = true; } else ba.Encapsulate(rr.bounds); }
      Vector3 cen = new Vector3(775f, 0f, 46f); int mx = -1;
      foreach (var g0 in gos) { var q = g0.transform.position; int n = gos.Count(o => (o.transform.position - q).sqrMagnitude < 35f * 35f);
        if (temAr && ba.Contains(new Vector3(q.x, ba.center.y, q.z))) n += 1000; if (n > mx) { mx = n; cen = q; } }
      int vizinhos = mx % 1000; sb.Append($"galera: {vizinhos} crianças a 35 m de {cen} (arena {(mx >= 1000 ? "sim" : "não")}); ");
      j.StartCoroutine(SoltarTodas(lista.Where(e => G(e, "go") is GameObject gg && (gg.transform.position - cen).sqrMagnitude < 70f * 70f).Select(e => G(e, "bot") as PipaVerse.Rival).Where(b => b != null).ToList()));
      Vector3 alvo = cen; int melhor = int.MaxValue;
      for (int gx = -4; gx <= 4; gx++) for (int gz = -4; gz <= 4; gz++) {
        var c = new Vector3(cen.x + gx * 4f, cen.y + 60f, cen.z + gz * 4f);
        if (!Physics.Raycast(c, Vector3.down, out var hc, 100f, PipaVerse.Tri.MascaraCenario)) continue;
        if (Vector3.Angle(hc.normal, Vector3.up) > 10f) continue;
        var pe = hc.point + Vector3.up * 1.4f; int bate = 0;
        for (int a1 = -2; a1 <= 2; a1++) for (int e1 = 1; e1 <= 4; e1++) {
          var d = Quaternion.AngleAxis(a1 * 15f, Vector3.up) * (dvw * Mathf.Cos(e1 * 15f * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(e1 * 15f * Mathf.Deg2Rad));
          if (Physics.Raycast(pe, d.normalized, 60f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) bate++; }
        if (bate < melhor) { melhor = bate; alvo = hc.point + Vector3.up * 0.05f; }
      }
      jog.Teleportar(alvo); jog.Virar(PipaVerse.Tri.YawDe(dvw));
      sb.Append($"lugar aberto: {melhor}/20 raios do céu batem em algo; ");
      if (p.InWorld) p.Sumir();   // a pipa sai depois do teleporte (ARG piloto), senão a linha estica até o lugar antigo
      return sb + $"livre; jogador em {alvo}; pipa {p.state}; fase {mis.fase}; {kites.Count} crianças";
    }
    if (ARG == "piloto") {
      PipaVerse.Pipa alvo = null; float md = 1e9f; string nome = "";
      foreach (var x in kites) { if (!x.k.Active || x.k.lineLength < 15f) continue; float d = Vector3.Distance(x.k.position, p.position); if (d < md) { md = d; alvo = x.k; nome = x.nome; } }
      if (alvo == null) return "nenhuma pipa de criança no ar";
      if (p.state == PipaVerse.EstadoPipa.Guardada || p.state == PipaVerse.EstadoPipa.Perdida) { if (p.state == PipaVerse.EstadoPipa.Perdida) p.Pegar(); p.Lancar(jog.PosicaoMao()); j.GetType().GetField("empinando", F).SetValue(j, true); }
      p.lineStrength = 5f;   // só no teste: quem ganha é o jogador
      PipaVerse.Jogo.AlvoPilotoTeste = alvo; PipaVerse.Jogo.PilotoTeste = true; PipaVerse.Jogo.PuxarTeste = null; PipaVerse.Jogo.SoltarTeste = null;
      return $"piloto contra {nome} ({alvo.ModeloAtual}) a {md:0} m; pipa do jogador {p.state} linha {p.lineLength:0} m";
    }
    if (ARG == "recolher") { PipaVerse.Jogo.PilotoTeste = false; p.Recolher(); return $"recolhendo: linha {p.lineLength:0.0} m, emboladas {p.QuantasEmboladas}"; }
    if (ARG == "fim") { PipaVerse.Jogo.PilotoTeste = false; PipaVerse.Jogo.AlvoPilotoTeste = null; p.lineStrength = 1f; if (Camera.main) Camera.main.fieldOfView = 60f; return "fim do teste (piloto off, fov 60)"; }
    var emb = kites.Where(x => x.k.Embolada).ToList();
    if (ARG == "olhar") {
      var cam = Camera.main; Vector3 foco;
      if (emb.Count > 0) foco = emb[0].k.position; else if (p.Embolada) foco = p.position; else return "nenhuma embolada";
      var rig = G(j, "rig"); var dv = foco - cam.transform.position;
      rig.GetType().GetField("yaw", F).SetValue(rig, Mathf.Atan2(dv.x, -dv.z));
      rig.GetType().GetField("pitch", F).SetValue(rig, Mathf.Asin(Mathf.Clamp(dv.normalized.y, -1f, 1f)));
      cam.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(4f / dv.magnitude) * Mathf.Rad2Deg, 4f, 60f);
      return $"olhando a embolada a {dv.magnitude:0} m, fov {cam.fieldOfView:0.0}";
    }
    // estado
    sb.AppendLine($"t={Time.time:0.0} fase={mis.fase} pipa do jogador {p.state} linha {p.lineLength:0.0} m desgaste {p.lineWear:0.00}; emboladas na linha dele: {p.QuantasEmboladas}; piloto {PipaVerse.Jogo.PilotoTeste}");
    sb.AppendLine($"plim: {PipaVerse.Audio.SomPlim.Toques} toques (último t={PipaVerse.Audio.SomPlim.UltimoToque:0.0}); clipe {PipaVerse.Audio.SomPlim.Clip.length:0.00} s {PipaVerse.Audio.SomPlim.Clip.frequency} Hz; pipas aparadas {PipaVerse.Jogo.PipasAparadas}");
    var est = G(j, "estado") as PipaVerse.Demo.EstadoDemo;
    if (est != null) { var ap = est.equip.itens.Where(i => i.origem == "aparada").ToList(); sb.AppendLine($"no equipamento: {ap.Count} pipa(s) aparada(s): " + string.Join(", ", ap.Select(i => $"{i.nome} [{i.local}]"))); }
    foreach (var x in emb.Concat(p.Embolada ? new[] { (e: (object)null, k: p, g: -1, nome: "JOGADOR") } : new (object e, PipaVerse.Pipa k, int g, string nome)[0])) {
      var w = x.k.EmboladaEm; var no = w.PontoNaLinha((float)G(x.k, "emboladaFracao"), out var tg);
      float corda = (float)G(x.k, "emboladaCorda"); var km = (Transform)G(x.k, "kiteMesh");
      var fis = PipasModelos(x.k);
      string cauda = x.k.tail ? "rabiola de laços" : fis != null && fis.Presa ? "cauda do modelo (CaudaFisica presa)" : "resto da própria linha";
      float dNoLinha = DistLinha(w, no), dPipaNo = Vector3.Distance(x.k.position, no), dMao = Vector3.Distance(no, w.Ancora);
      sb.AppendLine($"  {x.nome} ({x.k.ModeloAtual}) embolada na linha de {w.owner}: fração {(float)G(x.k, "emboladaFracao"):0.00}, nó {dNoLinha * 1000f:0} mm da linha, pipa {dPipaNo:0.00} m do nó (corda {corda:0.00} m), nó a {dMao:0.0} m da mão; presa por {cauda}; altura {x.k.position.y:0.0} m; t {(float)G(x.k, "emboladaT"):0.0} s");
      if (x.k.tail) { var rab = G(x.k, "rabiola"); var pts = (Vector3[])G(rab, "points"); int pi = (int)G(rab, "presoIdx"); if (pi > 0) sb.AppendLine($"    rabiola: ponto {pi} a {Vector3.Distance(pts[pi], no) * 1000f:0} mm do nó; trecho 1 a {Vector3.Distance(pts[0], pts[1]):0.000} m (0,300)"); }
    }
    foreach (var x in kites.Where(x => x.k.state == PipaVerse.EstadoPipa.Cortada && !x.k.Embolada)) sb.AppendLine($"  {x.nome}: cortada solta no vento");
    return sb.ToString();
  }
  static PipaVerse.CaudaFisica PipasModelos(PipaVerse.Pipa k) { var km = (Transform)G(k, "kiteMesh"); return km != null ? km.GetComponentInChildren<PipaVerse.CaudaFisica>(true) : null; }
  static System.Collections.IEnumerator SoltarTodas(List<PipaVerse.Rival> bs) { var fi = typeof(PipaVerse.Rival).GetField("esperarCeu", F);
    for (float t = 0; t < 300f; t += 0.25f) { foreach (var b in bs) fi?.SetValue(b, false); yield return new WaitForSeconds(0.25f); } }
}
