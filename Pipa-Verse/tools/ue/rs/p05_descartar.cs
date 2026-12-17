// P05 (24/11): DESCARTA as mudanças não gravadas da fonte (abre a Abertura sem salvar). Usado pela guarda de memória do p05_fonte.sh.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);   // não salva a cena suja
    return "descartado; aberta " + c.name;
  }
}
