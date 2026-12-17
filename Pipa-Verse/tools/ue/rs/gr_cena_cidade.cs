public static class Script { public static string Run() {
  var a = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
  if (a.path.EndsWith("ReeloCity.unity")) return "já aberta ReeloCity";
  if (a.isDirty) return "cena com mudança não salva: " + a.path;
  UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity"); return "aberta ReeloCity"; } }
