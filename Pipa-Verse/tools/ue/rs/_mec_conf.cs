using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var c = EditorSceneManager.GetActiveScene();
  var pf = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica");
  var porta = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas/Casa_G129_Porta_01");
  return $"play={EditorApplication.isPlaying} suja={c.isDirty} pf={(pf ? pf.transform.childCount.ToString() : "nao")} porta_antiga={(porta ? "existe" : "apagada")}"; } }
