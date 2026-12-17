using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ts = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
  var s = "terrenos " + ts.Length + ": " + string.Join(" | ", ts.Select(t => $"{t.name} mat {(t.materialTemplate ? t.materialTemplate.shader.name : "-")} árvores {t.terrainData.treeInstanceCount} protótipos {string.Join(",", t.terrainData.treePrototypes.Select(p => p.prefab ? p.prefab.name : "-"))} billboardStart {t.treeBillboardDistance} detalhes {t.detailObjectDistance}"));
  var arv = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Where(r => { var n = r.name.ToLower(); return n.Contains("arvore") || n.Contains("tree") || n.Contains("folh") || n.Contains("veget") || n.Contains("palm") || n.Contains("bush"); })
    .GroupBy(r => r.sharedMaterial ? r.sharedMaterial.shader.name : "-").Select(g => g.Key + " x" + g.Count() + " (" + g.First().name + ")");
  return (s + " || ÁRVORES: " + string.Join(", ", arv)).Replace("\"", "'"); } }
