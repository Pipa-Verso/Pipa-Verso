// BUG1C: abre a cena Abertura (sem salvar a ReeloCity: nada foi mudado) para o Play começar como no build e o editor não segurar a cidade inteira
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "em Play";
  var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); if (s.isDirty) return "cena suja: " + s.name + " (não abri)";
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity");
  UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect();
  return "aberta " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; } }
