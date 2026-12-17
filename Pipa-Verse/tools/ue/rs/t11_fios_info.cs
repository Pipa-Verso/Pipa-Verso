// T11 SÓ LEITURA: estrutura dos postes/fios ligados aos postes da rua curvada
using UnityEngine; using System.Linq;
public static class Script { static string Cam(Transform t) { string c = t.name; for (var p = t.parent; p; p = p.parent) c = p.name + "/" + c; return c; }
 public static string Run() { var sb = new System.Text.StringBuilder();
  var re = GameObject.Find("ReeloCityBairros/RedeEletrica").transform;
  foreach (var id in new[] { "0399", "0425", "0427", "0428", "0429", "0433", "0430" }) {
    var p = re.Find("RE_Postes/Poste_RE_" + id); sb.Append($"P{id}: pos {p.position} filhos {p.childCount} col {string.Join(",", p.GetComponentsInChildren<Collider>().Select(c => c.GetType().Name))} static {p.gameObject.isStatic}\n");
    foreach (var t in re.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains(id) && !t.name.StartsWith("Poste_RE") && !t.IsChildOf(p)).Take(12)) { var mf = t.GetComponent<MeshFilter>();
      sb.Append($"   {Cam(t).Replace("ReeloCityBairros/RedeEletrica/", "")} pos {t.position} rot {t.eulerAngles} v {(mf && mf.sharedMesh ? mf.sharedMesh.vertexCount + " read " + mf.sharedMesh.isReadable + " " + mf.sharedMesh.name : "-")}\n"); }
  }
  return sb.ToString(); } }
