using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  int n = SceneManager.sceneCount, fechadas = 0; var ativa = SceneManager.GetActiveScene();
  if ("@ARG@" == "fechar") for (int i = n - 1; i >= 0; i--) { var c = SceneManager.GetSceneAt(i); if (c != ativa && !c.isDirty && c.name.StartsWith("Perto_")) { EditorSceneManager.CloseScene(c, true); fechadas++; } }
  return $"cenas={n} ativa={ativa.name} ({ativa.path}) fechadas={fechadas} agora={SceneManager.sceneCount}"; } }
