// agente C (setores) 04/11/2026: gera células + atlas + versões distantes na ReeloCity da CÓPIA, sem salvar a cena.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: fora do Play";
    var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if (c.name != "ReeloCity") EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    return PipaVerse.Web.WebSetores.Gerar(false);
  }
}
