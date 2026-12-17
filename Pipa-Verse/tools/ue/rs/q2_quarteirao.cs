using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var pai = GameObject.Find("ReeloCityBairros/Bairro_Praca"); if (!pai) return "sem Bairro_Praca";
  foreach (var t in pai.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Quarteirao") || t.name.StartsWith("Chao") || t.name.Contains("Calcada")).Take(40)) {
    var r = t.GetComponent<MeshRenderer>(); var f = t.GetComponent<MeshFilter>(); var c = t.GetComponent<Collider>();
    var m = f ? f.sharedMesh : null;
    sb.AppendLine($"{t.name} ativo={t.gameObject.activeInHierarchy} r={(r ? r.enabled.ToString() : "-")} mat={(r && r.sharedMaterial ? r.sharedMaterial.name + "/" + r.sharedMaterial.shader.name : "-")} malha={(m ? m.name + " " + AssetDatabase.GetAssetPath(m) + " v=" + m.vertexCount : "-")} col={(c ? c.GetType().Name + ":" + c.name : "-")} bounds={(r ? r.bounds.min.y.ToString("F3") + ".." + r.bounds.max.y.ToString("F3") : "")} lod={(t.GetComponentInParent<LODGroup>() ? t.GetComponentInParent<LODGroup>().name : "-")} static={GameObjectUtility.GetStaticEditorFlags(t.gameObject)}");
  }
  return sb.ToString();
} }
