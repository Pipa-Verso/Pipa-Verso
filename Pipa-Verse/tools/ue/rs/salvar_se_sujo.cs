using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script {
    public static string Run() {
        var c = SceneManager.GetActiveScene(); bool s = c.isDirty;
        if (s && !EditorApplication.isPlaying) EditorSceneManager.SaveScene(c);
        return $"cena {c.path} estava suja={s}; agora suja={c.isDirty}";
    }
}
