// 20/10/2026: estrutura do Bairro_Centro (para o LOD dos prédios): filhos, quantos renderers, LODGroup, origem (prefab/.glb)
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros")?.transform.Find("Bairro_Centro"); if (c == null) return "sem Bairro_Centro";
  var sb = new System.Text.StringBuilder(); int i = 0;
  foreach (Transform f in c) { var rs = f.GetComponentsInChildren<Renderer>(true); var lg = f.GetComponentsInChildren<LODGroup>(true).Length;
    sb.Append($"{f.name}: {f.childCount} filhos, {rs.Length} rend, {lg} LOD; ");
    if (++i > 25) break; }
  // um prédio de exemplo dentro de PrediosCentro
  var ex = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.sharedMaterial && AssetDatabase.GetAssetPath(r.sharedMaterial).Contains("PrediosCentro"));
  if (ex) { var t = ex.transform; var cam = t.name; while (t.parent != null && t.parent != c) { t = t.parent; cam = t.name + "/" + cam; }
    var raizP = PrefabUtility.GetOutermostPrefabInstanceRoot(ex.gameObject); sb.Append($" || exemplo: {cam} | raiz prefab: {(raizP ? raizP.name + " ← " + AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(raizP)) : "nenhuma")}"); }
  return sb.ToString(); } }
