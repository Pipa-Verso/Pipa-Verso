using UnityEngine; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); if (!c.name.StartsWith("Perto") && !c.name.StartsWith("Medio") && !c.name.StartsWith("Setor")) s += c.name + (c.isLoaded ? "" : "(nc)") + ", "; }
  var cam = Camera.main; var j = PipaVerse.Jogador.Atual;
  return $"ativa={SceneManager.GetActiveScene().name} cenas={SceneManager.sceneCount} [{s}] menu={PipaVerse.Demo.TelaAbertura.MenuAberto} cobrindo={PipaVerse.Demo.TelaAbertura.CobrindoCidade} cam={(cam ? cam.name + " " + cam.transform.position : "null")} jog={(j ? j.transform.position.ToString() : "null")} timeScale={Time.timeScale} t={Time.time:F0}";
} }
