using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  var lago = GameObject.Find("ReeloCityBairros/Chao_lago").transform; var y0 = lago.position.y; lago.position = new Vector3(lago.position.x, -0.025f, lago.position.z);
  var r = GameObject.Find("ReeloCityBairros/MalhaViaria/Asfalto_LN_Rampa_S").transform; r.position += Vector3.up * 0.012f;
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(lago.gameObject.scene); return $"Chao_lago {y0:F3} -> -0.025; rampa +1,2 cm";
} }
