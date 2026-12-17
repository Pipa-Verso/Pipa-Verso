using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) { var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); s += sc.path + " loaded=" + sc.isLoaded + " roots=" + string.Join(",", sc.isLoaded ? sc.GetRootGameObjects().Select(g => g.name).Take(30) : new string[0]) + "\n"; }
  return s;
} }
