using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
  var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  var bate = new Vector3(503.76f, 0.17f, 316.73f);
  foreach (var c in Physics.OverlapCapsule(bate + Vector3.up*0.32f, bate + Vector3.up*1.52f, 0.32f, mask)) {
    if (c == cc) continue;
    bool pen = Physics.ComputePenetration(cc, bate, Quaternion.identity, c, c.transform.position, c.transform.rotation, out var dir, out var dist);
    sb.Append($"OV {c.name} pen={pen} dir={dir:F2} d={dist:F3}; ");
  }
  sb.Append(" || ");
  for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k*45, 0) * Vector3.forward;
    go.transform.position = bate; Physics.SyncTransforms();
    var f = cc.Move(d * 0.12f + Vector3.down*0.35f); var f2 = cc.Move(d * 0.12f);
    sb.Append($"m{k*45}: {f}/{f2} -> {(go.transform.position-bate):F3} || ");
  }
  go.transform.position = bate + Vector3.up*0.3f; Physics.SyncTransforms();
  var ff = cc.Move(Vector3.down*0.5f); sb.Append($"queda {ff} y={go.transform.position.y:F3} || ");
  // chão embaixo
  foreach (var h in Physics.RaycastAll(bate + Vector3.up*1f, Vector3.down, 3f, mask).OrderBy(h=>h.distance)) sb.Append($"CHAO {h.collider.name} y={h.point.y:F3} n={h.normal:F2}; ");
  Object.DestroyImmediate(go);
  return sb.ToString().Replace("\"","'");
}}
