using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  static string Cam(Transform t){ string s=t.name; for(var p=t.parent;p;p=p.parent) s=p.name+"/"+s; return s; }
  public static string Run() {
  var sb = new StringBuilder();
  foreach (var par in "566,100|570,100|573,100|576,100|578,100|580,100|582,100|584,100".Split('|')) { var v = par.Split(','); float x=float.Parse(v[0],System.Globalization.CultureInfo.InvariantCulture), z=float.Parse(v[1],System.Globalization.CultureInfo.InvariantCulture);
    var hits = Physics.RaycastAll(new Vector3(x,200,z), Vector3.down, 400, ~0, QueryTriggerInteraction.Collide).OrderBy(h=>h.distance).Take(4);
    sb.AppendLine($"({x},{z}): " + string.Join(" || ", hits.Select(h=>$"{Cam(h.collider.transform)} y={h.point.y:F2} sz={h.collider.bounds.size}")));
  }
  return sb.ToString();
}}
