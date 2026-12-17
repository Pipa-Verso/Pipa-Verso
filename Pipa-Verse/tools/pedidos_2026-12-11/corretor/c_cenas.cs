using UnityEngine; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  string s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.path + (c.isLoaded?"":"(nl)") + " | "; }
  var bs = UnityEditor.EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path);
  return s + " BUILD: " + string.Join(", ", bs.Take(8)); } }
