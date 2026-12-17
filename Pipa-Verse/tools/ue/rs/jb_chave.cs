// 25/11/2026 (JOGADOR-BIO): liga/desliga a chave de teste Personagem.NpcAndarNovo em Play. @ARG@ = "1" | "0". Ao sair do Play ela volta ao padrão (false).
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!UnityEngine.Application.isPlaying) return "fora do Play";
    PipaVerse.Personagem.NpcAndarNovo = ARG == "1";
    return "NpcAndarNovo=" + PipaVerse.Personagem.NpcAndarNovo + " LimitePernasNpc=" + PipaVerse.Avatares.LimitePernasNpc.LigadoNpc;
  }
}
