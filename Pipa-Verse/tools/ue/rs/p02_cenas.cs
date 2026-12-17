// P02: lista as cenas abertas no editor (ativa, suja, carregada).
using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var s = new System.Text.StringBuilder("ativa=" + SceneManager.GetActiveScene().path + " | n=" + SceneManager.sceneCount);
  for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s.Append($" | {c.path} sujo={c.isDirty} carregada={c.isLoaded}"); } return s.ToString(); } }
