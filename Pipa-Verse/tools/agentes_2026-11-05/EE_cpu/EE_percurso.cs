// agente EE 05/11: começa o percurso curto (Vila do Alto -> Centro e volta) no Play do editor; SemGravar ligado pelo próprio percurso
public static class Script { public static string Run() { if (!UnityEngine.Application.isPlaying) return "fora do Play";
  PipaVerse.Demo.EstadoDemo.SemGravar = true; PipaVerse.PercursoTeste.Comecar(true);
  return "percurso curto começou; cena " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " q=" + UnityEngine.QualitySettings.names[UnityEngine.QualitySettings.GetQualityLevel()] + " tela " + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height; } }
