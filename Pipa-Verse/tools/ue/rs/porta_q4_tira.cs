using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var p = GameObject.Find("ReeloCityBairros/Bairro_Centro/Predio_Q4_018").transform;
  var ps = p.Cast<Transform>().Where(t => t.name == "Porta").ToList(); foreach (var t in ps) Object.DestroyImmediate(t.gameObject);
  var bat = p.Find("Batentes.002"); var info = bat ? bat.GetComponent<Renderer>().bounds.ToString() : "-";
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(p.gameObject.scene);
  return $"tiradas {ps.Count}; batentes {info}; outras lojas com interior: {string.Join(",", GameObject.Find("ReeloCityBairros/Bairro_Centro").GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Batentes")).Select(t => t.parent.name))}";
} }
