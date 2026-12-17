using UnityEngine; using UnityEditor; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var raiz = GameObject.Find("Interiores");
  if (raiz == null) return "sem Interiores";
  var sala = raiz.transform.Find("Interior_barbearia");
  if (sala == null) { foreach (Transform t in raiz.transform) sb.Append(t.name + "\n"); return "sem barbearia\n" + sb; }
  sb.Append($"sala pos={sala.position} rot={sala.eulerAngles} active={sala.gameObject.activeInHierarchy}\n");
  foreach (var tr in sala.GetComponentsInChildren<Transform>(true)) {
    var mf = tr.GetComponent<MeshFilter>(); var mr = tr.GetComponent<MeshRenderer>(); var col = tr.GetComponent<Collider>();
    string path = AnimationUtility.CalculateTransformPath(tr, sala);
    string m = mf != null && mf.sharedMesh != null ? $"mesh={mf.sharedMesh.name} v={mf.sharedMesh.vertexCount} t={mf.sharedMesh.triangles.Length/3} asset={AssetDatabase.GetAssetPath(mf.sharedMesh)}" : "";
    string mat = mr != null && mr.sharedMaterial != null ? $"mat={mr.sharedMaterial.name}" : "";
    var pr = PrefabUtility.GetCorrespondingObjectFromSource(tr.gameObject);
    sb.Append($"{path} | pos={tr.position.ToString("F2")} esc={tr.lossyScale.ToString("F2")} {m} {mat} col={(col!=null?col.GetType().Name:"-")} b={(mr!=null?mr.bounds.size.ToString("F2"):"")} {(pr!=null?"prefab="+AssetDatabase.GetAssetPath(pr):"")}\n");
  }
  return sb.ToString();
}}
