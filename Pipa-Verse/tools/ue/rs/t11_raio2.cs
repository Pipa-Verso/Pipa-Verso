using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var sb = new System.Text.StringBuilder();
  var t = GameObject.Find("ReeloCityBairros/CasasNovas/LajeNova").transform.Cast<Transform>().First(x => x.name.Contains("0625"));
  sb.Append($"raiz pos {t.position} filhos {t.childCount}: ");
  foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true)) { var r = mf.GetComponent<Renderer>(); float mn = 1e9f; var b = mf.sharedMesh.bounds;
    for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z); mn = Mathf.Min(mn, mf.transform.TransformPoint(c).y); }
    sb.Append($"[{mf.name} ativo {mf.gameObject.activeInHierarchy} ren {(r ? r.enabled.ToString() : "-")} pe {mn:F2} lp {mf.transform.localPosition.y:F2} pai {mf.transform.parent.name}] "); }
  return sb.ToString(); } }
