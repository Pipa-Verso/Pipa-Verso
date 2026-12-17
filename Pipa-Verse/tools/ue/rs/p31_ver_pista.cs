using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.sharedMaterials.Any(m => m && m.name == "MAT_Pista_Piso")) continue;
    var mf = r.GetComponent<MeshFilter>(); var m0 = mf.sharedMesh; var t = r.transform; var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; }
    o.AppendLine(s + " | " + AssetDatabase.GetAssetPath(m0) + " readable=" + m0.isReadable + " subs=" + m0.subMeshCount + " mats=" + string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) + " pref=" + PrefabUtility.IsPartOfPrefabInstance(r));
  }
  var mp = AssetDatabase.FindAssets("MAT_Pista_Piso t:Material").Select(AssetDatabase.GUIDToAssetPath).ToArray(); o.AppendLine(string.Join(";", mp));
  return o.ToString(); }}
