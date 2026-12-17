// P04: quantos Jogador/Jogo existem e onde (diagnóstico da câmera parada)
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    foreach (var j in Object.FindObjectsByType<PipaVerse.Jogador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) sb.AppendLine($"Jogador {j.name} ativo={j.isActiveAndEnabled} {j.transform.position:F1} raiz={j.transform.root.name}");
    foreach (var g in Object.FindObjectsByType<PipaVerse.Jogo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      var f = typeof(PipaVerse.Jogo).GetField("jogador", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
      var jj = f != null ? f.GetValue(g) as PipaVerse.Jogador : null;
      sb.AppendLine($"Jogo {g.name} ativo={g.isActiveAndEnabled} enabled={g.enabled} jogador={(jj != null ? jj.transform.position.ToString("F1") : "?")} timeScale={Time.timeScale} paused={EditorApplication.isPaused}");
    }
    return sb.ToString();
  }
}
