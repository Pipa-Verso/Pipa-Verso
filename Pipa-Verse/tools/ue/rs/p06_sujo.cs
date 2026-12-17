using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() { var s = ""; for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.name + " sujo=" + c.isDirty + "; "; } return s; } }
