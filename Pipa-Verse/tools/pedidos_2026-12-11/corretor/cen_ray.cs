using UnityEngine; using System.Linq; using System.Globalization;
public static class Script { public static string Run() { Physics.SyncTransforms(); var sb=new System.Text.StringBuilder();
  foreach (var s in "@ARG@".Split('|')) { var a=s.Split(',').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray(); var hits=Physics.RaycastAll(new Vector3(a[0],40,a[1]),Vector3.down,80).OrderBy(h=>h.distance).Take(4);
    sb.Append($"({a[0]},{a[1]}): "+string.Join(" ; ",hits.Select(h=>h.collider.name+"@"+h.point.y.ToString("F2")))+" | "); }
  return sb.ToString(); } }
