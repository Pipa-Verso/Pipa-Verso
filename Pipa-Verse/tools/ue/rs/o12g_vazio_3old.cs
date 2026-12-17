// O12G — apaga a raiz VAZIA "Predio_3_old_residential_building_4k" (só Transform, sem filho: sobra de prédio já tirado antes) e grava.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "Predio_3_old_residential_building_4k" && t.childCount == 0 && t.GetComponents<Component>().Length == 1).ToList();
    foreach (var t in ts) Object.DestroyImmediate(t.gameObject);
    var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(c);
    return $"apagadas {ts.Count}; gravada={EditorSceneManager.SaveScene(c)}";
  }
}
