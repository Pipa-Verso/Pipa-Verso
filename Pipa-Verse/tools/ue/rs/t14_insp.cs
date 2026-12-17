using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var u = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosReais/Predio_Q14_116").transform;
  foreach (var t in u.GetComponentsInChildren<Transform>(true)) {
    var mc = t.GetComponent<MeshCollider>(); var mf = t.GetComponent<MeshFilter>(); var r = t.GetComponent<Renderer>();
    sb.Append($"{t.name} act={t.gameObject.activeInHierarchy} lay={t.gameObject.layer} ");
    if (mc) sb.Append($"MC(en={mc.enabled} mesh={(mc.sharedMesh?mc.sharedMesh.name:"null")} same={(mf&&mf.sharedMesh==mc.sharedMesh)} b={mc.bounds.center:F1}/{mc.bounds.size:F1}) ");
    if (r) sb.Append($"R(en={r.enabled}) ");
    sb.Append(" || ");
  }
  var p = new Vector3(503.76f, 1.0f, 316.73f);
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k*45, 0) * Vector3.forward;
    sb.Append($"raio{k*45}: ");
    foreach (var h in Physics.RaycastAll(p, d, 8f, ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12))).OrderBy(h=>h.distance).Take(3)) sb.Append($"{h.collider.name} {h.distance:F2} {(Vector3.Dot(h.normal,d)<0?"F":"C")}; ");
    sb.Append(" || "); }
  foreach (var h in Physics.RaycastAll(p, Vector3.up, 40f, ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12))).OrderBy(h=>h.distance).Take(3)) sb.Append($"CIMA {h.collider.name} {h.distance:F2} {(Vector3.Dot(h.normal,Vector3.up)<0?"F":"C")}; ");
  Physics.queriesHitBackfaces = hb;
  return sb.ToString().Replace("\"","'");
}}
