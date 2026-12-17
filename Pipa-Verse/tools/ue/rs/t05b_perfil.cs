using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var kid = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "Criança na amarelinha 1" && t.gameObject.scene.IsValid());
  int mask = ~((1 << 8) | (1 << 9) | (1 << 10) | (1 << 11) | (1 << 12)); string s = "right=" + kid.right + "\n";
  foreach (var sg in new[] { -1f, 1f }) { s += (sg < 0 ? "-lado: " : "+lado: ");
    for (float d = 0.5f; d <= 14f; d += 0.5f) { var o = kid.position + kid.right * sg * d + Vector3.up * 8f;
      s += Physics.Raycast(o, Vector3.down, out var h, 20f, mask, QueryTriggerInteraction.Ignore) ? $"{d:F1}:{h.point.y:F2}({h.collider.name.Substring(0, Mathf.Min(14, h.collider.name.Length))}) " : $"{d:F1}:- "; }
    s += "\n"; }
  return s; } }
