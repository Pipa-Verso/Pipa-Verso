// Item 4 (02/12/2026): só lê quais cenas o editor tem abertas (sem Refresh, sem gravar).
using UnityEngine.SceneManagement;
public static class Script
{
    public static string Run()
    {
        var s = "";
        for (int i = 0; i < SceneManager.sceneCount; i++) { var c = SceneManager.GetSceneAt(i); s += c.path + (c.isDirty ? "(suja)" : "") + "; "; }
        return $"play={UnityEditor.EditorApplication.isPlaying} compilando={UnityEditor.EditorApplication.isCompiling} cenas={s}";
    }
}
