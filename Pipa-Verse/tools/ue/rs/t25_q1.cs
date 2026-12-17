using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  sb.Append($"play={EditorApplication.isPlaying} ");
  for (int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){ var s=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); sb.Append($"[{s.name} loaded={s.isLoaded} roots={s.rootCount}] ");
    if(s.isLoaded) foreach(var r in s.GetRootGameObjects()) sb.Append(r.name+"("+r.transform.childCount+") "); }
  return sb.ToString();
} }
