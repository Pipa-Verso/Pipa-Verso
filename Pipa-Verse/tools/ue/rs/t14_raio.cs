using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var casos = new (Vector3 p, Vector3 d)[]{ (new Vector3(-143.12f,1.0f,-91.3f), Vector3.back), (new Vector3(-201.09f,1.0f,-18.3f), Vector3.back), (new Vector3(-183.63f,1.0f,-45.1f), Vector3.forward), (new Vector3(-100.06f,1f,-38.5f), Vector3.back) };
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  foreach (var (p,d) in casos) {
    sb.Append($"[{p}] ");
    foreach (var h in Physics.RaycastAll(p, d, 6f, ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12))).OrderBy(h=>h.distance)) {
      var mc = h.collider as MeshCollider; string info = "";
      if (mc) { var m = mc.sharedMesh; info = $" lay={h.collider.gameObject.layer} readable={m.isReadable} convex={mc.convex} cook={mc.cookingOptions}"; }
      sb.Append($"{h.collider.name} d={h.distance:F2} n={h.normal} {(Vector3.Dot(h.normal,d)<0?"FRENTE":"COSTAS")}{info} ; ");
    }
    sb.Append(" || ");
  }
  Physics.queriesHitBackfaces = hb;
  return sb.ToString().Replace("\"","'");
}}
