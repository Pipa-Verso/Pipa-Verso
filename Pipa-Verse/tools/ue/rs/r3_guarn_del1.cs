using UnityEngine; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run(){ var g=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform.Cast<Transform>().Where(t=>t.name=="Guarnicao_G64_janela" && Mathf.Abs(t.position.y-9.80f)<0.05f).ToList();
  foreach(var t in g) Object.DestroyImmediate(t.gameObject); var sc=EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); return "apagadas "+g.Count; } }
