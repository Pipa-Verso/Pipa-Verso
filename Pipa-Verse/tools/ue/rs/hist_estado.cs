using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var c = SceneManager.GetActiveScene(); return $"play={EditorApplication.isPlaying} compilando={EditorApplication.isCompiling} cena={c.path} suja={c.isDirty}"; } }
