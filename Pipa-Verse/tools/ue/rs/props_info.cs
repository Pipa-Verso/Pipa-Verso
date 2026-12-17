using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var p in new[] { "Assets/PipaVerse/Objetos/celular/celular.gltf", "Assets/PipaVerse/Objetos/lata/lata.gltf" }) {
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (go == null) { sb.Append(p + " nulo; "); continue; }
    var inst = Object.Instantiate(go); inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity;
    sb.Append(p.Substring(p.LastIndexOf('/') + 1) + ": ");
    foreach (var r in inst.GetComponentsInChildren<MeshFilter>()) {
      var b = r.sharedMesh.bounds; var w = r.transform.localToWorldMatrix;
      var c = w.MultiplyPoint3x4(b.center); var e = Vector3.Scale(b.extents, r.transform.lossyScale);
      sb.Append($"[{r.name} centro {c.x:F3},{c.y:F3},{c.z:F3} meio-tam {Mathf.Abs(e.x):F3},{Mathf.Abs(e.y):F3},{Mathf.Abs(e.z):F3} rotLocal {r.transform.rotation.eulerAngles}] ");
    }
    Object.DestroyImmediate(inst); sb.Append(" | ");
  }
  return sb.ToString(); } }
