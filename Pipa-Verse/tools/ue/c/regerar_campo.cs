using UnityEngine;
public static class Script {
  public static string Run() {
    // base do piso do campo (obj12) é 3,02: relevo absoluto entre 3,005 e 3,025 -> H em (-0,015, 0,005), abaixo do plano das linhas (3,03) e acima da pedra (3,00)
    var b = PipaVerse.Editor.ChaoIrregular.Regerar("grama_obj12", new Vector2(-0.015f, 0.005f));
    UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    return b;
  }
}
