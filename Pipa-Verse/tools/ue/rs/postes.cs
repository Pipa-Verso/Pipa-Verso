using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var nomes = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(t => t.name).Where(n => { var l = n.ToLower(); return l.Contains("poste") || l.Contains("lamp") || l.Contains("luminar") || l.Contains("streetl") || l.Contains("light_pole") || l.Contains("lampada") || l.Contains("refletor"); });
  return string.Join(", ", nomes.GroupBy(n => System.Text.RegularExpressions.Regex.Replace(n, @"[\d\.\s_()]+$", "")).OrderByDescending(g => g.Count()).Take(25).Select(g => g.Key + " x" + g.Count())); } }
