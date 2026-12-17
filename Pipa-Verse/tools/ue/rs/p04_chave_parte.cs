// 26/11/2026 (P04 SOLA DO APOIO v6e): liga UMA parte da v6e (ou nenhuma, ou todas) só nesta sessão de Play. "@ARG@" = base | A | B | C | D | E | F | G | todas.   (F = LimiteBracosNpc, no LimitePernasNpc; G = PernaSobeNaBorda)
//   A = faixa inteira da sola para todos (SOLA_PERTO_M 60; senão 20)      B = UmaContaPorQuadro      C = DescerNoFinal
//   D = ContornoDoPe (lateral do calçado, só deitado/caído)                E = LevantarNoDegrau
// Diz e zera os contadores do jogo (contas puladas, descidas, degraus, subidas finais). Chave que não existir no jogo é dita. Não grava arquivo.
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    string p = ARG.Trim(); bool todas = p == "todas"; var t = typeof(PipaVerse.Avatares.PesNoChaoNpc); string s = "parte " + p + ":";
    foreach (var kv in new[] { ("B", "UmaContaPorQuadro"), ("C", "DescerNoFinal"), ("D", "ContornoDoPe"), ("E", "LevantarNoDegrau"), ("G", "PernaSobeNaBorda") }) {
      var f = t.GetField(kv.Item2, BindingFlags.Public | BindingFlags.Static); if (f == null) { s += " (sem " + kv.Item2 + ")"; continue; } bool v = todas || p == kv.Item1; f.SetValue(null, v); s += " " + kv.Item2 + "=" + v; }
    PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = (todas || p == "A") ? 60f : 20f; s += " SOLA_PERTO_M=" + PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M.ToString("F0");
    { var tl = typeof(PipaVerse.Avatares.LimitePernasNpc); var ff = tl.GetField("LimiteBracosNpc", BindingFlags.Public | BindingFlags.Static); if (ff == null) s += " (sem LimiteBracosNpc)"; else { ff.SetValue(null, todas || p == "F"); s += " LimiteBracosNpc=" + (todas || p == "F"); }
      var fc = tl.GetField("CorrecoesOmbroAbd", BindingFlags.Public | BindingFlags.Static); if (fc != null) { s += " | CorrecoesOmbroAbd até aqui " + fc.GetValue(null); fc.SetValue(null, 0); } }
    foreach (var n in new[] { "ContasPuladas", "DescidasFinais", "DegrausLevantados", "SubidasFinais", "PernasSubidasNaBorda" }) { var f = t.GetField(n, BindingFlags.Public | BindingFlags.Static); if (f == null) continue; s += " | " + n + " até aqui " + f.GetValue(null); f.SetValue(null, 0); }
    return s;
  }
}
