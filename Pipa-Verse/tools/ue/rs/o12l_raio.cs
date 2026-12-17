// O12L (15/11): só lê. Hits do raio vertical em pontos (ARG "x z;x z;...").
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); Physics.SyncTransforms();
  foreach (var s in "@ARG@".Split(';')) { var a = s.Trim().Split(' '); float x = float.Parse(a[0], CultureInfo.InvariantCulture), z = float.Parse(a[1], CultureInfo.InvariantCulture);
    var hs = Physics.RaycastAll(new Vector3(x, 120, z), Vector3.down, 300f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance).Take(8);
    sb.Append($"({x},{z}): " + string.Join(" | ", hs.Select(h => $"{h.collider.name}@{h.point.y:F2}[{(h.collider.transform.parent ? h.collider.transform.parent.name : "-")}]")) + "\n"); }
  return sb.ToString(); } }
