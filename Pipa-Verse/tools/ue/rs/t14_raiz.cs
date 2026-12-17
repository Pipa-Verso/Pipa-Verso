using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var r = new System.Text.StringBuilder($"play={Application.isPlaying} cena={s.path} n={UnityEngine.SceneManagement.SceneManager.sceneCount}\n");
  for (int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){ var sc=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); r.Append(sc.path+" loaded="+sc.isLoaded+"\n");
   if(sc.isLoaded) foreach(var g in sc.GetRootGameObjects()) r.Append("  "+g.name+" ch="+g.transform.childCount+" pos="+g.transform.position+"\n"); }
  return r.ToString(); } }
