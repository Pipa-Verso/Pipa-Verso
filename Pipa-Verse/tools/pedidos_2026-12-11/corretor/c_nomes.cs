// conta nomes de objetos (raiz do prefab/objeto, sem sufixo numérico) cujo nome contém ARG (sem maiúsc.)
using UnityEngine; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() { string a = "@ARG@".ToLowerInvariant();
  var ts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.ToLowerInvariant().Contains(a));
  var g = ts.GroupBy(t => Regex.Replace(t.name, @"[_ .(]*\d+\)?$", "") + " <" + (t.parent != null ? Regex.Replace(t.parent.name, @"[_ .(]*\d+\)?$", "") : "-") + ">").OrderByDescending(x => x.Count()).Take(25);
  return string.Join(" | ", g.Select(x => x.Key + " ×" + x.Count())); } }
