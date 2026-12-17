using UnityEngine; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var s=""; for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++){var c=UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); s+=$"{c.path} carregada={c.isLoaded} suja={c.isDirty}\n";} return s; } }
