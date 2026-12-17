using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform; var s = ""; int k = 0;
  foreach (var mr in c.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.sharedMaterials.Any(m => m && m.name.StartsWith("Porta_")))) {
    var mesh = mr.GetComponent<MeshFilter>().sharedMesh; var mats = mr.sharedMaterials;
    int sp = System.Array.FindIndex(mats, m => m && m.name.StartsWith("Porta_"));
    var T = sp < mesh.subMeshCount ? mesh.GetTriangles(sp) : new int[0];
    k++;
    if (k > 6) continue;
    if (T.Length == 0) { s += mr.name + " mesh=" + mesh.name + " SEM TRIS sp=" + sp + " subs=" + mesh.subMeshCount + " mats=" + mats.Length + " | "; continue; }
    var V = mesh.vertices; var W = mr.transform.localToWorldMatrix;
    var bb = new Bounds(W.MultiplyPoint3x4(V[T[0]]), Vector3.zero); foreach (var i in T) bb.Encapsulate(W.MultiplyPoint3x4(V[i]));
    s += mr.transform.parent.name + "/" + mr.name + " mats=" + mats.Length + " subs=" + mesh.subMeshCount + " tris=" + T.Length / 3 + " bb=" + bb.size + " pai=" + mr.transform.parent.name + " | ";
  }
  return s + "total " + k;
} }
