using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var ts = Object.FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None);
  var s = "terrenos " + ts.Length + ": ";
  foreach (var t in ts) { var d = t.terrainData; s += t.name + " ativo=" + t.gameObject.activeInHierarchy + " pos=" + t.transform.position + " tam=" + d.size + " arvores=" + d.treeInstanceCount + " prot=" + string.Join(",", d.treePrototypes.Select(p => p.prefab ? p.prefab.name : "-")) + " drawTrees=" + t.drawTreesAndFoliage + " ## "; }
  var ps = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length; return s + " particulas=" + ps; } }
