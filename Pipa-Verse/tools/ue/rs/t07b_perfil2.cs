using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() { var sb = new StringBuilder(); string last="";
    foreach (var z in new[]{150f, 60f, -30f}) { sb.AppendLine("z="+z);
    for (float x = 900; x <= 1010; x += 0.5f) { string s = "-"; if (Physics.Raycast(new Vector3(x,150,z), Vector3.down, out var h, 300, ~0, QueryTriggerInteraction.Ignore)) s = Cam(h.collider.transform).Replace("ReeloCityBairros/","") + " y=" + h.point.y.ToString("F2");
      if (s != last) sb.AppendLine($"x={x}: {s}"); last = s; } }
    return sb.ToString(); } }
