using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
  foreach (var ps in "391.55;0.17;388.09".Split('|')) {
  var a = ps.Split(';'); var bate = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci));
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  sb.Append($"== {bate}: ");
  foreach (var c in Physics.OverlapCapsule(bate + Vector3.up*0.32f, bate + Vector3.up*1.52f, 0.32f, mask)) { if (c == cc) continue; var mc = c as MeshCollider;
    sb.Append($"OV {c.name}{(mc? (mc.convex?"[cvx]":"[mesh]"):"["+c.GetType().Name+"]")} b={c.bounds.center:F1}/{c.bounds.size:F1}; "); }
  for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k*45, 0) * Vector3.forward;
    go.transform.position = bate; Physics.SyncTransforms();
    var f = cc.Move(d * 0.12f + Vector3.down*0.35f);
    sb.Append($"m{k*45}:{(int)f}:{(go.transform.position-bate).magnitude:F2} "); }
  bool hb = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
  foreach (var h in Physics.RaycastAll(bate + Vector3.up*0.9f, Vector3.up, 30f, mask).OrderBy(h=>h.distance).Take(2)) sb.Append($" CIMA {h.collider.name} {h.distance:F2} {(h.normal.y<0?"F":"C")};");
  foreach (var h in Physics.RaycastAll(bate + Vector3.up*0.9f, Vector3.down, 3f, mask).OrderBy(h=>h.distance).Take(3)) sb.Append($" BAIXO {h.collider.name} y={h.point.y:F2} {(h.normal.y>0?"F":"C")};");
  Physics.queriesHitBackfaces = hb;
  Object.DestroyImmediate(go); sb.Append(" || ");
  }
  return sb.ToString().Replace("\"","'");
}}
