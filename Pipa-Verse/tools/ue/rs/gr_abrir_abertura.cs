public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var cena = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
  if (cena.isDirty) return "cena aberta tem mudança não salva: " + cena.path + " (não troquei)";
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity");
  return "aberta Abertura"; } }
