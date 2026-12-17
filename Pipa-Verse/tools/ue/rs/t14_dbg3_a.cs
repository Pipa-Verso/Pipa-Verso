using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture; int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  foreach (var ps in "391.55;0.17;388.09".Split('|')) {
    var a = ps.Split(';'); var bate = new Vector3(float.Parse(a[0], ci), float.Parse(a[1], ci), float.Parse(a[2], ci));
    var go = new GameObject("t14_cc_tmp"); go.hideFlags = HideFlags.HideAndDontSave; go.layer = 9;
    var cc = go.AddComponent<CharacterController>(); cc.radius = 0.32f; cc.height = 1.84f; cc.center = new Vector3(0, 0.92f, 0); cc.stepOffset = 0.2f; cc.slopeLimit = 50; cc.skinWidth = 0.02f; cc.minMoveDistance = 0;
    sb.Append($"== {bate}: ");
    for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45, 0) * Vector3.forward; go.transform.position = bate; Physics.SyncTransforms();
      for (int s = 0; s < 25; s++) cc.Move(d * 0.12f + Vector3.down * 0.35f);
      var fim = go.transform.position; var p0 = fim + Vector3.up * 0.32f; var p1 = fim + Vector3.up * 1.52f;
      string quem = Physics.CapsuleCastAll(p0, p1, 0.30f, d, 0.3f, mask, QueryTriggerInteraction.Ignore).Where(h => h.collider != cc).Select(h => h.collider.name + "@" + h.point.ToString("F2")).FirstOrDefault() ?? "-";
      sb.Append($"d{k*45}: andou={(fim - bate).magnitude:F2} y={fim.y:F2} bate={quem}; "); }
    Object.DestroyImmediate(go); sb.Append(" || ");
  }
  return sb.ToString().Replace("\"","'");
}}
