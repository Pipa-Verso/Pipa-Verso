using UnityEngine; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var f = rs.Where(r => { var s=r.bounds.size; return s.y>1.6f && s.y<4.5f && Mathf.Max(s.x,s.z)<1.3f; });
  var g = f.GroupBy(r => Regex.Replace(r.name, @"[_ .(]*\d+\)?$", "")+" <"+(r.transform.parent?Regex.Replace(r.transform.parent.name, @"[_ .(]*\d+\)?$", ""):"-")+"> "+string.Join(",",r.sharedMaterials.Select(m=>m?m.name:"-"))).OrderByDescending(x=>x.Count()).Take(40);
  return string.Join(" | ", g.Select(x=>x.Key+" ×"+x.Count()+" ex="+x.First().bounds.center.ToString("F0"))); } }
