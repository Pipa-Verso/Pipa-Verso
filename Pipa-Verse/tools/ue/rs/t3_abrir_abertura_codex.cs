using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
 if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORT: editor ocupado";
 var s = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity", OpenSceneMode.Single);
 return "abertura=" + s.path + " ativa=" + SceneManager.GetActiveScene().path + " suja=" + s.isDirty;
} }
