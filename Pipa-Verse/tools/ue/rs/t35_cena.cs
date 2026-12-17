using UnityEngine; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() { return string.Join(",", Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i)).Select(s => s.path + (s.isLoaded?"(on)":"(off)") + (s.isDirty?"*":""))) + " play=" + Application.isPlaying; } }
