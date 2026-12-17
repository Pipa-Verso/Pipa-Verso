using UnityEngine.SceneManagement; public static class Script { public static string Run() { var s=SceneManager.GetActiveScene(); return s.path+" dirty="+s.isDirty+" n="+SceneManager.sceneCount; } }
