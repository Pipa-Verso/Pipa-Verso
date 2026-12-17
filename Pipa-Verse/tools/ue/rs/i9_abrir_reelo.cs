public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var c = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
  if (c.isDirty) return "cena com mudança: " + c.path + " (não troquei)";
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity"); return "aberta ReeloCity"; } }
