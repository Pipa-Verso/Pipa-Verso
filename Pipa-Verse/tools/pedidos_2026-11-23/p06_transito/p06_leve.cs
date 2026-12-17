// P06 (24/11/2026) — Play leve para a regressão do trânsito (base: t26_play_leve.cs do T26 b20). Só vale para a sessão de Play.
// Faz: StreamingSetores.Nivel = 0 (sem anel longe; menos memória) e desliga a multidão (MultidaoCidade/MultidaoGenies).
// NÃO desliga o TrafegoCidade (é o que se mede) nem os estacionados (contam na vista). Chamar depois de entrar na cidade.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  static readonly string[] DESLIGAR = { "MultidaoCidade", "MultidaoGenies" };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO: fora do Play";
    if (Object.FindFirstObjectByType<PipaVerse.Jogo>() == null) return "ERRO: sem o Jogo da cidade";
    int antes = PipaVerse.Mundo.StreamingSetores.Nivel; PipaVerse.Mundo.StreamingSetores.Nivel = 0; int n = 0;
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
      if (mb != null && mb.enabled && DESLIGAR.Contains(mb.GetType().Name)) { mb.enabled = false; n++; }
    return $"leve: nivel {antes}->0, multidao desligada {n}, reservado {UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / (1024L * 1024L)} MB";
  }
}
