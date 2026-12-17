// P09: volta para a cena Abertura (fora do Play, sem gravar nada) e reimporta os assets mudados no disco
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var c = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
  if (c.isDirty) return "cena com mudança: " + c.path + " (não troquei)";
  UnityEditor.AssetDatabase.Refresh();
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity"); return "aberta Abertura"; } }
