// 26/11/2026 (P04 SOLA DO APOIO): liga/desliga a v6c (chão da rampa extrapolado além dos dois raios do pé) só nesta sessão de Play.
// "@ARG@" = "1" (como está no jogo: SOLA_RAMPA_FORA = 0,75) | "0" (como antes da v6c: o chão fica preso entre os dois raios, SOLA_RAMPA_FORA = 0).
// A v6c não tem chave booleana: o valor é a chave. Não grava arquivo.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var f = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("SOLA_RAMPA_FORA", BindingFlags.Public | BindingFlags.Static); if (f == null) return "o jogo não tem SOLA_RAMPA_FORA (v6c não está aplicada)";
    float antes = (float)f.GetValue(null); f.SetValue(null, ARG.Trim() == "1" ? 0.75f : 0f);
    return string.Format(CultureInfo.InvariantCulture, "v6c {0}: SOLA_RAMPA_FORA {1:F2} -> {2:F2}", ARG.Trim() == "1" ? "LIGADA" : "DESLIGADA", antes, (float)f.GetValue(null));
  }
}
