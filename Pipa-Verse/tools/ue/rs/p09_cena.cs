// P09: só lê — cenas abertas no editor e se têm mudança não gravada
using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += $"{c.path} carregada={c.isLoaded} suja={c.isDirty} raizes={(c.isLoaded ? c.rootCount : 0)}; "; } return s; } }
