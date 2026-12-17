using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var s = ""; for (int i=0;i<SceneManager.sceneCount;i++){ var c=SceneManager.GetSceneAt(i); s+=c.path+" loaded="+c.isLoaded+" dirty="+c.isDirty+" roots="+(c.isLoaded?c.rootCount:0)+"; "; }
  return $"play={EditorApplication.isPlaying} comp={EditorApplication.isCompiling} :: "+s;
}}
