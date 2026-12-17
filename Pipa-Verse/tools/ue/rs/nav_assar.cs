using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var t = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PipaVerse.EditorTools.NavMeshBairros") ?? a.GetType("PipaVerse.NavMeshBairros") ?? a.GetType("NavMeshBairros")).FirstOrDefault(x => x != null);
  if (t == null) return "sem tipo";
  var r = (string)t.GetMethod("Assar").Invoke(null, null);
  var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c);
  return r + " | cena salva";
} }
