using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
// T09 (29/10): desliga (não apaga) a grama 3D do campão até ela ficar sem defeito
public static class Script { public static string Run() { if (EditorApplication.isPlaying||EditorApplication.isCompiling) return "recusado";
  var g=GameObject.Find("ReeloCityBairros/Bairro_Praca/GramaCurta_Campao"); if(!g) return "não achei (já desligada?)";
  bool suja=g.scene.isDirty; g.SetActive(false); EditorSceneManager.MarkSceneDirty(g.scene); return "desligada; cena estava suja antes="+suja+"; salva="+EditorSceneManager.SaveScene(g.scene); } }
