// PP (06/11/2026): Play começa pela Abertura (menu leve) — ligar / desligar (volta ao normal: Play com as cenas abertas)
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if ("desligar" == "ligar") EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/PipaVerse/Cenas/Abertura.unity");
  else EditorSceneManager.playModeStartScene = null;
  return "playModeStartScene=" + (EditorSceneManager.playModeStartScene ? EditorSceneManager.playModeStartScene.name : "null"); } }
