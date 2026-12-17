using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTED play/compile active";
    var active=EditorSceneManager.GetActiveScene();
    if (active.IsValid() && active.isDirty) return "ABORTED active scene dirty: " + active.path;
    var opened=EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/Abertura.unity",OpenSceneMode.Single);
    return "OPENED="+opened.path+" valid="+opened.IsValid()+" dirty="+opened.isDirty+" play="+EditorApplication.isPlaying;
  }
}
