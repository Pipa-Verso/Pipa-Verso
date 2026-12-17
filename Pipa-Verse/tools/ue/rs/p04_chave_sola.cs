// 26/11/2026 (P04 SOLA DO APOIO): muda SÓ nesta sessão de Play a distância até a qual a FAIXA inteira da sola vale
// (PesNoChaoNpc.SOLA_PERTO_M; 20 = como está no jogo; 60 = todo NPC medido). "@ARG@" = metros. O jogo relê a cada 0,5 s. Não grava arquivo.
using UnityEngine; using UnityEditor; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    float antes = PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M; PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M = float.Parse(ARG.Trim(), CultureInfo.InvariantCulture);
    return string.Format(CultureInfo.InvariantCulture, "SOLA_PERTO_M {0:F0} -> {1:F0} m", antes, PipaVerse.Avatares.PesNoChaoNpc.SOLA_PERTO_M);
  }
}
