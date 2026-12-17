// ARG "x;z|x;z..." : todas as superfícies (colisores) na vertical do ponto, de cima para baixo
using UnityEngine; using System.Linq; using System.Text; using System.Globalization;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb = new StringBuilder(); var ci = CultureInfo.InvariantCulture;
  foreach (var s in "@ARG@".Split('|')) { var a = s.Split(';'); float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci);
    var hs = Physics.RaycastAll(new Vector3(x, 30, z), Vector3.down, 60, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
    sb.Append($"({x},{z}): " + string.Join(", ", hs.Select(h => h.collider.name + "@" + h.point.y.ToString("0.000", ci))) + " | "); }
  return sb.ToString(); } }
