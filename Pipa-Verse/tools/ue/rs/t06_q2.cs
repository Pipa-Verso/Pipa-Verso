using UnityEngine; using UnityEditor; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  for (int i=0;i<SceneManager.sceneCount;i++){ var c=SceneManager.GetSceneAt(i); s+=$"\nCENA {c.path} loaded={c.isLoaded}";
    if(c.isLoaded) foreach(var r in c.GetRootGameObjects()) s+=$"\n  {r.name} filhos={r.transform.childCount} ativo={r.activeSelf}"; }
  return s; } }
