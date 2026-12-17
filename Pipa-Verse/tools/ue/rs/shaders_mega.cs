using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var sh = Resources.FindObjectsOfTypeAll<Shader>().Where(s => s.name.ToLower().Contains("mega") || s.name.ToLower().Contains("hair")).Select(s => s.name).Distinct().OrderBy(x => x);
  return string.Join(" | ", sh); } }
