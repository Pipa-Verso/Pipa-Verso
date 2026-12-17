using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var c = new Vector3(38.9f, 1.5f, 52.5f);
  var col = GameObject.Find("Interiores").transform.Find("Interior_barbearia/colisao");
  foreach (var bc in col.GetComponents<BoxCollider>()) sb.Append($"colisor center={bc.center.ToString("F2")} size={bc.size.ToString("F2")}\n");
  foreach (Transform ch in col) foreach (var bc in ch.GetComponents<BoxCollider>()) sb.Append($"colisor {ch.name} center={bc.center.ToString("F2")} size={bc.size.ToString("F2")}\n");
  foreach (var mr in Resources.FindObjectsOfTypeAll<MeshRenderer>()) {
    if (EditorUtility.IsPersistent(mr)) continue; if (!mr.gameObject.scene.IsValid()) continue;
    var b = mr.bounds; if (b.SqrDistance(c) > 6f*6f) continue; if (b.size.magnitude > 30) continue;
    var mf = mr.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
    string path = AnimationUtility.CalculateTransformPath(mr.transform, null);
    sb.Append($"{path} | act={mr.gameObject.activeInHierarchy} c={b.center.ToString("F2")} s={b.size.ToString("F2")} mesh={(m?m.name:"-")} v={(m?m.vertexCount:0)} sub={(m?m.subMeshCount:0)} asset={(m?AssetDatabase.GetAssetPath(m):"")} mats={string.Join(",", System.Array.ConvertAll(mr.sharedMaterials, x=>x?x.name:"null"))}\n");
  }
  return sb.ToString();
}}
