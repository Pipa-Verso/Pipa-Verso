using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var c = EditorSceneManager.GetActiveScene();
  return $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling} cena={c.name} suja={c.isDirty}"; } }
