using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var l=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r=>{ var b=r.bounds; return b.size.y<0.08f && b.center.y>-0.2f && b.center.y<0.6f && b.size.x*b.size.z>1f && b.size.x*b.size.z<400f && b.center.x>150 && b.center.x<560 && b.center.z>180 && b.center.z<560; });
  var g=l.GroupBy(r=>System.Text.RegularExpressions.Regex.Replace(r.name,@"[._ ]?\d+$","")+" <"+(r.transform.parent?r.transform.parent.name:"")+"> "+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-")));
  return string.Join(" | ", g.OrderByDescending(x=>x.Count()).Take(40).Select(x=>x.Key+" ×"+x.Count()+" ex="+x.First().bounds.center.ToString("F0")+"/"+x.First().bounds.size.ToString("F1"))); } }
