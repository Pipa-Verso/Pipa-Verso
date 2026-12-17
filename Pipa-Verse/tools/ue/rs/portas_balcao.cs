using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Bairro_Centro");
  var lods = c.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Aberturas_LOD" && t.parent.name.StartsWith("Balcao")).ToList();
  foreach (var l in lods) Object.DestroyImmediate(l.gameObject);
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c.scene); return "grupos tirados dos balcões: " + lods.Count;
} }
