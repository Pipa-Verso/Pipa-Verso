// P05: abre a cena fonte ReeloCity.unity (sozinha) fora do Play, sem gravar nada. Recusa se houver cena suja.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    for (int i = 0; i < SceneManager.sceneCount; i++) if (SceneManager.GetSceneAt(i).isDirty) return "ERRO: cena suja aberta: " + SceneManager.GetSceneAt(i).name;
    var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
    return $"aberta {c.name} raizes={c.rootCount}";
  }
}
