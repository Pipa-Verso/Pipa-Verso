public static class Script { public static string Run() { var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); return c.path + " suja=" + c.isDirty; } }
