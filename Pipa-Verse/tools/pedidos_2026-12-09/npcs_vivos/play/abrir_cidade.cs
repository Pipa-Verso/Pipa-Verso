using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  var antes = SceneManager.GetActiveScene(); string s = $"antes={antes.name} suja={antes.isDirty}";
  if (UnityEditor.EditorApplication.isPlaying) return s + " (em Play)";
  var c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
  return s + $" | agora={c.name} carregada={c.isLoaded}"; } }
