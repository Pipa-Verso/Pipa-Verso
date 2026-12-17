// 16/10/2026: só leitura — cenas abertas e se têm alteração não salva
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder();
  for (int i = 0; i < UnityEditor.SceneManagement.EditorSceneManager.sceneCount; i++) { var s = UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(i); sb.Append($"{s.name} sujo={s.isDirty} carregada={s.isLoaded}; "); }
  return sb.ToString(); } }
