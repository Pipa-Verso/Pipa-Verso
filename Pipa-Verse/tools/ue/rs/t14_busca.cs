using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var arg = "@ARG@";
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  var sel = rs.Where(r => System.Text.RegularExpressions.Regex.IsMatch(r.name + "|" + (r.transform.parent? r.transform.parent.name:""), arg, System.Text.RegularExpressions.RegexOptions.IgnoreCase));
  var g = sel.GroupBy(r => r.name).OrderByDescending(x => x.Count()).Take(40);
  return $"total={rs.Length}\n" + string.Join("\n", g.Select(x => $"{x.Key} n={x.Count()} pai={(x.First().transform.parent? x.First().transform.parent.name:"-")} ex={x.First().bounds.center} tam={x.First().bounds.size}"));
} }
