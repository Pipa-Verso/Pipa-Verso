using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var p = new Vector3(391.55f, 0.6f, 388.09f);
  return string.Join(" | ", Physics.OverlapSphere(p, 0.5f).Select(c => { var t = c.transform; var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }));
}}
