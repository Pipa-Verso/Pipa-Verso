// 11/11/2026 (agente 1E): só lê — cenas carregadas no editor e se estão sujas (não grava nada)
using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += $"{c.path} carregada={c.isLoaded} suja={c.isDirty} | "; }
  return $"play={UnityEditor.EditorApplication.isPlaying} compilando={UnityEditor.EditorApplication.isCompiling} | ativa={SceneManager.GetActiveScene().path} | " + s; } }
