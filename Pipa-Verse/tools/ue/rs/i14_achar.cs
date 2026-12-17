using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s); sb.Append($"cena {sc.name} carregada={sc.isLoaded}; raízes: {string.Join(",", sc.GetRootGameObjects().Select(g => g.name).Take(40))}\n");
    foreach (var g in sc.GetRootGameObjects()) foreach (var t in g.GetComponentsInChildren<Transform>(true)) if (t.name == "Interior_barbearia") sb.Append("  achei " + string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name)) + "\n"); }
  return sb.ToString(); } }
