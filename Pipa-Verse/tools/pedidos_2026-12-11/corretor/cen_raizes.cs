using UnityEngine; using System.Linq; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  for (int i=0;i<SceneManager.sceneCount;i++){ var s=SceneManager.GetSceneAt(i); sb.Append("CENA "+s.path+" | ");
   foreach (var r in s.GetRootGameObjects()) { sb.Append(r.name+"["+r.transform.childCount+(r.activeSelf?"":" OFF")+"]: ");
     foreach (Transform c in r.transform) sb.Append(c.name+"("+c.childCount+(c.gameObject.activeSelf?"":" off")+") ");
     sb.Append(" || "); } }
  return sb.ToString(); } }
