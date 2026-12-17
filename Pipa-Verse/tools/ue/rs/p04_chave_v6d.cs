// 26/11/2026 (P04 SOLA DO APOIO v6d): liga/desliga TODAS as chaves da v6d só nesta sessão de Play, para medir antes × agora no mesmo Play.
// "@ARG@" = "0" (como antes da v6d: faixa até 20 m, sem uma-conta-por-quadro, sem contorno, sem descida, sem levantar no degrau) | "1" (v6d).
// Chaves que não existirem no jogo (v6d não aplicada) são ditas no retorno. Não grava arquivo. Zera os contadores para a janela seguinte.
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    bool liga = ARG.Trim() == "1"; var t = typeof(PipaVerse.Avatares.PesNoChaoNpc); string s = "v6d " + (liga ? "LIGADA" : "DESLIGADA") + ":";
    foreach (var n in new[] { "UmaContaPorQuadro", "ContornoDoPe", "DescerNoFinal", "LevantarNoDegrau" }) { var f = t.GetField(n, BindingFlags.Public | BindingFlags.Static); if (f == null) { s += " (sem " + n + ")"; continue; } f.SetValue(null, liga); s += " " + n + "=" + liga; }
    PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = liga ? 60f : 20f; s += " SOLA_PERTO_M=" + (liga ? 60 : 20);
    foreach (var n in new[] { "ContasPuladas", "DescidasFinais", "DegrausLevantados", "SubidasFinais" }) { var f = t.GetField(n, BindingFlags.Public | BindingFlags.Static); if (f == null) continue; s += " | " + n + " até aqui " + f.GetValue(null); f.SetValue(null, 0); }
    return s;
  }
}
