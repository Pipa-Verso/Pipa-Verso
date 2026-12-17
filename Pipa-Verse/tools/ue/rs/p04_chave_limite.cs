// 26/11/2026 (P04 SOLA DO APOIO, ordem do coordenador): liga/desliga o limitador de juntas dos NPCs SÓ nesta sessão de Play, para medir a
// sola com e sem ele no mesmo lugar. "@ARG@" = "0" | "1". Não grava nada em arquivo.
using UnityEngine; using UnityEditor;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    bool antes = PipaVerse.Avatares.LimitePernasNpc.LigadoNpc; PipaVerse.Avatares.LimitePernasNpc.LigadoNpc = ARG.Trim() == "1";
    return "LimitePernasNpc.LigadoNpc " + antes + " -> " + PipaVerse.Avatares.LimitePernasNpc.LigadoNpc;
  }
}
