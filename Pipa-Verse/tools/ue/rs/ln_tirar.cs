using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ln = GameObject.Find("ReeloCityBairros/Bairro_LajeNova").transform; var s = "";
  foreach (var n in new[]{"L13","L14","M14","M18","M19"}) {
    var ts = ln.GetComponentsInChildren<Transform>(true).Where(t => t.name == n || t.name.StartsWith(n + "_") || t.name.StartsWith("Predio_" + n) || t.name.StartsWith(n + ".")).ToList();
    var raizes = ts.Where(t => !ts.Contains(t.parent)).ToList();
    foreach (var t in raizes) t.gameObject.SetActive(false);
    s += n + ": " + string.Join(",", raizes.Select(t => t.name + "(" + t.childCount + ")")) + "; ";
  }
  UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ln.gameObject.scene);
  return s;
} }
