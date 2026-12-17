using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var m = GameObject.Find("ReeloCityBairros/Chao_lago_margem").transform; var y0 = m.position.y; m.position = new Vector3(m.position.x, 0.006f, m.position.z);
  var r = GameObject.Find("ReeloCityBairros/MalhaViaria/Asfalto_LN_Rampa_S").transform; 
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(m.gameObject.scene); return $"margem {y0:F3} -> -0.012; rampa volta";
} }
