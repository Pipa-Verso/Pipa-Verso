using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  AssetDatabase.Refresh();
  var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); bool ok = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c); return "salva: " + ok + " " + c.path;
} }
