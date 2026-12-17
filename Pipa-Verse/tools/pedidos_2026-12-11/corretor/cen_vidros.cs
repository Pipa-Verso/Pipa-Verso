using UnityEngine; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var f = rs.Where(r => r.sharedMaterials.Any(m => m && Regex.IsMatch(m.name, "vidro|glass|vitrine|Vidro|Glass|Vitrine")) && r.bounds.min.y < 3f && r.bounds.max.y > 1f);
  var g = f.GroupBy(r => Regex.Replace(r.name, @"[_ .(]*\d+\)?$", "") + " <" + (r.transform.parent ? Regex.Replace(r.transform.parent.name, @"[_ .(]*\d+\)?$", "") : "-") + "> " + string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))).OrderByDescending(x => x.Count()).Take(40);
  return string.Join(" | ", g.Select(x => x.Key + " ×" + x.Count() + " ex=" + x.First().bounds.center.ToString("F0") + "/" + x.First().bounds.size.ToString("F1"))); } }
