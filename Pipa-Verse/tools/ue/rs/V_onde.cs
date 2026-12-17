// agente V: cena ativa, menu leve aberto, timeScale, SemGravar
public static class Script { public static string Run() {
  return "cena=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " menuLeve=" + PipaVerse.Demo.TelaAbertura.MenuAberto + " timeScale=" + UnityEngine.Time.timeScale + " semGravar=" + (PipaVerse.Demo.EstadoDemo.SemGravar || PipaVerse.Demo.EstadoDemo.SemGravarTeste) + " play=" + UnityEngine.Application.isPlaying;
} }
