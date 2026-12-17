// 07/12/2026: diagnóstico — a pipa do jogador cai logo após o lançamento? Lança, dá linha 7 s (como pj_teste2), depois nada; loga a cada 0,25 s.
using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  static object Get(object o, string n) { for (var t = o.GetType(); t != null; t = t.BaseType) { var f = t.GetField(n, F); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, F); if (pr != null) return pr.GetValue(o); } return null; }
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-07/combate_pipa/play/diag_voo2.txt";
  static float t0, prox; static Jogo j; static Pipa p; static Jogador jog; static EditorApplication.CallbackFunction cb; static bool lancou;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    PipaVerse.Demo.EstadoDemo.SemGravar = true;
    j = Object.FindFirstObjectByType<Jogo>(); jog = Object.FindFirstObjectByType<Jogador>(); p = (Pipa)Get(j, "pipa");
    if (p.state != EstadoPipa.Guardada) { if (p.state == EstadoPipa.Perdida) p.Pegar(); else p.Guardar(); }
    System.IO.File.WriteAllText(ARQ, $"estado inicial={p.state}\n");
    t0 = Time.time; prox = 0f; lancou = false;
    Jogo.SoltarTeste = null; Jogo.PuxarTeste = null; Jogo.RecolherSegurandoTeste = null;
    if (cb != null) EditorApplication.update -= cb; cb = Passo; EditorApplication.update += cb;
    return "diag instalado";
  }
  static void Passo() {
    if (!Application.isPlaying || p == null) { EditorApplication.update -= cb; cb = null; return; }
    float t = Time.time - t0;
    if (!lancou) { p.Lancar(jog.PosicaoMao()); typeof(Jogo).GetField("empinando", F).SetValue(j, true); lancou = true; }
    
    if (t >= prox) {
      prox += 0.25f;
      var vt = (Vento)Get(p, "windField"); var w = vt != null ? vt.Amostra(p.position) : Vector3.zero;
      var c = Get(j, "controles");
      System.IO.File.AppendAllText(ARQ, $"t={t:0.00} {p.state} alt={p.position.y - jog.transform.position.y:0.0} linha={p.lineLength:0.0} solta={p.linhaSolta:0.00} taut={p.taut:0.00} slack={p.slack} vel={p.velocity} vento={w.magnitude:0.0} heading={Get(p, "heading")} auto={p.automatico} pull={Get(c, "pull")} rel={Get(c, "release")} maos={Get(c, "maosNaLinha")} puxoes={Get(c, "puxoes")} empinando={Get(j, "empinando")} | estabEf={typeof(Pipa).GetProperty("EstabilidadeEf", F).GetValue(p)} estab={p.stability} fracRab={p.FracaoRabiola:0.00} cortesCauda={(p.CaudaModelo != null ? p.CaudaModelo.Cortes : -1)} puxando={p.Puxando} puxaoRestante={Get(p, "puxaoRestante")} tail={p.tail}\n");
    }
    if (t >= 16f) { Jogo.SoltarTeste = null; EditorApplication.update -= cb; cb = null; System.IO.File.AppendAllText(ARQ, "FIM\n"); }
  }
}
