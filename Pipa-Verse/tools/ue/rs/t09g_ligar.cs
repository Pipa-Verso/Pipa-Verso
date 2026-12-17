using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
// T09 (29/10): RELIGA a grama 3D do campão (lâminas, passou na conferência)
public static class Script { public static string Run() { if (EditorApplication.isPlaying||EditorApplication.isCompiling) return "recusado";
  GameObject g=null; foreach(var v in Resources.FindObjectsOfTypeAll<PipaVerse.VegetacaoChao>()) if(v.name=="GramaCurta_Campao" && v.gameObject.scene.IsValid()) g=v.gameObject; if(!g) return "não achei";
  bool suja=g.scene.isDirty; g.SetActive(true); EditorSceneManager.MarkSceneDirty(g.scene); return "ligada; cena estava suja antes="+suja+"; salva="+EditorSceneManager.SaveScene(g.scene); } }
