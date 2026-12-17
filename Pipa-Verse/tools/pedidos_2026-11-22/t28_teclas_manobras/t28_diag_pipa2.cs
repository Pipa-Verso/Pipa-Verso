// T28: diagnóstico — Lancar pelo código e anota cada troca de estado da pipa do jogador (quadro a quadro, 3 s)
using UnityEngine; using System.Collections; using System.Reflection; using System.Text;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() { var jg = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.StartCoroutine(R(jg, j)); return "ok"; }
  static object G(object o, string n) { var f = o.GetType().GetField(n, F); return f?.GetValue(o); }
  static IEnumerator R(PipaVerse.Jogo jg, PipaVerse.Jogador j) {
    var sb = new StringBuilder(); var pipa = (PipaVerse.Pipa)G(jg, "pipa");
    sb.AppendLine($"pos {j.Posicao:F1} interior={G(jg, "interiorAtual")} estado {pipa.state}");
    pipa.Lancar(j.PosicaoMao()); jg.GetType().GetField("empinando", F).SetValue(jg, true);
    var ant = pipa.state; sb.AppendLine($"q0 {ant}");
    for (int q = 1; q < 200; q++) { yield return null; if (pipa.state != ant) { sb.AppendLine($"q{q} {ant} → {pipa.state} linha {pipa.lineLength:0.0} dist mão {Vector3.Distance(pipa.position, j.PosicaoMao()):0.00} empinando={G(jg, "empinando")} recolhendoPeloF={G(jg, "recolhendoPeloF")} interior={G(jg, "interiorAtual")}"); ant = pipa.state; } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-22/t28_teclas_manobras/diag_pipa2.txt", sb.ToString());
  }
}
