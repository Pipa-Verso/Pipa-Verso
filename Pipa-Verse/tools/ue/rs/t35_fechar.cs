using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var c = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
  if (c.isLoaded && UnityEngine.SceneManagement.SceneManager.sceneCount > 1) { EditorSceneManager.CloseScene(c, true); return "fechada"; } return "nada"; } }
