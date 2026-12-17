using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas");
  foreach (var g in new[]{"Praca","Quadras"}) foreach (Transform t in cn.Find(g)) { if (!t.name.Contains("Praca_Casa1")) continue; var p = t.position;
    var b = t.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).Aggregate((x,y)=>{x.Encapsulate(y);return x;});
    if (b.center.x < 625 && b.center.z > -50 && b.center.z < 180 || (b.center.z > 130 && b.center.x < 760))
      sb.AppendLine($"{t.name} c=({b.center.x:F1},{b.center.z:F1}) tam=({b.size.x:F1},{b.size.z:F1}) +z->{t.forward.x:F2},{t.forward.z:F2} +x->{t.right.x:F2},{t.right.z:F2} rotY={t.eulerAngles.y:F0}"); }
  return sb.ToString();
}}
