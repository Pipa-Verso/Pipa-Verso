public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play: não fecho";
  for (int i = 0; i < UnityEditor.SceneManagement.EditorSceneManager.sceneCount; i++) if (UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(i).isDirty) return "cena com mudança não salva: não fecho";
  UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.Exit(0); return "fechando"; } }
